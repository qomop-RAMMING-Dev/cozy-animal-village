# Server

백당근 AI 대화를 처리하는 Python(FastAPI) 서버입니다.
Unity는 이 서버만 호출하고, Groq API 키는 이 폴더의 `.env`에만 둡니다.

- 설계: 기획서 09장 (9.3 서버 파일 구성)
- 실제 코드는 2단계(Groq 모델 검증)와 8단계(AI 채팅 서버)에서 추가합니다.

## 환경 변수

`.env.example`을 복사해 `.env`를 만들고 키를 넣습니다. `.env`는 `.gitignore`로 커밋되지 않습니다.
