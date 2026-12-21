# QA-REPORT — FND-02: Contract .NET ↔ Agent + Gemini adapter

Trạng thái lỗi: `OPEN` → `FIXED` (executor) → `VERIFIED` / `REOPENED` (QA) · `WONT_FIX` (executor, kèm lý do; chỉ Medium/Low hoặc ngoài SPEC)

---

## Vòng 1 — 2026-12-21 — **FAIL**

### Kiểm tra tự động

| Lệnh | Kết quả |
| :--- | :--- |
| `dotnet build backend/EasyTravel.sln` | ✅ 0 warning, 0 error |
| `dotnet format backend/EasyTravel.sln --verify-no-changes` | ✅ (trước và sau khi QA thêm test) |
| `dotnet test backend/EasyTravel.sln` (trước khi QA thêm test) | ✅ Shared.Kernel 4/4 · Architecture 48/48 · Shared.AgentClient 8/8 · Host 6/6 |
| `dotnet test backend/tests/Shared.AgentClient.Tests` (sau khi QA thêm test) | ❌ 16 passed, 3 failed — `Returns_INTERNAL_when_delta_payload_omits_text`, `Returns_INTERNAL_when_delta_text_is_not_a_string`, `Returns_INTERNAL_when_error_payload_omits_message` ném `KeyNotFoundException` / `InvalidOperationException` |
| `dotnet test backend/tests/Architecture.Tests` (sau khi QA thêm test) | ✅ 54/54 |
| `dotnet test backend/tests/Host.Tests` (sau khi QA thêm test) | ✅ 7/7 |
| Agent: `ruff check .` · `ruff format --check .` · `mypy src` · `lint-imports` | ✅ ruff sạch · 24 files formatted · mypy 0 issues / 17 files · import-linter 4 kept |
| Agent: `pytest` (trước khi QA thêm test) | ✅ 24 passed |
| Agent: `pytest` (sau khi QA thêm test) | ❌ 33 passed, 1 failed — `test_missing_token_with_invalid_json_returns_401` nhận `422` thay vì `401` |
| Web: `npm run lint` · `npm run type-check` · `npm run test:unit -- --run` · `npm run build` | ✅ 8/8 |
| E2E `fake`: Agent `--host 127.0.0.1 --port 8001`, `curl -N POST /v1/chat/stream` | ✅ `200`, body khớp byte-for-byte `chat-stream-ok.sse` (10 `delta`, 1 `done`); không token → `401`, body không có `Traceback` |
| Smoke Gemini thật (AC-9) | ✅ `200`, 41 `delta` tiếng Việt, 1 `done`, 0 `error`. Log uvicorn và body không chứa API key |

### Đối chiếu Acceptance criteria

| AC | Code | Test | Kết quả |
| :--- | :--- | :--- | :--- |
| AC-1 | `agent/src/easytravel_agent/graph/chat.py`, `api/chat.py`, `adapters/fake_llm.py` | `test_run_chat_emits_deltas_then_done`, `test_chat_stream_matches_shared_contract_fixture`, `test_api_emits_timeout_after_partial_delta_without_done`; E2E fake | ✅ |
| AC-2 | `agent/src/easytravel_agent/api/chat.py` | Token thiếu/sai + body JSON hợp lệ hoặc sai schema → `401`. Body JSON không parse được mà thiếu token → `422` (`QA-2`). Boundary `422` cho blank / >4000 / >50. Body không lộ stack hay token | ❌ `QA-2` |
| AC-3 | `agent/src/easytravel_agent/config/settings.py` | `test_gemini_provider_requires_api_key`, `test_gemini_provider_requires_model` | ✅ |
| AC-4 | `agent/src/easytravel_agent/graph/chat.py` | `test_run_chat_emits_timeout_error_event`, `test_api_emits_llm_timeout_error_event`, timeout sau `delta` một phần | ✅ |
| AC-5 | `backend/src/Shared/Shared.AgentClient/AgentClient.cs` | Retry `502`/`503`, lỗi kết nối, connect timeout, first-event timeout, idle timeout, `401`, JSON không parse được: pass. JSON hợp lệ nhưng thiếu field / sai kiểu: ném exception (`QA-1`) | ❌ `QA-1` |
| AC-6 | `contracts/agent/v1/`, `AgentClient`, `FakeLLMAdapter` | xUnit parse fixture; pytest so khớp fixture; E2E fake khớp byte-for-byte | ✅ |
| AC-7 | `Architecture.Tests`, `agent/pyproject.toml` import-linter | Architecture 54/54 gồm test module mỏng do QA thêm; `lint-imports` 4 kept (`graph` không import `adapters`; `api` không import trực tiếp `google`) | ✅ |
| AC-8 | `api/chat.py` log, `AgentClient` log | `test_chat_stream_does_not_log_message_content_or_token`, `Logs_do_not_include_chat_content_or_internal_token`; smoke log sạch | ✅ |
| AC-9 | `adapters/gemini_llm.py` | Smoke `curl -N` với provider `gemini`: 41 `delta` tiếng Việt rồi `done` | ✅ |

### Danh sách lỗi

| ID | Mức | Vị trí | Mô tả | Cách khắc phục | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| QA-1 | High | `backend/src/Shared/Shared.AgentClient/AgentClient.cs:211`, `:232`, `:249` | `ParseSseItem` chỉ bắt `JsonException`. Payload SSE là JSON hợp lệ nhưng thiếu `text`/`code`/`message`, hoặc `text` không phải chuỗi, làm `GetProperty`/`GetString` ném `KeyNotFoundException` hoặc `InvalidOperationException` ra `StreamChatAsync`. SPEC §8 và contract §6 yêu cầu JSON hỏng thành 1 event `INTERNAL` và không ném exception. Test QA tái hiện: 3 test fail. | Dùng `TryGetProperty` và kiểm tra `ValueKind`; bắt thêm `KeyNotFoundException`, `InvalidOperationException` (và `FormatException` nếu có) rồi trả `AgentStreamEvent.Error("INTERNAL", ...)`. Giữ 3 test QA xanh. | FIXED — cập nhật `ParseDelta`/`ParseDone`/`ParseError` kiểm tra `ValueKind` + `TryGetProperty` và bắt thêm `KeyNotFoundException`/`InvalidOperationException`/`FormatException`, trả `AgentStreamEvent.Error("INTERNAL", ...)`; `Shared.AgentClient.Tests` 19/19 pass. |
| QA-2 | High | `agent/src/easytravel_agent/api/chat.py:71`, `:113` | AC-2 yêu cầu thiếu hoặc sai `X-Internal-Token` trả `401` và không mở stream. Với body JSON hợp lệ (kể cả sai schema) thì đúng `401`. Với body không phải JSON (`{not-json`) và không có token, FastAPI trả `422` trước khi `verify_internal_token` chạy. Test `test_missing_token_with_invalid_json_returns_401` fail (`422 == 401`). Stream không mở và LLM không bị gọi, nhưng mã HTTP không khớp AC. | Kiểm tra token trước khi parse body, ví dụ middleware hoặc exception handler cho `RequestValidationError`/`json` decode trên `/v1/chat/stream`: nếu token thiếu/sai thì trả `401`, không trả `422`. | FIXED — tách `is_valid_internal_token` và thêm HTTP middleware trong `api/app.py` kiểm tra `X-Internal-Token` trước khi FastAPI parse body cho `/v1/chat/stream`; `pytest` 34/34 pass. |
| QA-3 | Medium | `agent/src/easytravel_agent/graph/chat.py:39`, `agent/src/easytravel_agent/adapters/gemini_llm.py:68` | Exception không mong đợi bị map thành SSE `INTERNAL` và không được log. Response và log không lộ chi tiết (đúng AC-8), nhưng vận hành không truy được loại lỗi. Checklist yêu cầu lỗi external/LLM phải được log, không nuốt im lặng. | Log `warning` kèm loại exception và `conversationId`/`requestId` nếu có; không log `str(exc)`, nội dung chat, API key hay token. | FIXED — thêm `logger.warning` chỉ ghi `type(exc).__name__` (và HTTP `code` ở Gemini adapter) trong `adapters/gemini_llm.py` và `graph/chat.py`, không log `str(exc)`/content/key/token. |
| QA-4 | Medium | `agent/src/easytravel_agent/api/chat.py:113`, `docs/agent-contract.md` §5 | HTTP `422` trả body FastAPI `{"detail":[...]}` và không có `code: INVALID_REQUEST` như bảng contract. `Shared.AgentClient` tự gán `INVALID_REQUEST` từ status nên phía `IAgentClient` vẫn đúng; client đọc thẳng Agent API thì không thấy mã lỗi. Probe: `422_has_INVALID_REQUEST=False`. | Thêm exception handler trả `{"code":"INVALID_REQUEST","message":"...","retryable":false}` cho `422` của `/v1/chat/stream`, hoặc sửa contract nếu chấp nhận body FastAPI mặc định. | FIXED — thêm `RequestValidationError` handler trong `api/app.py` cho `/v1/chat/stream` trả `422` với `{"code":"INVALID_REQUEST","message":"Yêu cầu tới trợ lý AI không hợp lệ.","retryable":false}`. |
| QA-5 | Low | `README.md:96`, `README.md:97` | Bảng lệnh README gọi `ruff` / `mypy` / `lint-imports` / `pytest` không qua `.\.venv\Scripts\...`, lệch Profile §4. Máy sạch có thể gọi nhầm Python hệ thống. Lệnh chạy Agent đã dùng venv. | Sửa hai dòng đó dùng interpreter/tool trong `.venv`, giống lệnh `uvicorn`. | FIXED — sửa hai dòng Agent lint/test trong bảng lệnh `README.md` dùng `.\.venv\Scripts\...` khớp Profile §4. |

### Test QA đã thêm
- `backend/tests/Shared.AgentClient.Tests/AgentClientTests.cs` — serialize `role` thành `"user"`/`"assistant"`; retry `502`; lỗi kết nối; connect timeout; `422` → `INVALID_REQUEST`; `500` không retry; stream đứt sau event đầu; log không chứa content/token — pass. Ba test payload SSE thiếu field / sai kiểu — **fail** (`QA-1`).
- `backend/tests/Architecture.Tests/ProjectReferenceTests.cs`, `LayerDependencyTests.cs` — module mỏng Users/KB/Feedback và Contracts không tham chiếu / không phụ thuộc `Shared.AgentClient` — pass.
- `backend/tests/Host.Tests/HealthEndpointTests.cs` — fail-fast khi `Agent:InternalToken` rỗng — pass.
- `agent/tests/test_api_chat.py` — `/health` không cần token; boundary `422`/`200`; `401` không gọi LLM; timeout qua API; lỗi LLM không lộ chi tiết — pass. `test_missing_token_with_invalid_json_returns_401` — **fail** (`QA-2`).
- `agent/tests/test_graph_chat.py` — timeout sau `delta` một phần, không phát `done` — pass.
- `agent/tests/test_gemini_llm.py` — `APIError` 504 map sang `LLMTimeoutError` — pass.

### Ngoài phạm vi (không tính verdict)
- `PLAN.md` ghi AC-9 chưa chạy vì `.env` chưa có key/model. Lúc QA, `.env` local (gitignored, không commit) đã có cấu hình Gemini; smoke đã chạy và đạt. Không in giá trị key vào report.
- `Shared.Kernel.Tests` 4/4 ở lần chạy trước khi QA thêm test; project này không bị QA sửa.
- Cảnh báo npm `Unknown env config "devdir"` đến từ môi trường máy, không làm lint/test/build web đỏ.

### Verdict
**FAIL** — còn `QA-1` và `QA-2` mức High đang `OPEN`. `Shared.AgentClient` ném exception khi payload SSE JSON hợp lệ nhưng sai schema. `POST /v1/chat/stream` trả `422` thay vì `401` khi thiếu token và body không phải JSON. AC-9 smoke Gemini đạt. Medium `QA-3`, `QA-4` và Low `QA-5` cần executor `FIXED` hoặc `WONT_FIX` có lý do.

---

## Vòng 2 — 2026-12-21 — **PASS**

### Kiểm tra tự động

| Lệnh | Kết quả |
| :--- | :--- |
| `dotnet build backend/EasyTravel.sln` | ✅ 0 warning, 0 error |
| `dotnet format backend/EasyTravel.sln --verify-no-changes` | ✅ |
| `dotnet test backend/EasyTravel.sln` | ✅ Shared.Kernel 4/4 · Architecture 54/54 · Shared.AgentClient 19/19 · Host 7/7 |
| Agent: `ruff check .` · `ruff format --check .` · `mypy src` · `lint-imports` | ✅ ruff sạch · 24 files formatted · mypy 0 issues / 17 files · import-linter 4 kept |
| Agent: `pytest` | ✅ 34/34 sau khi xoá biến môi trường còn sót từ smoke trước (xem Ngoài phạm vi). Lần chạy đầu trong shell còn `AGENT_LLM_PROVIDER=gemini` làm `test_build_llm_returns_fake_by_default` fail vì thiếu key — không phải regression code. |
| Web: `npm run lint` · `npm run type-check` · `npm run test:unit -- --run` · `npm run build` | ✅ 8/8 |
| E2E `fake` | ✅ `200`, body khớp `chat-stream-ok.sse` (10 `delta`, 1 `done`). Thiếu token + JSON hỏng → `401`. Token hợp lệ + JSON hỏng → `422` có `INVALID_REQUEST`. |
| Smoke Gemini thật (AC-9) | ✅ `200`, 44 `delta` tiếng Việt, 1 `done`, 0 `error`. Body và log uvicorn không chứa API key, không có `Traceback`. |

### Xác minh lỗi vòng trước

| ID | Trạng thái mới | Ghi chú |
| :--- | :--- | :--- |
| QA-1 | VERIFIED | `ParseDelta`/`ParseDone`/`ParseError` kiểm tra `ValueKind` và `TryGetProperty`; `ParseSseItem` bắt thêm `KeyNotFoundException`/`InvalidOperationException`/`FormatException`. Ba test vòng 1 nằm trong Shared.AgentClient.Tests 19/19 pass, không còn ném exception. |
| QA-2 | VERIFIED | Middleware trong `api/app.py` kiểm tra token trước khi parse body. `test_missing_token_with_invalid_json_returns_401` pass. Probe: thiếu token hoặc token sai + `{not-json` → `401`; `/health` vẫn `200` không cần token. E2E curl cùng kết quả. |
| QA-3 | VERIFIED | `run_chat` và `GeminiLLMAdapter` log warning chỉ với `type(exc).__name__` (Gemini thêm HTTP `code`). Test mới xác nhận log có `RuntimeError` và không có `SECRET_INTERNAL_DETAIL` / `boom-secret-detail` / `fake-key`. |
| QA-4 | VERIFIED | Handler `RequestValidationError` trả `422` với `code=INVALID_REQUEST`, `retryable=false`. Probe và E2E xác nhận body không có `Traceback` hay token. Test 422 đã assert `code`. |
| QA-5 | VERIFIED | `README.md` dòng Agent lint/test dùng `.\.venv\Scripts\ruff`, `mypy`, `lint-imports`, `pytest`. |

### Đối chiếu Acceptance criteria

| AC | Kết quả |
| :--- | :--- |
| AC-1 | ✅ giữ nguyên; E2E fake 10 `delta` rồi `done` |
| AC-2 | ✅ thiếu/sai token → `401` kể cả khi JSON hỏng; validation → `422` `INVALID_REQUEST`; body không lộ stack/token |
| AC-3 | ✅ test fail-fast key/model vẫn pass |
| AC-4 | ✅ timeout unit/API vẫn pass |
| AC-5 | ✅ retry/timeout pass; payload SSE sai schema trả `INTERNAL`, không ném exception |
| AC-6 | ✅ fixture hai phía và E2E fake khớp |
| AC-7 | ✅ Architecture 54/54; `lint-imports` 4 kept |
| AC-8 | ✅ log không chứa content/token/key; smoke log sạch |
| AC-9 | ✅ smoke lại sau khi sửa adapter: 44 `delta` tiếng Việt rồi `done` |

### Lỗi mới
Không có lỗi mới. Không còn `Critical`/`High`/`Medium`/`Low` ở trạng thái `OPEN`.

### Test QA đã thêm
- `agent/tests/test_api_chat.py` — `422` assert `code=INVALID_REQUEST` và `retryable=false`; lỗi LLM bất ngờ assert log có `RuntimeError` và không lộ `SECRET_INTERNAL_DETAIL` — pass.
- `agent/tests/test_gemini_llm.py` — unexpected error log `RuntimeError`, không log `boom-secret-detail` hay `fake-key` — pass.

### Ngoài phạm vi (không tính verdict)
- Lần `pytest` đầu của vòng 2 fail `test_build_llm_returns_fake_by_default` vì shell còn `AGENT_LLM_PROVIDER=gemini` và `AGENT_GEMINI_MODEL` từ smoke trước, trong khi key đã bị xoá. `Settings(_env_file=None)` vẫn đọc biến môi trường process. Sau khi xoá các biến đó, pytest 34/34. Đây là cô lập test với môi trường máy, không phải lỗi runtime của bản sửa.
- Cảnh báo npm `Unknown env config "devdir"` vẫn đến từ môi trường máy.

### Verdict
**PASS** — build/lint/test xanh; `QA-1` và `QA-2` đã `VERIFIED`; mọi AC có test hoặc smoke; không còn lỗi mở.
