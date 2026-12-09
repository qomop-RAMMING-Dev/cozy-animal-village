"""
Groq에 보낼 메시지 목록 조립

시스템 프롬프트 순서:
페르소나(Unity) -> [관계] -> [털어놓을 수 있는 이야기] -> [지금 상황]
-> [지켜야 할 규칙](서버) -> [응답 형식](서버)

DB 조회나 Groq 호출은 하지 않고, 받은 데이터로 문자열만 만듦.
"""

import json
from pathlib import Path

from memory_store import ConversationTurn
from schemas import ChatRequest, RelationshipStage, TimeOfDay, WorldState

# 프롬프트에 넣을 최근 대화 턴 수.
# 실제 prompt_tokens 로그를 보고 조정함.
RECENT_TURN_LIMIT = 6

COMMON_RULES_FILE = "common_rules.txt"
RESPONSE_FORMAT_FILE = "response_format.txt"

TIME_OF_DAY_KO: dict[TimeOfDay, str] = {
    TimeOfDay.MORNING: "아침",
    TimeOfDay.DAY: "낮",
    TimeOfDay.EVENING: "저녁",
    TimeOfDay.NIGHT: "밤",
}

STAGE_KO: dict[RelationshipStage, str] = {
    RelationshipStage.STRANGER: "처음",
    RelationshipStage.FRIENDLY: "친근",
    RelationshipStage.BEST_FRIEND: "절친",
}

# NPC와 관계없는 단계의 일반적인 의미.
# NPC별 이야기는 unlockedStories로 들어옴.
STAGE_DESCRIPTION: dict[RelationshipStage, str] = {
    RelationshipStage.STRANGER: "아직 서로 알아가는 사이야.",
    RelationshipStage.FRIENDLY: "편한 친구 사이야. 지난 이야기나 네 이야기를 먼저 꺼내도 돼.",
    RelationshipStage.BEST_FRIEND: "가장 친한 친구 사이야. 속마음도 털어놓을 수 있어.",
}

class PromptBuilder:
    """요청과 최근 대화를 Groq messages 형식으로 조립함."""
    
    def __init__(self, common_rules: str, response_format: str) -> None:
        self._common_rules = common_rules
        self._response_format = response_format
        
    @classmethod
    def from_files(cls, prompts_dir: Path) -> "PromptBuilder":
        """prompts 폴더의 텍스트 파일 2개를 읽어 생성함."""
        common_rules = (prompts_dir / COMMON_RULES_FILE).read_text(encoding="utf-8").strip()
        response_format = (prompts_dir / RESPONSE_FORMAT_FILE).read_text(encoding="utf-8").strip()
        return cls(common_rules, response_format)
        
    def build(self, request: ChatRequest, history: list[ConversationTurn]) -> list[dict]:
        """시스템 프롬프트 + 최근 대화 + 이번 플레이어 입력 순서로 messages를 만듦."""
        messages = [{"role": "system", "content": self._build_system_prompt(request, history)}]
        messages.extend(self._format_history(history))
        
        # 플레이어 입력은 user 메시지에만 넣음 (시스템 지시와 섞이지 않게)
        messages.append({"role": "user", "content": request.message})
        return messages
        
    def _build_system_prompt(self, request: ChatRequest, history: list[ConversationTurn]) -> str:
        sections = [
            request.npc.persona,
            self._format_relationship(request.relationship.stage),
            self._format_stories(request.npc.unlocked_stories),
            self._format_world(request.world, history),
            self._common_rules,
            self._response_format,
        ]
        
        # 내용이 없는 섹션(None)은 빼고 빈 줄로 이어 붙임
        return "\n\n".join(section for section in sections if section)
        
    @staticmethod
    def _format_relationship(stage: RelationshipStage) -> str:
        return f"[관계]\n지금 플레이어와는 '{STAGE_KO[stage]}' 단계야. {STAGE_DESCRIPTION[stage]}"

    @staticmethod
    def _format_stories(stories: list[str]) -> str | None:
        if not stories:
            return None
        lines = ["[털어놓을 수 있는 이야기]", "대화 흐름이 자연스러울 때만 꺼내. 억지로 말하지 않아."]
        lines.extend(f"- {story}" for story in stories)
        return "\n".join(lines)

    @staticmethod
    def _format_world(world: WorldState, history: list[ConversationTurn]) -> str:
        clock = PromptBuilder._format_clock(world.time_of_day, world.hour, world.minute)
        lines = [
            "[지금 상황]",
            f"- 지금: {world.day}일차 {clock}",
            f"- {PromptBuilder._format_last_talk(world.day, history)}",
        ]
        if world.active_quests:
            lines.append(f"- 진행 중인 일: {', '.join(world.active_quests)}")
        if world.village_progress:
            lines.append(f"- 마을 발전: {', '.join(world.village_progress)}")
        return "\n".join(lines)
    
    @staticmethod
    def _format_clock(time_of_day: TimeOfDay, hour: int, minute: int) -> str:
        """시간대 이름 + 12시간제 시각으로 표현함. 예: 밤 8시 30분, 아침 6시 (0분이면 분 생략)."""
        
        # 0시는 0이 아니라 12시로 읽으므로, 나머지가 0이면 12로 바꿈.
        hour_12 = hour % 12 or 12
        clock = f"{TIME_OF_DAY_KO[time_of_day]} {hour_12}시"
        if minute:
            clock += f" {minute}분"
        return clock

    @staticmethod
    def _format_last_talk(today: int, history: list[ConversationTurn]) -> str:
        """최근 대화의 마지막 날짜를 '오늘/어제/N일 전'으로 표현함."""
        if not history:
            return "최근 대화 기록: 없음"

        last_day = history[-1].day
        days_ago = max(today - last_day, 0)
        if days_ago == 0:
            when = "오늘"
        elif days_ago == 1:
            when = "어제"
        else:
            when = f"{days_ago}일 전"
        return f"마지막으로 대화한 날: {last_day}일차 ({when})"

    @staticmethod
    def _format_history(history: list[ConversationTurn]) -> list[dict]:
        """지난 대화를 user/assistant 메시지로 바꿈. NPC 대답은 2단계 검증과 같은 JSON 문자열로."""
        messages = []
        for turn in history:
            messages.append({"role": "user", "content": turn.player_message})
            reply = {"dialogue": turn.npc_dialogue, "emotion": turn.npc_emotion_ko}
            messages.append({"role": "assistant", "content": json.dumps(reply, ensure_ascii=False)})
        return messages
