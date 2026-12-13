"""
Unity <-> 서버 API 계약

- JSON 키는 camelCase(saveId), Python 속성은 snake_case(save_id)로 씀.
- Groq에 넘기는 응답 스키마(한국어 감정)는 llm_client.py에 둠.
"""

from enum import StrEnum
from typing import Annotated, Literal

from pydantic import BaseModel, ConfigDict, Field, StringConstraints
from pydantic.alias_generators import to_camel

# 입력 길이 제한.
# 프롬프트 2000토큰 목표를 지키기 위한 안전장치이며,
# prompt_builder에서 실제 토큰 수를 잰 뒤 조정함.
MAX_ID_LENGTH = 64
MAX_MESSAGE_LENGTH = 200
MAX_PERSONA_LENGTH = 4000
MAX_LIST_ITEMS = 10
MAX_LIST_ITEM_LENGTH = 100
# 최근 사건은 물건 설명이 붙을 수 있어 더 길게 허용함.
# GameEventLog.MAX_EVENT_LENGTH와 같은 값.
MAX_EVENT_LENGTH = 200

# 앞뒤 공백을 지운 뒤 길이를 검사하는 문자열 타입
Identifier = Annotated[
    str, StringConstraints(strip_whitespace=True, min_length=1, max_length=MAX_ID_LENGTH)
]  

ShortText = Annotated[
    str, StringConstraints(strip_whitespace=True, min_length=1, max_length=MAX_LIST_ITEM_LENGTH)
]

EventText = Annotated[
    str, StringConstraints(strip_whitespace=True, min_length=1, max_length=MAX_EVENT_LENGTH)
]

PlayerMessage = Annotated[
    str, StringConstraints(strip_whitespace=True, min_length=1, max_length=MAX_MESSAGE_LENGTH)
]

PersonaText = Annotated[
    str, StringConstraints(strip_whitespace=True, min_length=1, max_length=MAX_PERSONA_LENGTH)
]

class CamelModel(BaseModel):
    """모든 API 모델의 공통 베이스. JSON은 camelCase 키로 주고받는다."""

    model_config = ConfigDict(
        alias_generator=to_camel,
        validate_by_alias=True,  # Unity가 보낸 camelCase 키를 받음.
        validate_by_name=True,  # 서버 코드에서는 snake_case 이름으로 만들 수 있음.
    )


# ================================================
# 코드값 (영어). 한국어 변환은 prompt_builder가 담당.
# ================================================
class TimeOfDay(StrEnum):
    """시간대"""

    MORNING = "morning"
    DAY = "day"
    EVENING = "evening"
    NIGHT = "night"

    
class RelationshipStage(StrEnum):
    """호감도 단계"""

    STRANGER = "stranger"
    FRIENDLY = "friendly"
    BEST_FRIEND = "bestFriend"
    
    
class Emotion(StrEnum):
    """Unity에 돌려주는 감정 코드"""

    JOY = "joy"
    SURPRISE = "surprise"
    CURIOUS = "curious"
    SAD = "sad"
    SORRY = "sorry"
    CALM = "calm"
    
# LLM이 답한 한국어 감정 -> Unity 감정 코드.
# 감정을 바꿀 때는 prompts/response_format.txt의 감정 목록과 기준도 함께 고침.
EMOTION_FROM_KOREAN: dict[str, Emotion] = {
    "기쁨": Emotion.JOY,
    "놀람": Emotion.SURPRISE,
    "궁금": Emotion.CURIOUS,
    "서운": Emotion.SAD,
    "미안": Emotion.SORRY,
    "평온": Emotion.CALM,
}    


# ================
# POST /chat 요청
# ================
class WorldState(CamelModel):
    """게임 세계의 현재 상태. 문장 목록은 프롬프트에 그대로 들어감."""

    day: int = Field(ge=1)
    time_of_day: TimeOfDay
    hour: int = Field(ge=0, le=23)  # 시계 기준 시 (0~23)
    minute: int = Field(ge=0, le=59)  # 시계 기준 분 (0~59)
    # 하루 시작부터 지난 게임 분. 자정을 넘겨도 계속 커지므로 저장 시각과 비교할 때 사용.
    elapsed_minutes: int = Field(ge=0)
    active_quests: list[ShortText] = Field(default_factory=list, max_length=MAX_LIST_ITEMS)
    village_progress: list[ShortText] = Field(default_factory=list, max_length=MAX_LIST_ITEMS)
    # 퀘스트 완료, 선물 같은 최근 사건. Unity 세이브에 들어 있어 이어하기와 함께 되돌아감.
    recent_events: list[EventText] = Field(default_factory=list, max_length=MAX_LIST_ITEMS)
    
    
class Relationship(CamelModel):
    """플레이어와 NPC의 관계"""

    stage: RelationshipStage
    
    
class NpcContext(CamelModel):
    """Unity NpcProfile에서 온 캐릭터 정보. 정보 차단은 Unity에서 이미 처리된 상태."""

    persona: PersonaText
    unlocked_stories: list[ShortText] = Field(default_factory=list, max_length=MAX_LIST_ITEMS)
    
    
class ChatRequest(CamelModel):
    """플레이어 메시지 1개에 대한 대화 요청"""

    save_id: Identifier
    npc_id: Identifier
    message: PlayerMessage
    world: WorldState
    relationship: Relationship
    npc: NpcContext
    

# ================
# 응답
# ================
class ChatResponse(CamelModel):
    """NPC 대사와 감정"""

    dialogue: str
    emotion: Emotion
    
    
class ErrorCode(StrEnum):
    """실패 원인. Unity는 모두 고정 대사로 처리하고, 이 값은 로그에만 씀."""

    RATE_LIMITED = "rate_limited"
    INVALID_LLM_OUTPUT = "invalid_llm_output"
    LLM_UNAVAILABLE = "llm_unavailable"
    LLM_TIMEOUT = "llm_timeout"
    
    
class ErrorResponse(CamelModel):
    """실패 응답 본문"""

    error: ErrorCode
    retry_after_sec: float | None = None
    
    
class HealthResponse(CamelModel):
    """GET /health 응답"""

    status: Literal["ok"] = "ok"    


# ========================================================
# POST /saves/{saveId}/rollback, DELETE /saves/{saveId}
# ========================================================
class RollbackRequest(CamelModel):
    """이어하기로 불러온 세이브의 저장 시각. 이 시각과 그 이후의 대화 기록을 지움."""
    
    day: int = Field(ge=1)
    elapsed_minutes: int = Field(ge=0)


class DeleteResponse(CamelModel):
    """지운 대화 턴 수. 로그와 테스트 확인용."""
    
    deleted_turns: int


# ====================
# POST /dialogue/end
# ====================
class DialogueEndRequest(CamelModel):
    """대화를 끝낸 NPC. 아직 정리하지 않은 대화를 장기 기억으로 정리함."""
    
    save_id: Identifier
    npc_id: Identifier
    # 선물, 퀘스트처럼 대화 밖에서 함께 한 일. 없으면 대화만으로 정리함 (예전 클라이언트 호환).
    recent_events: list[EventText] = Field(default_factory=list, max_length=MAX_LIST_ITEMS)


class DialogueEndResponse(CamelModel):
    """이번에 기억으로 정리한 대화 턴 수. 정리할 대화가 없거나 저장하지 않았으면 0."""
    
    summarized_turns: int
