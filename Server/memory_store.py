"""
SQLite 대화 기록 저장소

- 대화 턴 저장, 최근 N턴 조회
- 대화가 일어난 게임 시각(day, elapsed_minutes)을 함께 저장함.
- 이어하기 시 저장 시각 이후의 기록을 지우는 기준으로 씀.
- 대화를 끝낼 때 정리한 장기 기억(사실 목록)을 저장, 최신 1개 조회
"""

import json
import sqlite3
from dataclasses import dataclass
from datetime import datetime, timezone
from pathlib import Path

_CREATE_TABLE_SQL = """
CREATE TABLE IF NOT EXISTS conversation_turns (
    id              INTEGER PRIMARY KEY AUTOINCREMENT,
    save_id         TEXT    NOT NULL,
    npc_id          TEXT    NOT NULL,
    day             INTEGER NOT NULL,
    elapsed_minutes INTEGER NOT NULL,
    player_message  TEXT    NOT NULL,
    npc_dialogue    TEXT    NOT NULL,
    npc_emotion     TEXT    NOT NULL,
    created_at      TEXT    NOT NULL
)
"""

_CREATE_INDEX_SQL = """
CREATE INDEX IF NOT EXISTS idx_turns_save_npc
ON conversation_turns (save_id, npc_id, id)
"""

# 장기 기억.
# 대화를 끝낼 때마다 정리한 목록 전체를 새 행으로 저장하고, 가장 최근 행만 씀.
# day, elapsed_minutes는 마지막으로 정리한 턴의 시각.
# 되돌리기 때 대화 턴과 같은 기준으로 지움.
_CREATE_MEMORY_TABLE_SQL = """
CREATE TABLE IF NOT EXISTS memory_snapshots (
    id              INTEGER PRIMARY KEY AUTOINCREMENT,
    save_id         TEXT    NOT NULL,
    npc_id          TEXT    NOT NULL,
    last_turn_id    INTEGER NOT NULL,
    day             INTEGER NOT NULL,
    elapsed_minutes INTEGER NOT NULL,
    facts           TEXT    NOT NULL,
    avoid_topics    TEXT    NOT NULL,
    created_at      TEXT    NOT NULL
)
"""

_CREATE_MEMORY_INDEX_SQL = """
CREATE INDEX IF NOT EXISTS idx_memory_save_npc
ON memory_snapshots (save_id, npc_id, id)
"""


@dataclass(frozen=True)
class ConversationTurn:
    """대화 1턴 (플레이어 말 + NPC 대답). prompt_builder가 최근 대화와 기억 정리에 사용함."""
    
    turn_id: int
    player_message: str
    npc_dialogue: str
    npc_emotion_ko: str
    day: int


@dataclass(frozen=True)
class MemorySnapshot:
    """장기 기억 1개. facts는 기억하는 사실, avoid_topics는 NPC가 먼저 꺼내지 않을 일."""
    
    memory_id: int
    last_turn_id: int
    facts: list[str]
    avoid_topics: list[str]


class MemoryStore:
    """대화 기록을 SQLite에 저장하고 꺼냄. 서버가 실행되는 동안 연결 1개를 유지함."""
    
    def __init__(self, db_path: Path | str) -> None:
        self._db_path = db_path
        self._conn: sqlite3.Connection | None = None
        
    def initialize(self) -> None:
        """DB 연결을 열고, 테이블과 인덱스가 없으면 만듦."""
        self._conn = sqlite3.connect(self._db_path)
        self._conn.execute(_CREATE_TABLE_SQL)
        self._conn.execute(_CREATE_INDEX_SQL)
        self._conn.execute(_CREATE_MEMORY_TABLE_SQL)
        self._conn.execute(_CREATE_MEMORY_INDEX_SQL)
        self._conn.commit()
        
    def close(self) -> None:
        """DB 연결을 닫음."""
        if self._conn is not None:
            self._conn.close()
            self._conn = None
            
    def add_turn(
        self,
        save_id: str,
        npc_id: str,
        day: int,
        elapsed_minutes: int,
        player_message: str,
        npc_dialogue: str,
        npc_emotion_ko: str,
    ) -> None:
        """성공한 대화 1턴을 대화가 일어난 게임 시각과 함께 저장함."""
        conn = self._require_connection()
        created_at = datetime.now(timezone.utc).isoformat(timespec="seconds")
        
        # with conn: 블록이 끝나면 commit, 예외가 나면 rollback. 연결은 닫지 않음.
        with conn:
            conn.execute(
                """
                INSERT INTO conversation_turns
                (save_id, npc_id, day, elapsed_minutes,
                 player_message, npc_dialogue, npc_emotion, created_at)
                VALUES (?, ?, ?, ?, ?, ?, ?, ?)
                """,
                (save_id, npc_id, day, elapsed_minutes,
                 player_message, npc_dialogue, npc_emotion_ko, created_at),
            )
            
    def get_recent_turns(self, save_id: str, npc_id: str, limit: int) -> list[ConversationTurn]:
        """최근 limit턴을 오래된 것부터 순서대로 반환함."""
        conn = self._require_connection()
        rows = conn.execute(
            """
            SELECT id, player_message, npc_dialogue, npc_emotion, day
            FROM conversation_turns
            WHERE save_id = ? AND npc_id = ?
            ORDER BY id DESC
            LIMIT ?
            """,
            (save_id, npc_id, limit),
        ).fetchall()
        
        # 최신 순으로 limit개를 가져왔으므로, 뒤집어서 대화가 일어난 순서로 맞춤.
        # SELECT 열 순서가 ConversationTurn 필드 순서와 같음.
        return [ConversationTurn(*row) for row in reversed(rows)]
    
    def get_turns_after(self, save_id: str, npc_id: str, after_turn_id: int, limit: int) -> list[ConversationTurn]:
        """after_turn_id 다음 턴부터 오래된 순서로 최대 limit턴을 반환함. 아직 기억으로 정리하지 않은 대화."""
        conn = self._require_connection()
        rows = conn.execute(
            """
            SELECT id, player_message, npc_dialogue, npc_emotion, day
            FROM conversation_turns
            WHERE save_id = ? AND npc_id = ? AND id > ?
            ORDER BY id
            LIMIT ?
            """,
            (save_id, npc_id, after_turn_id, limit),
        ).fetchall()
        return [ConversationTurn(*row) for row in rows]
        
    def get_latest_memory(self, save_id: str, npc_id: str) -> MemorySnapshot | None:
        """가장 최근에 정리한 장기 기억. 없으면 None."""
        conn = self._require_connection()
        row = conn.execute(
            """
            SELECT id, last_turn_id, facts, avoid_topics
            FROM memory_snapshots
            WHERE save_id = ? AND npc_id = ?
            ORDER BY id DESC
            LIMIT 1
            """,
            (save_id, npc_id),
        ).fetchone()
        if row is None:
            return None
            
        memory_id, last_turn_id, facts, avoid_topics = row
        return MemorySnapshot(memory_id, last_turn_id, json.loads(facts), json.loads(avoid_topics))
    
    def add_memory(
        self,
        save_id: str,
        npc_id: str,
        base_memory_id: int | None,
        last_turn_id: int,
        facts: list[str],
        avoid_topics: list[str],
    ) -> bool:
        """
        새 장기 기억을 저장함. 정리하는 동안 기록이 바뀌었으면 저장하지 않고 False를 반환함.
        - 다른 요청이 먼저 기억을 저장함: 최신 기억이 base_memory_id가 아님
        - 되돌리기로 정리한 대화가 지워짐: last_turn_id 턴이 없음
        """
        conn = self._require_connection()
        created_at = datetime.now(timezone.utc).isoformat(timespec="seconds")
        
        with conn:
            latest = self.get_latest_memory(save_id, npc_id)
            if (latest.memory_id if latest else None) != base_memory_id:
                return False
                
            # 시각은 마지막으로 정리한 턴에서 가져옴. 그 턴이 지워졌으면 아무것도 넣지 않음.
            cursor = conn.execute(
                """
                INSERT INTO memory_snapshots
                (save_id, npc_id, last_turn_id, day, elapsed_minutes, facts, avoid_topics, created_at)
                SELECT save_id, npc_id, id, day, elapsed_minutes, ?, ?, ?
                FROM conversation_turns
                WHERE id = ? AND save_id = ? AND npc_id = ?
                """,
                (json.dumps(facts, ensure_ascii=False), json.dumps(avoid_topics, ensure_ascii=False),
                created_at, last_turn_id, save_id, npc_id),
            )
        return cursor.rowcount == 1
    
    def delete_turns_from(self, save_id: str, day: int, elapsed_minutes: int) -> int:
        """(day, elapsed_minutes) 시각과 그 이후의 대화 턴과 장기 기억을 지우고, 지운 턴 개수를 반환함."""
        conn = self._require_connection()
        with conn:
            # 지운 대화를 정리한 기억도 함께 지움. 남은 기억 중 가장 최근 것이 다시 쓰임.
            conn.execute(
                """
                DELETE FROM memory_snapshots
                WHERE save_id = ?
                AND (day > ? OR (day = ? AND elapsed_minutes >= ?))
                """,
                (save_id, day, day, elapsed_minutes),
            )
            cursor = conn.execute(
                """
                DELETE FROM conversation_turns
                WHERE save_id = ?
                AND (day > ? OR (day = ? AND elapsed_minutes >= ?))
                """,
                (save_id, day, day, elapsed_minutes),
            )
        return cursor.rowcount
    
    def delete_save(self, save_id: str) -> int:
        """세이브 1개의 대화 기록과 장기 기억을 모두 지우고, 지운 턴 개수를 반환함."""
        conn = self._require_connection()
        with conn:
            conn.execute("DELETE FROM memory_snapshots WHERE save_id = ?", (save_id,))
            cursor = conn.execute(
                "DELETE FROM conversation_turns WHERE save_id = ?",
                (save_id,),
            )
        return cursor.rowcount
        
    def _require_connection(self) -> sqlite3.Connection:
        if self._conn is None:
            raise RuntimeError("MemoryStore.initialize()를 먼저 호출해야 함")
        return self._conn
