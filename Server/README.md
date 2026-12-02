# Server

백당근 AI 대화를 처리하는 Python(FastAPI) 서버입니다.
Unity는 이 서버만 호출하고, Groq API 키는 이 폴더의 `.env`에만 둡니다.

- 설계: 기획서 09장 (9.3 서버 파일 구성)
- 실제 코드는 2단계(Groq 모델 검증)와 8단계(AI 채팅 서버)에서 추가합니다.

## 환경 변수

`.env.example`을 복사해 `.env`를 만들고 키를 넣습니다. `.env`는 `.gitignore`로 커밋되지 않습니다.

## 설치

`Server` 폴더에서 가상 환경을 만들고 의존성을 설치합니다. Python 3.14에서 동작을 확인했습니다.

```powershell
py -3.14 -m venv .venv
Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass
.\.venv\Scripts\Activate.ps1
pip install -r requirements.txt
```

- `Set-ExecutionPolicy -Scope Process`는 지금 연 터미널 창에서만 `Activate.ps1` 실행을 허용합니다. 창을 닫으면 원래대로 돌아갑니다.
- 3.15에서는 의존성 설치를 확인하지 않았습니다.

## 2단계: Groq 모델 검증

`validation/` 폴더의 스크립트로 `openai/gpt-oss-120b`가 백당근 대화에 쓸 만한지 확인합니다.

```powershell
python validation/validate_groq.py --interval 9
```

Groq 토큰 한도(분당 8,000)에 걸리지 않으려면 호출 간격을 9초 정도로 둡니다. 결론은 [validation/RESULT.md](validation/RESULT.md)에 있습니다.

| 옵션 | 기본값 | 설명 |
|---|---|---|
| `--model` | `openai/gpt-oss-120b` | 검증할 Groq 모델 |
| `--effort` | `low` | 추론 강도 (`low`, `medium`, `high`). 여러 개면 쉼표로 구분 (`low,medium`) |
| `--format` | `json_schema` | 응답 형식 (`json_schema`, `json_object`) |
| `--repeat` | `3` | 테스트 케이스마다 반복 호출 횟수 |
| `--interval` | `2.0` | 호출 사이 대기 시간(초). 요청 한도 초과 방지용 |
| `--cases` | 전체 | 일부 케이스만 실행 (`first_meet,romance`) |

결과는 `validation/results/<시각>/`에 저장되고 Git에는 올라가지 않습니다.

- `raw.jsonl`: 호출 1회당 1줄의 원본 기록
- `summary.json`: 통과 기준 판정과 집계 값
- `review.md`: 사람이 말투를 직접 판정하는 표

결론은 `validation/RESULT.md`에 정리해 커밋합니다.
