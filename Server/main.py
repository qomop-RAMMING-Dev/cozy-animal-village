"""
AI 채팅 서버 (FastAPI)

- POST /chat: 최근 대화 조회 -> 프롬프트 조립 -> Groq 호출 -> 성공한 턴 저장 -> 대사와 감정 반환
- GET /health: 서버 동작 확인
- POST /saves/{saveId}/rollback: 이어하기 시 저장 시각 이후의 대화 기록 삭제
- DELETE /saves/{saveId}: 처음부터 시 이전 세이브의 대화 기록 삭제
- POST /dialogue/end: 대화 종료 시 아직 정리하지 않은 대화를 장기 기억으로 정리

실행 (Server 폴더, 가상 환경 활성화 상태):
    uvicorn main:app --reload
"""

import logging
import math
import os
from contextlib import asynccontextmanager
from pathlib import Path

from dotenv import load_dotenv
from fastapi import FastAPI, Request
from fastapi.responses import JSONResponse

from llm_client import LlmClient, LlmError
from memory_store import MemoryStore
from prompt_builder import RECENT_TURN_LIMIT, SUMMARY_TURN_LIMIT, PromptBuilder
from schemas import (
    ChatRequest,
    ChatResponse,
    DeleteResponse,
    DialogueEndRequest,
    DialogueEndResponse,
    ErrorCode,
    ErrorResponse,
    HealthResponse,
    Identifier,
    RollbackRequest,
)

SERVER_DIR = Path(__file__).resolve().parent
PROMPTS_DIR = SERVER_DIR / "prompts"
ENV_FILE = SERVER_DIR / ".env"
# .gitignore의 /Server/*.db 규칙으로 커밋되지 않음
DB_PATH = SERVER_DIR / "memory.db"

# 실패 원인별 HTTP 상태. Unity는 상태와 관계없이 고정 대사로 처리함.
ERROR_STATUS: dict[ErrorCode, int] = {
    ErrorCode.RATE_LIMITED: 429,
    ErrorCode.LLM_TIMEOUT: 504,
    ErrorCode.LLM_UNAVAILABLE: 502,
    ErrorCode.INVALID_LLM_OUTPUT: 502,
}

# uvicorn은 자기 로거만 설정하므로, llm_client의 토큰 로그가 보이도록 INFO로 맞춤
logging.basicConfig(level=logging.INFO, format="%(asctime)s %(levelname)s %(name)s: %(message)s")
logger = logging.getLogger("chat_server")


@asynccontextmanager
async def lifespan(app: FastAPI):
    """서버 시작 시 부품을 1개씩 만들고, 종료 시 연결을 닫음."""
    load_dotenv(ENV_FILE)
    api_key = os.environ.get("GROQ_API_KEY")
    if not api_key:
        raise RuntimeError(f"GROQ_API_KEY가 없음. {ENV_FILE}에 키를 넣어야 함")

    # 파일 읽기처럼 실패할 수 있는 준비를 먼저 하고, 닫아야 하는 연결은 마지막에 엶
    app.state.prompt_builder = PromptBuilder.from_files(PROMPTS_DIR)
    app.state.llm = LlmClient(api_key)
    memory = MemoryStore(DB_PATH)
    memory.initialize()
    app.state.memory = memory

    try:
        yield
    finally:
        await app.state.llm.close()
        memory.close()


app = FastAPI(title="cozy-animal-village AI chat server", lifespan=lifespan)


@app.post(
    "/chat",
    response_model=ChatResponse,
    responses={status: {"model": ErrorResponse} for status in set(ERROR_STATUS.values())},
)
async def chat(body: ChatRequest, request: Request) -> ChatResponse | JSONResponse:
    """플레이어 메시지 1개에 대한 NPC 대답을 만듦."""
    state = request.app.state

    # SQLite 연결은 만든 스레드에서만 쓸 수 있음.
    # async def 엔드포인트와 lifespan은 모두 이벤트 루프 스레드에서 돌아서 같은 연결을 써도 됨.
    # (def 엔드포인트로 바꾸면 스레드 풀에서 돌기 때문에 오류가 남)
    history = state.memory.get_recent_turns(body.save_id, body.npc_id, RECENT_TURN_LIMIT)
    memory = state.memory.get_latest_memory(body.save_id, body.npc_id)
    messages = state.prompt_builder.build(body, history, memory)

    try:
        reply = await state.llm.generate_reply(messages)
    except LlmError as e:
        # 플레이어 입력은 로그에 남기지 않음
        logger.warning("chat 실패 save=%s npc=%s: %s", body.save_id, body.npc_id, e)
        return _error_response(e)

    # 성공한 턴만 저장함. 실패한 대화는 기억에 남기지 않음.
    state.memory.add_turn(
        save_id=body.save_id,
        npc_id=body.npc_id,
        day=body.world.day,
        elapsed_minutes=body.world.elapsed_minutes,
        player_message=body.message,
        npc_dialogue=reply.dialogue,
        npc_emotion_ko=reply.emotion_ko,
    )
    return ChatResponse(dialogue=reply.dialogue, emotion=reply.emotion)


@app.post(
    "/dialogue/end",
    response_model=DialogueEndResponse,
    responses={status: {"model": ErrorResponse} for status in set(ERROR_STATUS.values())},
)
async def end_dialogue(body: DialogueEndRequest, request: Request) -> DialogueEndResponse | JSONResponse:
    """이전 기억과 아직 정리하지 않은 대화를 합쳐 새 장기 기억을 저장함."""
    state = request.app.state

    previous = state.memory.get_latest_memory(body.save_id, body.npc_id)
    after_turn_id = previous.last_turn_id if previous else 0
    turns = state.memory.get_turns_after(body.save_id, body.npc_id, after_turn_id, SUMMARY_TURN_LIMIT)
    if not turns:
        return DialogueEndResponse(summarized_turns=0)

    try:
        summary = await state.llm.generate_summary(state.prompt_builder.build_summary(previous, turns, body.recent_events))
    except LlmError as e:
        # 정리하지 못한 턴은 그대로 남아 다음 대화 종료 때 다시 정리함
        logger.warning("기억 정리 실패 save=%s npc=%s: %s", body.save_id, body.npc_id, e)
        return _error_response(e)

    # Groq를 기다리는 동안 되돌리기나 다른 정리 요청이 있었으면 저장하지 않음
    saved = state.memory.add_memory(
        save_id=body.save_id,
        npc_id=body.npc_id,
        base_memory_id=previous.memory_id if previous else None,
        last_turn_id=turns[-1].turn_id,
        facts=summary.facts,
        avoid_topics=summary.avoid_topics,
    )
    logger.info("기억 정리 save=%s npc=%s turns=%d saved=%s facts=%d",
                body.save_id, body.npc_id, len(turns), saved, len(summary.facts))
    return DialogueEndResponse(summarized_turns=len(turns) if saved else 0)


@app.get("/health", response_model=HealthResponse)
async def health() -> HealthResponse:
    """서버가 요청을 받을 수 있는지 확인함."""
    return HealthResponse()


@app.post("/saves/{save_id}/rollback", response_model=DeleteResponse)
async def rollback_save(save_id: Identifier, body: RollbackRequest, request: Request) -> DeleteResponse:
    """이어하기 시 저장하지 않은 대화를 지움. 불러온 세이브의 저장 시각과 그 이후 기록이 대상."""
    deleted = request.app.state.memory.delete_turns_from(save_id, body.day, body.elapsed_minutes)
    logger.info("rollback save=%s day=%d minutes=%d deleted=%d",
                save_id, body.day, body.elapsed_minutes, deleted)
    return DeleteResponse(deleted_turns=deleted)


@app.delete("/saves/{save_id}", response_model=DeleteResponse)
async def delete_save(save_id: Identifier, request: Request) -> DeleteResponse:
    """처음부터 시작할 때 이전 세이브의 대화 기록을 모두 지움."""
    deleted = request.app.state.memory.delete_save(save_id)
    logger.info("delete save=%s deleted=%d", save_id, deleted)
    return DeleteResponse(deleted_turns=deleted)


def _error_response(error: LlmError) -> JSONResponse:
    """LlmError를 camelCase ErrorResponse 본문으로 바꿈."""
    body = ErrorResponse(error=error.code, retry_after_sec=error.retry_after_sec)
    headers = {}
    if error.retry_after_sec is not None:
        # HTTP 표준 Retry-After는 정수 초
        headers["Retry-After"] = str(max(math.ceil(error.retry_after_sec), 1))
    return JSONResponse(
        status_code=ERROR_STATUS[error.code],
        content=body.model_dump(mode="json", by_alias=True),
        headers=headers,
    )
