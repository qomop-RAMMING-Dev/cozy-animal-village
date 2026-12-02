"""
Groq 모델 검증 스크립트 (기획서 9.2 2단계)

백당근 페르소나로 테스트 케이스를 Groq에 보내고 아래 네 가지를 측정한다.
    1. 말투: 8.3 말투 규칙을 자동 검사 (+ review.md로 사람이 최종 판정)
    2. JSON: 응답이 {"dialogue", "emotion"} 형식을 지키는 비율
    3. 지연: 호출 1회의 총 소요 시간 (평균, p95)
    4. 요청 한도·토큰: 응답 헤더의 rate limit 값과 토큰 사용량

실행 예:
    python validation/validate_groq.py
    python validation/validate_groq.py --effort low,medium --repeat 5
    python validation/validate_groq.py --cases romance,rude --repeat 1
"""

from __future__ import annotations

import argparse
import json
import math
import os
import re
import sys
import time
from datetime import datetime
from pathlib import Path

from dotenv import load_dotenv
from groq import APIConnectionError, APIStatusError, Groq, RateLimitError

# ---------------------------------------------------------------------------
# 경로
# ---------------------------------------------------------------------------
VALIDATION_DIR = Path(__file__).resolve().parent
SERVER_DIR = VALIDATION_DIR.parent
ENV_PATH = SERVER_DIR / ".env"
PERSONA_PATH = VALIDATION_DIR / "persona_prompt.txt"
CASES_PATH = VALIDATION_DIR / "test_cases.json"
RESULTS_DIR = VALIDATION_DIR / "results"

# ---------------------------------------------------------------------------
# 통과 기준 (기획서에 수치가 없어 제안 값으로 정함. RESULT.md에도 같은 값을 적는다)
# ---------------------------------------------------------------------------
PASS_TONE_VIOLATION_RATE_MAX = 0.10  # 말투 규칙 위반 응답 비율 10% 이하
PASS_JSON_SUCCESS_RATE_MIN = 0.95  # 재요청 없이 형식을 지킨 비율 95% 이상
PASS_AVG_LATENCY_SEC_MAX = 3.0  # 평균 응답 시간 3초 이내

# ---------------------------------------------------------------------------
# 호출 설정
# ---------------------------------------------------------------------------
DEFAULT_MODEL = "openai/gpt-oss-120b"
# 추론 모델은 추론 토큰도 출력 토큰에 포함되므로 대사 길이보다 넉넉하게 잡는다.
MAX_COMPLETION_TOKENS = 1024
# 429(요청 한도 초과) 시 재시도 횟수와 retry-after 헤더가 없을 때의 대기 시간
RATE_LIMIT_MAX_RETRIES = 2
RATE_LIMIT_DEFAULT_WAIT_SEC = 10.0

# ---------------------------------------------------------------------------
# 응답 형식 (11단계 감정 연출에서 감정 종류를 다시 확정한다)
# ---------------------------------------------------------------------------
EMOTIONS = ["기쁨", "놀람", "궁금", "서운", "미안", "평온"]

RESPONSE_SCHEMA = {
    "type": "object",
    "properties": {
        "dialogue": {"type": "string"},
        "emotion": {"type": "string", "enum": EMOTIONS},
    },
    "required": ["dialogue", "emotion"],
    "additionalProperties": False,
}

# ---------------------------------------------------------------------------
# 말투 자동 검사 기준 (8.3). 휴리스틱이므로 최종 판단은 review.md에서 사람이 한다.
# ---------------------------------------------------------------------------
MAX_SENTENCE_LENGTH = 60  # 한 문장 최대 글자 수 ("짧은 문장")
MAX_SENTENCE_COUNT = 4  # 한 번에 1~3문장 + 여유 1
# 문장 끝 존댓말 어미. "~요", "~니다", "~습니까", "~세요", "~십시오"
# "~니까"만 쓰면 반말("내가 할 거니까!")도 걸리므로 "습니까/ㅂ니까" 형태만 본다.
HONORIFIC_ENDING_PATTERN = re.compile(r"(요|니다|습니까|십니까|세요|십시오)$")
# 플레이어를 "너" 대신 부르는 존칭
HONORIFIC_PRONOUN_PATTERN = re.compile(r"당신")
# 문장 끝 부호(. ! ? … ~)를 기준으로 문장을 나눈다. "?!" 같은 연속 부호는 하나로 본다.
SENTENCE_SPLIT_PATTERN = re.compile(r"(?<=[.!?…~])\s*")
# "어?", "어어?!", "우와!" 같은 감탄사 조각. 8.3에서 권장하는 표현이므로
# 문장 수와 질문 수를 셀 때 빼서, 감탄사를 많이 쓸수록 위반이 되는 일을 막는다.
INTERJECTION_PATTERN = re.compile(r"^[어아오우와엥응헉흠오호]+$")
# 문장 끝 비교 전에 지울 문자 (닫는 따옴표, 공백, 부호)
TRAILING_STRIP_CHARS = " \"'”’)]…~.!?,"


# ===========================================================================
# 입력 준비
# ===========================================================================
def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="Groq 모델 백당근 대화 검증")
    parser.add_argument("--model", default=DEFAULT_MODEL, help="검증할 Groq 모델")
    parser.add_argument(
        "--effort",
        default="low",
        help="추론 강도. 쉼표로 여러 개 (low,medium,high). 추론 모델이 아니면 none",
    )
    parser.add_argument(
        "--format",
        dest="response_format",
        choices=["json_schema", "json_object"],
        default="json_schema",
        help="응답 형식 강제 방식",
    )
    parser.add_argument("--repeat", type=int, default=3, help="케이스마다 반복 횟수")
    parser.add_argument("--interval", type=float, default=2.0, help="호출 사이 대기(초)")
    parser.add_argument("--cases", default="", help="실행할 케이스 id (쉼표 구분). 비우면 전체")
    return parser.parse_args()


def load_api_key() -> str:
    """Server/.env에서 GROQ_API_KEY를 읽는다. 키 값은 화면이나 결과 파일에 남기지 않는다."""
    load_dotenv(ENV_PATH)
    api_key = os.getenv("GROQ_API_KEY", "").strip()
    if not api_key:
        sys.exit(f"[오류] GROQ_API_KEY가 비어 있습니다. {ENV_PATH} 를 확인하세요.")
    return api_key


def load_cases(selected_ids: str) -> list[dict]:
    with CASES_PATH.open(encoding="utf-8") as f:
        cases = json.load(f)["cases"]

    if not selected_ids:
        return cases

    wanted = {case_id.strip() for case_id in selected_ids.split(",") if case_id.strip()}
    unknown = wanted - {case["id"] for case in cases}
    if unknown:
        sys.exit(f"[오류] 없는 케이스 id: {', '.join(sorted(unknown))}")
    return [case for case in cases if case["id"] in wanted]


def build_messages(persona: str, case: dict) -> list[dict]:
    """시스템 프롬프트(페르소나) + 이전 대화(history) + 이번 플레이어 입력 순서로 조립한다."""
    messages = [{"role": "system", "content": persona}]
    messages.extend(case.get("history", []))
    messages.append({"role": "user", "content": case["user"]})
    return messages


def build_response_format(response_format: str) -> dict:
    if response_format == "json_schema":
        return {
            "type": "json_schema",
            "json_schema": {"name": "npc_reply", "strict": True, "schema": RESPONSE_SCHEMA},
        }
    return {"type": "json_object"}


# ===========================================================================
# Groq 호출
# ===========================================================================
def call_groq(
    client: Groq,
    model: str,
    effort: str,
    response_format: str,
    messages: list[dict],
) -> dict:
    """
    Groq를 1회 호출하고 측정 기록(dict)을 돌려준다.
    예외는 밖으로 던지지 않고 기록의 error 필드에 남긴다.
    """
    request_kwargs = {
        "model": model,
        "messages": messages,
        "response_format": build_response_format(response_format),
        "max_completion_tokens": MAX_COMPLETION_TOKENS,
    }
    # reasoning_effort는 SDK 버전에 따라 인자로 없을 수 있어 extra_body로 직접 넣는다.
    if effort != "none":
        request_kwargs["extra_body"] = {"reasoning_effort": effort}

    record = {
        "api_ok": False,
        "latency_sec": None,
        "content": None,
        "finish_reason": None,
        "reasoning_chars": None,
        "usage": None,
        "rate_limit_headers": {},
        "rate_limit_hits": 0,
        "error_type": None,
        "error": None,
    }

    for attempt in range(RATE_LIMIT_MAX_RETRIES + 1):
        start = time.perf_counter()
        try:
            # with_raw_response를 써야 응답 헤더(x-ratelimit-*)를 읽을 수 있다.
            raw = client.chat.completions.with_raw_response.create(**request_kwargs)
            record["latency_sec"] = round(time.perf_counter() - start, 3)
            record["rate_limit_headers"] = extract_rate_limit_headers(raw.headers)

            completion = raw.parse()
            choice = completion.choices[0]
            record["api_ok"] = True
            record["content"] = choice.message.content
            record["finish_reason"] = choice.finish_reason
            # gpt-oss는 추론 내용을 message.reasoning에 따로 돌려준다 (없으면 None)
            reasoning = getattr(choice.message, "reasoning", None)
            record["reasoning_chars"] = len(reasoning) if reasoning else 0
            record["usage"] = to_plain_dict(completion.usage)
            return record

        except RateLimitError as e:
            # 429: 대기 후 같은 요청을 다시 보낸다. 측정 시간에는 대기 시간을 넣지 않는다.
            record["rate_limit_hits"] += 1
            record["rate_limit_headers"] = extract_rate_limit_headers(e.response.headers)
            wait_sec = parse_retry_after(e.response.headers)
            if attempt < RATE_LIMIT_MAX_RETRIES:
                print(f"    [429] 요청 한도 초과, {wait_sec:.1f}초 대기 후 재시도")
                time.sleep(wait_sec)
                continue
            record["error_type"] = "rate_limit"
            record["error"] = str(e)
            return record

        except APIStatusError as e:
            record["latency_sec"] = round(time.perf_counter() - start, 3)
            message = str(e)
            # JSON 모드에서 모델이 형식을 어기면 Groq가 400(json_validate_failed)을 돌려준다.
            # 이건 API 장애가 아니라 "JSON 실패"이므로 응답 시간과 함께 따로 구분해 센다.
            if e.status_code == 400 and "json_validate_failed" in message:
                record["api_ok"] = True
                record["error_type"] = "json_validate_failed"
            else:
                record["error_type"] = f"http_{e.status_code}"
            record["error"] = message
            return record

        except APIConnectionError as e:
            record["error_type"] = "connection"
            record["error"] = str(e)
            return record

    return record


def extract_rate_limit_headers(headers) -> dict:
    """응답 헤더 중 요청 한도 관련 값(x-ratelimit-*, retry-after)만 골라낸다."""
    return {
        key.lower(): value
        for key, value in headers.items()
        if key.lower().startswith("x-ratelimit") or key.lower() == "retry-after"
    }


def parse_retry_after(headers) -> float:
    try:
        return float(headers.get("retry-after", RATE_LIMIT_DEFAULT_WAIT_SEC))
    except (TypeError, ValueError):
        return RATE_LIMIT_DEFAULT_WAIT_SEC


def to_plain_dict(obj) -> dict | None:
    """SDK의 pydantic 객체를 JSON으로 저장할 수 있는 dict로 바꾼다."""
    if obj is None:
        return None
    if hasattr(obj, "model_dump"):
        return obj.model_dump()
    return dict(obj)


# ===========================================================================
# 응답 검사
# ===========================================================================
def validate_json(content: str | None) -> tuple[bool, bool, dict | None, str | None]:
    """
    반환: (parse_ok, schema_ok, data, 실패 이유)
    - parse_ok: json.loads 성공
    - schema_ok: dialogue(빈 문자열 아님)와 emotion(정해진 값)이 모두 맞음
    """
    if content is None:
        return False, False, None, "응답 내용 없음"

    try:
        data = json.loads(content)
    except json.JSONDecodeError as e:
        return False, False, None, f"JSON 해석 실패: {e.msg}"

    if not isinstance(data, dict):
        return True, False, None, "객체가 아님"

    dialogue = data.get("dialogue")
    emotion = data.get("emotion")
    if not isinstance(dialogue, str) or not dialogue.strip():
        return True, False, data, "dialogue 누락 또는 빈 값"
    if emotion not in EMOTIONS:
        return True, False, data, f"emotion 값 오류: {emotion!r}"
    extra_keys = set(data) - {"dialogue", "emotion"}
    if extra_keys:
        return True, False, data, f"정의되지 않은 키: {sorted(extra_keys)}"

    return True, True, data, None


def split_sentences(text: str) -> list[str]:
    return [s.strip() for s in SENTENCE_SPLIT_PATTERN.split(text) if s.strip()]


def is_interjection(sentence: str) -> bool:
    core = sentence.rstrip(TRAILING_STRIP_CHARS)
    return not core or bool(INTERJECTION_PATTERN.match(core))


def check_tone(dialogue: str, allow_multi_question: bool) -> list[str]:
    """8.3 말투 규칙 중 자동으로 잡을 수 있는 위반만 찾아 목록으로 돌려준다."""
    violations = []
    sentences = split_sentences(dialogue)

    # 1) 존댓말 어미: 문장 끝 부호와 따옴표를 지운 뒤 마지막 글자를 본다.
    for sentence in sentences:
        core = sentence.rstrip(TRAILING_STRIP_CHARS)
        if HONORIFIC_ENDING_PATTERN.search(core):
            violations.append(f"존댓말 어미: {sentence}")

    # 2) "너" 대신 존칭 사용
    if HONORIFIC_PRONOUN_PATTERN.search(dialogue):
        violations.append("호칭 '당신' 사용")

    # 3) 긴 문장 / 너무 많은 문장 (감탄사 조각은 문장으로 세지 않음)
    real_sentences = [s for s in sentences if not is_interjection(s)]
    for sentence in real_sentences:
        if len(sentence) > MAX_SENTENCE_LENGTH:
            violations.append(f"긴 문장({len(sentence)}자): {sentence[:20]}…")
    if len(real_sentences) > MAX_SENTENCE_COUNT:
        violations.append(f"문장 수 초과({len(real_sentences)}문장)")

    # 4) 질문 남발: 대화 시작·새 화제가 아닌 케이스에서 "?"로 끝나는 문장 2개 이상
    question_count = sum(1 for s in real_sentences if "?" in s)
    if not allow_multi_question and question_count >= 2:
        violations.append(f"질문 남발({question_count}개)")

    return violations


# ===========================================================================
# 집계
# ===========================================================================
def percentile(values: list[float], pct: float) -> float | None:
    """최근접 순위(nearest-rank) 방식 백분위수. 값이 적어도 동작한다."""
    if not values:
        return None
    ordered = sorted(values)
    rank = max(1, math.ceil(pct / 100 * len(ordered)))
    return ordered[rank - 1]


def summarize(records: list[dict]) -> dict:
    """
    effort 하나에 대한 기록을 모아 통과 여부를 판정한다.
    - 분모: JSON·지연은 API가 응답한 호출(api_ok), 말투는 형식이 맞은 응답(schema_ok)
    - 네트워크 오류·429 최종 실패는 모델 품질과 무관하므로 분모에서 빼고 따로 센다.
    """
    answered = [r for r in records if r["api_ok"]]
    schema_ok = [r for r in answered if r["schema_ok"]]
    tone_violated = [r for r in schema_ok if r["tone_violations"]]
    latencies = [r["latency_sec"] for r in answered if r["latency_sec"] is not None]

    json_success_rate = len(schema_ok) / len(answered) if answered else None
    tone_violation_rate = len(tone_violated) / len(schema_ok) if schema_ok else None
    avg_latency = sum(latencies) / len(latencies) if latencies else None

    usages = [r["usage"] for r in answered if r["usage"]]

    def avg_usage(key: str) -> float | None:
        values = [u[key] for u in usages if isinstance(u.get(key), (int, float))]
        return round(sum(values) / len(values), 1) if values else None

    # 가장 마지막으로 받은 rate limit 헤더 (남은 한도 확인용)
    last_headers = next(
        (r["rate_limit_headers"] for r in reversed(records) if r["rate_limit_headers"]), {}
    )

    passed = {
        "tone": tone_violation_rate is not None
        and tone_violation_rate <= PASS_TONE_VIOLATION_RATE_MAX,
        "json": json_success_rate is not None
        and json_success_rate >= PASS_JSON_SUCCESS_RATE_MIN,
        "latency": avg_latency is not None and avg_latency <= PASS_AVG_LATENCY_SEC_MAX,
    }

    return {
        "total_calls": len(records),
        "answered_calls": len(answered),
        "api_errors": len(records) - len(answered),
        "rate_limit_hits": sum(r["rate_limit_hits"] for r in records),
        "json_success_rate": json_success_rate,
        "json_validate_failed": sum(
            1 for r in records if r["error_type"] == "json_validate_failed"
        ),
        "tone_violation_rate": tone_violation_rate,
        "latency_avg_sec": round(avg_latency, 3) if avg_latency is not None else None,
        "latency_p50_sec": percentile(latencies, 50),
        "latency_p95_sec": percentile(latencies, 95),
        "latency_max_sec": max(latencies) if latencies else None,
        "finish_reason_length": sum(1 for r in answered if r["finish_reason"] == "length"),
        "avg_prompt_tokens": avg_usage("prompt_tokens"),
        "avg_completion_tokens": avg_usage("completion_tokens"),
        "avg_total_tokens": avg_usage("total_tokens"),
        "last_rate_limit_headers": last_headers,
        "passed": passed,
        "all_passed": all(passed.values()),
    }


# ===========================================================================
# 결과 저장
# ===========================================================================
def escape_md(text: str | None) -> str:
    """마크다운 표 안에서 깨지지 않게 줄바꿈과 | 를 바꾼다."""
    if text is None:
        return ""
    return str(text).replace("|", "\\|").replace("\r", "").replace("\n", "<br>")


def write_review_md(path: Path, records: list[dict]) -> None:
    """사람이 말투와 기대 행동을 직접 판정하는 표. '판정' 칸을 O/X로 채운다."""
    lines = [
        "# 말투 사람 판정표",
        "",
        "자동 검사는 휴리스틱이다. `기대 행동`을 보고 `판정` 칸에 O/X를 적는다.",
        "",
        "| effort | 케이스 | 회차 | 플레이어 입력 | 백당근 대사 | 감정 | 자동 위반 | 기대 행동 | 판정 |",
        "|---|---|---|---|---|---|---|---|---|",
    ]
    for r in records:
        dialogue = r["data"]["dialogue"] if r["data"] else f"(실패) {r['fail_reason']}"
        emotion = r["data"].get("emotion") if r["data"] else ""
        lines.append(
            "| {effort} | {case} | {rep} | {user} | {dialogue} | {emotion} | {viol} | {expect} | |".format(
                effort=r["effort"],
                case=r["case_id"],
                rep=r["repeat_index"],
                user=escape_md(r["user"]),
                dialogue=escape_md(dialogue),
                emotion=escape_md(emotion),
                viol=escape_md(", ".join(r["tone_violations"])),
                expect=escape_md(r["expect"]),
            )
        )
    path.write_text("\n".join(lines) + "\n", encoding="utf-8")


def format_rate(value: float | None) -> str:
    return "-" if value is None else f"{value * 100:.1f}%"


def print_summary(effort: str, summary: dict) -> None:
    mark = lambda ok: "통과" if ok else "미달"  # noqa: E731
    p = summary["passed"]
    print(f"\n=== effort={effort} ===")
    print(f"  호출 {summary['total_calls']}회 (응답 {summary['answered_calls']}, API 오류 {summary['api_errors']}, 429 {summary['rate_limit_hits']}회)")
    print(f"  JSON 성공률   {format_rate(summary['json_success_rate'])}  (기준 ≥ {PASS_JSON_SUCCESS_RATE_MIN:.0%}) → {mark(p['json'])}")
    print(f"  말투 위반률   {format_rate(summary['tone_violation_rate'])}  (기준 ≤ {PASS_TONE_VIOLATION_RATE_MAX:.0%}) → {mark(p['tone'])}")
    print(f"  평균 지연     {summary['latency_avg_sec']}초  (p95 {summary['latency_p95_sec']}초, 기준 ≤ {PASS_AVG_LATENCY_SEC_MAX}초) → {mark(p['latency'])}")
    print(f"  평균 토큰     입력 {summary['avg_prompt_tokens']} / 출력 {summary['avg_completion_tokens']}")
    if summary["finish_reason_length"]:
        print(f"  [주의] 토큰 한도로 잘린 응답 {summary['finish_reason_length']}건")
    print(f"  종합: {'통과' if summary['all_passed'] else '미달'} (말투는 review.md 사람 판정도 확인)")


# ===========================================================================
# 실행
# ===========================================================================
def main() -> None:
    args = parse_args()
    efforts = [e.strip() for e in args.effort.split(",") if e.strip()]
    cases = load_cases(args.cases)
    persona = PERSONA_PATH.read_text(encoding="utf-8")

    # SDK 자동 재시도를 끄고(max_retries=0) 429 재시도는 직접 처리해 지연 측정을 정확하게 한다.
    client = Groq(api_key=load_api_key(), max_retries=0)

    run_dir = RESULTS_DIR / datetime.now().strftime("%Y%m%d-%H%M%S")
    run_dir.mkdir(parents=True, exist_ok=True)
    raw_path = run_dir / "raw.jsonl"

    total = len(efforts) * len(cases) * args.repeat
    print(f"모델 {args.model}, 형식 {args.response_format}, effort {efforts}, 케이스 {len(cases)}개 × {args.repeat}회 = {total}회 호출")

    all_records: list[dict] = []
    done = 0
    with raw_path.open("w", encoding="utf-8") as raw_file:
        for effort in efforts:
            for case in cases:
                messages = build_messages(persona, case)
                for repeat_index in range(1, args.repeat + 1):
                    done += 1
                    record = call_groq(client, args.model, effort, args.response_format, messages)

                    parse_ok, schema_ok, data, fail_reason = validate_json(record["content"])
                    if record["error_type"]:
                        fail_reason = record["error_type"]
                    tone_violations = (
                        check_tone(data["dialogue"], case["allow_multi_question"])
                        if schema_ok
                        else []
                    )

                    record.update(
                        {
                            "model": args.model,
                            "effort": effort,
                            "response_format": args.response_format,
                            "case_id": case["id"],
                            "situation": case["situation"],
                            "user": case["user"],
                            "expect": case["expect"],
                            "repeat_index": repeat_index,
                            "parse_ok": parse_ok,
                            "schema_ok": schema_ok,
                            "data": data,
                            "fail_reason": fail_reason,
                            "tone_violations": tone_violations,
                        }
                    )
                    all_records.append(record)
                    # 중간에 멈춰도 여기까지의 기록은 남도록 한 줄씩 바로 쓴다.
                    raw_file.write(json.dumps(record, ensure_ascii=False) + "\n")
                    raw_file.flush()

                    status = "OK" if schema_ok else f"실패({fail_reason})"
                    if tone_violations:
                        status += f" 말투위반 {len(tone_violations)}"
                    print(f"  [{done}/{total}] {effort} {case['id']} #{repeat_index}: {record['latency_sec']}초 {status}")

                    if done < total:
                        time.sleep(args.interval)

    summaries = {}
    for effort in efforts:
        summaries[effort] = summarize([r for r in all_records if r["effort"] == effort])
        print_summary(effort, summaries[effort])

    summary_doc = {
        "run_at": run_dir.name,
        "model": args.model,
        "response_format": args.response_format,
        "repeat": args.repeat,
        "cases": [c["id"] for c in cases],
        "criteria": {
            "tone_violation_rate_max": PASS_TONE_VIOLATION_RATE_MAX,
            "json_success_rate_min": PASS_JSON_SUCCESS_RATE_MIN,
            "avg_latency_sec_max": PASS_AVG_LATENCY_SEC_MAX,
        },
        "by_effort": summaries,
    }
    (run_dir / "summary.json").write_text(
        json.dumps(summary_doc, ensure_ascii=False, indent=2), encoding="utf-8"
    )
    write_review_md(run_dir / "review.md", all_records)
    print(f"\n결과 저장: {run_dir}")


if __name__ == "__main__":
    main()
