"""
Groq 호출 클라이언트

- 2단계 검증 결과(validation/RESULT.md)대로 gpt-oss-120b + reasoning_effort=low + json_schema를 씀.
- 응답을 검증해 LlmReply로 돌려주고, 실패는 ErrorCode로 분류한 LlmError로 던짐.
- 형식이 틀린 응답(INVALID_LLM_OUTPUT)만 1회 재요청함 (기획서 9.1).
  요청 한도, 시간 초과, 장애는 재요청하지 않고 바로 실패를 돌려 Unity가 고정 대사로 넘어가게 함.
"""

import json
import logging
from dataclasses import dataclass

from groq import (
    APIConnectionError,
    APIStatusError,
    APITimeoutError,
    AsyncGroq,
    RateLimitError,
)

from schemas import EMOTION_FROM_KOREAN, Emotion, ErrorCode

logger = logging.getLogger(__name__)

DEFAULT_MODEL = "openai/gpt-oss-120b"
DEFAULT_REASONING_EFFORT = "low"
# 2단계 p95 지연이 0.8초 정도였으므로, 6초를 넘기면 장애로 보고 끊음.
# 형식 오류 재요청까지 최악 12초 → Unity 쪽 시간 초과(AiChatSettings, 15초)보다 짧아야
# Unity가 고정 대사를 보여준 뒤에 서버가 대화를 저장하는 어긋남이 생기지 않음.
DEFAULT_TIMEOUT_SEC = 6.0
# 추론 토큰도 출력 토큰에 포함되므로 대사 길이보다 넉넉하게 잡음 (2단계와 같은 값)
MAX_COMPLETION_TOKENS = 1024

# Groq에 넘기는 응답 스키마. 감정 목록은 schemas.EMOTION_FROM_KOREAN 한 곳에서만 관리함.
RESPONSE_SCHEMA = {
    "type": "object",
    "properties": {
        "dialogue": {"type": "string"},
        "emotion": {"type": "string", "enum": list(EMOTION_FROM_KOREAN)},
    },
    "required": ["dialogue", "emotion"],
    "additionalProperties": False,
}

RESPONSE_FORMAT = {
    "type": "json_schema",
    "json_schema": {"name": "npc_reply", "strict": True, "schema": RESPONSE_SCHEMA},
}

# 장기 기억 정리 결과.
# 개수 제한은 parse_summary에서 자름.
MAX_FACTS = 8
MAX_AVOID_TOPICS = 4

SUMMARY_SCHEMA = {
    "type": "object",
    "properties": {
        "facts": {"type": "array", "items": {"type": "string"}},
        "avoid_topics": {"type": "array", "items": {"type": "string"}},
    },
    "required": ["facts", "avoid_topics"],
    "additionalProperties": False,
}

SUMMARY_FORMAT = {
    "type": "json_schema",
    "json_schema": {"name": "memory_summary", "strict": True, "schema": SUMMARY_SCHEMA},
}


@dataclass(frozen=True)
class LlmReply:
    """검증을 통과한 NPC 대답. emotion_ko는 DB 저장용, emotion은 Unity 응답용."""

    dialogue: str
    emotion_ko: str
    emotion: Emotion


@dataclass(frozen=True)
class MemorySummary:
    """검증을 통과한 장기 기억 정리 결과."""
    
    facts: list[str]
    avoid_topics: list[str]


class LlmError(Exception):
    """Groq 호출 실패. code는 Unity 응답과 로그에 씀."""

    def __init__(self, code: ErrorCode, detail: str, retry_after_sec: float | None = None) -> None:
        super().__init__(f"{code}: {detail}")
        self.code = code
        self.retry_after_sec = retry_after_sec


class LlmClient:
    """Groq에 messages를 보내고 NPC 대답을 검증함. 서버가 실행되는 동안 1개를 재사용함."""

    def __init__(
        self,
        api_key: str,
        model: str = DEFAULT_MODEL,
        reasoning_effort: str = DEFAULT_REASONING_EFFORT,
        timeout_sec: float = DEFAULT_TIMEOUT_SEC,
    ) -> None:
        # max_retries=0: SDK의 자동 재시도를 끔. 재시도하면 플레이어가 그만큼 더 기다림.
        self._client = AsyncGroq(api_key=api_key, timeout=timeout_sec, max_retries=0)
        self._model = model
        self._reasoning_effort = reasoning_effort

    async def close(self) -> None:
        """HTTP 연결을 닫음. 서버 종료 시 호출함."""
        await self._client.close()

    async def generate_reply(self, messages: list[dict]) -> LlmReply:
        """
        검증된 대답을 돌려줌. 실패하면 LlmError를 던짐.
        형식이 틀린 응답이면 같은 messages로 1회 재요청함 (최악의 경우 Groq 2회 호출).
        """
        return await self._generate(messages, RESPONSE_FORMAT, parse_reply)
        
    async def generate_summary(self, messages: list[dict]) -> MemorySummary:
        """장기 기억 정리 결과를 돌려줌. 실패와 재요청 규칙은 generate_reply와 같음."""
        return await self._generate(messages, SUMMARY_FORMAT, parse_summary)
        
    async def _generate(self, messages: list[dict], response_format: dict, parse):
        try:
            return await self._request_once(messages, response_format, parse)
        except LlmError as e:
            # 형식 오류는 모델 출력이 매번 달라서 다시 보내면 성공할 수 있음.
            # 나머지 원인은 바로 다시 보내도 같은 결과일 가능성이 커서 재요청하지 않음.
            if e.code != ErrorCode.INVALID_LLM_OUTPUT:
                raise
            logger.warning("응답 형식 오류, 1회 재요청: %s", e)
            
        return await self._request_once(messages, response_format, parse)

    async def _request_once(self, messages: list[dict], response_format: dict, parse):
        """Groq를 1회 호출하고 parse로 응답을 검증함."""
        try:
            completion = await self._client.chat.completions.create(
                model=self._model,
                messages=messages,
                response_format=response_format,
                max_completion_tokens=MAX_COMPLETION_TOKENS,
                # reasoning_effort는 SDK 버전에 따라 인자로 없을 수 있어 extra_body로 넣음 (2단계와 같음)
                extra_body={"reasoning_effort": self._reasoning_effort},
            )
        # 예외 순서가 중요함:
        # RateLimitError는 APIStatusError의, APITimeoutError는 APIConnectionError의 하위 클래스라
        # 하위 클래스를 먼저 잡아야 원인이 제대로 분류됨.
        except RateLimitError as e:
            raise LlmError(
                ErrorCode.RATE_LIMITED, str(e), _parse_retry_after(e.response.headers)
            ) from e
        except APITimeoutError as e:
            raise LlmError(ErrorCode.LLM_TIMEOUT, str(e)) from e
        except APIConnectionError as e:
            raise LlmError(ErrorCode.LLM_UNAVAILABLE, str(e)) from e
        except APIStatusError as e:
            # json_schema 모드에서 모델이 형식을 어기면 Groq가 400(json_validate_failed)을 돌려줌.
            # 서버 장애가 아니라 모델 출력 문제이므로 따로 분류함.
            if e.status_code == 400 and "json_validate_failed" in str(e):
                raise LlmError(ErrorCode.INVALID_LLM_OUTPUT, str(e)) from e
            raise LlmError(ErrorCode.LLM_UNAVAILABLE, f"HTTP {e.status_code}: {e}") from e

        usage = completion.usage
        if usage is not None:
            # RECENT_TURN_LIMIT 조정 근거로 씀
            logger.info(
                "Groq usage: prompt=%s completion=%s", usage.prompt_tokens, usage.completion_tokens
            )

        choice = completion.choices[0]
        return parse(choice.message.content, choice.finish_reason)


def parse_reply(content: str | None, finish_reason: str | None = None) -> LlmReply:
    """모델 출력 문자열을 검증해 LlmReply로 바꿈. 형식이 틀리면 INVALID_LLM_OUTPUT."""
    data = _load_json_object(content, finish_reason)
    
    dialogue = data.get("dialogue")
    if not isinstance(dialogue, str) or not dialogue.strip():
        raise LlmError(ErrorCode.INVALID_LLM_OUTPUT, "dialogue 누락 또는 빈 값")
        
    emotion_ko = data.get("emotion")
    emotion = EMOTION_FROM_KOREAN.get(emotion_ko) if isinstance(emotion_ko, str) else None
    if emotion is None:
        raise LlmError(ErrorCode.INVALID_LLM_OUTPUT, f"emotion 값 오류: {emotion_ko!r}")
        
    return LlmReply(dialogue=dialogue.strip(), emotion_ko=emotion_ko, emotion=emotion)


def parse_summary(content: str | None, finish_reason: str | None = None) -> MemorySummary:
    """모델 출력 문자열을 검증해 MemorySummary로 바꿈. 빈 항목은 버리고 최대 개수만큼 자름."""
    data = _load_json_object(content, finish_reason)
    
    facts = data.get("facts")
    avoid_topics = data.get("avoid_topics")
    if not isinstance(facts, list) or not isinstance(avoid_topics, list):
        raise LlmError(ErrorCode.INVALID_LLM_OUTPUT, "facts 또는 avoid_topics가 목록이 아님")
        
    return MemorySummary(
        facts=_clean_items(facts)[:MAX_FACTS],
        avoid_topics=_clean_items(avoid_topics)[:MAX_AVOID_TOPICS],
    )


def _clean_items(items: list) -> list[str]:
    return [item.strip() for item in items if isinstance(item, str) and item.strip()]


def _load_json_object(content: str | None, finish_reason: str | None) -> dict:
    """모델 출력을 JSON 객체로 읽음. 비었거나 객체가 아니면 INVALID_LLM_OUTPUT."""
    if not content:
        raise LlmError(ErrorCode.INVALID_LLM_OUTPUT, f"빈 응답 (finish_reason={finish_reason})")
    
    try:
        data = json.loads(content)
    except json.JSONDecodeError as e:
        # finish_reason이 length면 토큰 한도에서 잘린 것
        raise LlmError(
            ErrorCode.INVALID_LLM_OUTPUT, f"JSON 파싱 실패 (finish_reason={finish_reason}): {e}"
        ) from e
    
    if not isinstance(data, dict):
        raise LlmError(ErrorCode.INVALID_LLM_OUTPUT, f"JSON 객체가 아님: {type(data).__name__}")
    return data


def _parse_retry_after(headers) -> float | None:
    """429 응답의 retry-after 헤더(초)를 읽음. 없거나 숫자가 아니면 None."""
    try:
        return float(headers.get("retry-after"))
    except (TypeError, ValueError):
        return None
