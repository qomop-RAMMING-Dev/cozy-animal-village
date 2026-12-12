"""
SQLite 대화 기록 저장소

- 대화 턴 저장, 최근 N턴 조회
- 대화가 일어난 게임 시각(day, elapsed_minutes)을 함께 저장함.
- 이어하기 시 저장 시각 이후의 기록을 지우는 기준으로 씀.
"""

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


@dataclass(frozen=True)
class ConversationTurn:
    """대화 1턴 (플레이어 말 + NPC 대답). prompt_builder가 최근 대화로 사용함."""
    
    player_message: str
    npc_dialogue: str
    npc_emotion_ko: str
    day: int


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
            SELECT player_message, npc_dialogue, npc_emotion, day
            FROM conversation_turns
            WHERE save_id = ? AND npc_id = ?
            ORDER BY id DESC
            LIMIT ?
            """,
            (save_id, npc_id, limit),
        ).fetchall()
        
        # 최신 순으로 limit개를 가져왔으므로, 뒤집어서 대화가 일어난 순서로 맞춤
        return [
            ConversationTurn(
                player_message=player_message,
                npc_dialogue=npc_dialogue,
                npc_emotion_ko=npc_emotion,
                day=day,
            )
            for player_message, npc_dialogue, npc_emotion, day in reversed(rows)
        ]
    
    def delete_turns_from(self, save_id: str, day: int, elapsed_minutes: int) -> int:
        """(day, elapsed_minutes) 시각과 그 이후의 대화 턴을 지우고, 지운 개수를 반환함."""
        conn = self._require_connection()
        with conn:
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
        """세이브 1개의 대화 기록을 모두 지우고, 지운 개수를 반환함."""
        conn = self._require_connection()
        with conn:
            cursor = conn.execute(
                "DELETE FROM conversation_turns WHERE save_id = ?",
                (save_id,),
            )
        return cursor.rowcount
        
    def _require_connection(self) -> sqlite3.Connection:
        if self._conn is None:
            raise RuntimeError("MemoryStore.initialize()를 먼저 호출해야 함")
        return self._conn
