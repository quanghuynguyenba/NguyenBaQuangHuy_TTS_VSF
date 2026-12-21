# PLAN — FND-02: Contract .NET ↔ Agent + Gemini adapter

Ký hiệu: `[ ]` chưa làm · `[x]` xong · `[!]` bị chặn (xem Blocker) · `[~]` huỷ (ghi lý do)

Mọi đường dẫn tương đối với `working_space/EasyTravel/`. Lệnh chạy từ thư mục này trừ khi ghi `cd`.

## Tasks

### Contract

### [x] Task 1 — Viết đặc tả contract v1 và bộ fixture dùng chung
- **Layer / module**: Contract & docs
- **File**: `docs/agent-contract.md` (tạo), `contracts/agent/v1/*.json`, `contracts/agent/v1/*.sse` (tạo)
- **Chi tiết**:
  - Ghi đầy đủ `POST /v1/chat/stream`, headers `X-Internal-Token` / `X-Request-Id`, ràng buộc request (tối đa 50 message, `content` ≤ 4000, cuối là `user`), SSE events (`delta`, `done`, `error`), mã lỗi (`LLM_TIMEOUT`, `LLM_UNAVAILABLE`, `INVALID_REQUEST`, `INTERNAL`).
  - Tạo fixture request mẫu + transcript SSE mẫu cho luồng thành công (`delta`* → `done`) và luồng lỗi (`error`).
- **Đáp ứng**: AC-1, AC-6
- **Kiểm chứng**: Kiểm tra file fixture JSON hợp lệ và SSE có đúng định dạng `event:` / `data:` cách nhau bằng dòng trống.

### Python Agent

### [x] Task 2 — Định nghĩa domain chat và ràng buộc validation
- **Layer / module**: Agent `domain`
- **File**: `agent/src/easytravel_agent/domain/chat.py` (tạo), `agent/tests/test_domain_chat.py` (tạo)
- **Symbol**: `Role`, `ChatMessage`, `DeltaEvent`, `DoneEvent`, `ErrorEvent`, `StreamEvent`, `MAX_MESSAGES`, `MAX_CONTENT_LENGTH`
- **Chi tiết**: Validation message (không rỗng, ≤ 4000 ký tự, ≤ 50 message, message cuối phải là `user`).
- **Đáp ứng**: AC-1, AC-2
- **Kiểm chứng**: `cd agent && .\.venv\Scripts\pytest tests/test_domain_chat.py` → pass.

### [x] Task 3 — Khai báo port `LLMPort`
- **Layer / module**: Agent `ports`
- **File**: `agent/src/easytravel_agent/ports/llm.py` (tạo)
- **Symbol**: `LLMPort.stream(messages, system_prompt=None) -> AsyncIterator[str]`
- **Chi tiết**: `Protocol` thuần, chỉ import từ `domain` và stdlib.
- **Đáp ứng**: AC-7
- **Kiểm chứng**: `cd agent && .\.venv\Scripts\lint-imports` → pass.

### [x] Task 4 — Cài đặt `FakeLLMAdapter`
- **Layer / module**: Agent `adapters`
- **File**: `agent/src/easytravel_agent/adapters/fake_llm.py` (tạo), `agent/tests/test_fake_llm.py` (tạo)
- **Symbol**: `FakeLLMAdapter`
- **Chi tiết**: Trả output tiếng Việt xác định, chia theo từ để test SSE nhiều `delta` khớp fixture.
- **Đáp ứng**: AC-1, AC-6
- **Kiểm chứng**: `cd agent && .\.venv\Scripts\pytest tests/test_fake_llm.py` → pass.

### [x] Task 5 — Cài đặt `GeminiLLMAdapter`
- **Layer / module**: Agent `adapters`
- **File**: `agent/src/easytravel_agent/adapters/gemini_llm.py` (tạo), `agent/tests/test_gemini_llm.py` (tạo)
- **Symbol**: `GeminiLLMAdapter`
- **Chi tiết**:
  - Trước khi viết adapter: thêm `google-genai` vào `[project].dependencies` trong `agent/pyproject.toml` rồi `pip install -e ".[dev]"` (nếu không, test của task này không import được SDK). Task 9 chỉ kiểm tra lại dependency này và bổ sung contract import-linter.
  - Dùng `google-genai`, gọi `client.aio.models.generate_content_stream`; map lỗi SDK sang lỗi domain (`LLM_TIMEOUT`, `LLM_UNAVAILABLE`, `INTERNAL`). Nhận `genai.Client` qua constructor để test truyền client giả, không gọi mạng.
- **Đáp ứng**: AC-4, AC-9
- **Kiểm chứng**: `cd agent && .\.venv\Scripts\pip install -e ".[dev]" && .\.venv\Scripts\pytest tests/test_gemini_llm.py` → pass.

### [x] Task 6 — Cài đặt `run_chat()`
- **Layer / module**: Agent `graph`
- **File**: `agent/src/easytravel_agent/graph/chat.py` (tạo), `agent/tests/test_graph_chat.py` (tạo)
- **Symbol**: `run_chat(llm, messages, *, timeout_seconds, system_prompt=None) -> AsyncIterator[StreamEvent]`
- **Chi tiết**: Bọc bằng `asyncio.timeout(timeout_seconds)`; stream `DeltaEvent`* rồi `DoneEvent`; chuyển timeout/exception thành đúng 1 `ErrorEvent`. Không import `adapters`.
- **Đáp ứng**: AC-1, AC-4
- **Kiểm chứng**: `cd agent && .\.venv\Scripts\pytest tests/test_graph_chat.py` → pass.

### [x] Task 7 — Mở rộng `Settings` và tạo `container.py`
- **Layer / module**: Agent `config`
- **File**: `agent/src/easytravel_agent/config/settings.py` (sửa), `agent/src/easytravel_agent/config/container.py` (tạo), `agent/tests/test_config.py` (tạo)
- **Symbol**: `Settings`, `build_llm(settings) -> LLMPort`
- **Chi tiết**: Thêm `llm_provider`, `gemini_api_key: SecretStr`, `gemini_model`, `internal_token: SecretStr`, `llm_timeout_seconds`. Validate khi khởi động: `gemini` thiếu key/model → fail fast.
- **Đáp ứng**: AC-3, AC-8
- **Kiểm chứng**: `cd agent && .\.venv\Scripts\pytest tests/test_config.py` → pass.

### [x] Task 8 — Endpoint `POST /v1/chat/stream` + contract test
- **Layer / module**: Agent `api`
- **File**: `agent/src/easytravel_agent/api/chat.py` (tạo), `agent/src/easytravel_agent/api/app.py` (sửa), `agent/tests/test_api_chat.py` (tạo)
- **Symbol**: `router`, `verify_internal_token`, `chat_stream`
- **Chi tiết**: Kiểm tra `X-Internal-Token` bằng `hmac.compare_digest` (constant-time); thiếu/sai → `401`. Validate pydantic → `422`. `StreamingResponse` `text/event-stream`. Xử lý client disconnect gọn. Log không chứa nội dung chat hay token (chỉ `conversationId`, `requestId`, số message, độ dài, thời gian). `GET /health` không yêu cầu token.
- **Đáp ứng**: AC-1, AC-2, AC-6, AC-8
- **Kiểm chứng**: `cd agent && .\.venv\Scripts\pytest tests/test_api_chat.py` → pass (gồm contract test so với `contracts/agent/v1/`).

### [x] Task 9 — Dependency `google-genai` và import-linter contract
- **Layer / module**: Agent config
- **File**: `agent/pyproject.toml` (sửa)
- **Chi tiết**: Xác nhận `google-genai` đã có trong dependencies (thêm ở Task 5); thêm contract `import-linter` cấm `easytravel_agent.api` import trực tiếp `google.genai` (cần `include_external_packages = true` trong `[tool.importlinter]` để linter thấy package ngoài). Kiểm tra âm: tạm thêm `import google.genai` vào `api/chat.py` → `lint-imports` fail → hoàn tác.
- **Đáp ứng**: AC-7
- **Kiểm chứng**: `cd agent && .\.venv\Scripts\pip install -e ".[dev]" && .\.venv\Scripts\ruff check . && .\.venv\Scripts\ruff format --check . && .\.venv\Scripts\mypy src && .\.venv\Scripts\lint-imports && .\.venv\Scripts\pytest` → xanh toàn bộ.

### .NET backend

### [x] Task 10 — Tạo project `Shared.AgentClient`
- **Layer / module**: `backend/src/Shared/Shared.AgentClient`
- **File**: `Shared.AgentClient.csproj`, `AgentClientOptions.cs`, `AgentChatModels.cs`, `IAgentClient.cs`, `AgentClientServiceCollectionExtensions.cs`, `AssemblyReference.cs` (tạo); thêm vào `backend/EasyTravel.sln`
- **Symbol**: `AgentClientOptions`, `AgentMessageRole`, `AgentMessage`, `AgentChatRequest`, `AgentStreamEvent`, `IAgentClient`, `AddAgentClient`
- **Chi tiết**:
  - Parse SSE bằng `System.Net.ServerSentEvents.SseParser` (chỉ thêm package nếu `net10.0` chưa có sẵn).
  - Validate `AgentClientOptions` bằng `ValidateDataAnnotations().ValidateOnStart()`.
  - Package cần thêm vào `backend/Directory.Packages.props` (version `10.0.0`, quản lý tập trung): `Microsoft.Extensions.Http`, `Microsoft.Extensions.Options.DataAnnotations`, `Microsoft.Extensions.Options.ConfigurationExtensions`, `Microsoft.Extensions.Logging.Abstractions`.
  - JSON camelCase (`JsonSerializerDefaults.Web`); `role` serialize thành chuỗi `"user"`/`"assistant"`.
  - Đăng ký typed/named `HttpClient` cho chat với `Timeout = InfiniteTimeSpan` (timeout do `AgentClient` tự quản qua `CancellationTokenSource`), `SocketsHttpHandler.ConnectTimeout = ConnectTimeoutSeconds`.
- **Đáp ứng**: AC-5, AC-6
- **Kiểm chứng**: `dotnet build backend/EasyTravel.sln` → 0 warning, 0 error.

### [x] Task 11 — Cài đặt timeout, retry, fallback trong `AgentClient`
- **Layer / module**: `backend/src/Shared/Shared.AgentClient`
- **File**: `AgentClient.cs` (tạo)
- **Chi tiết**: Gắn `X-Internal-Token` và `X-Request-Id`. Retry tối đa `MaxRetries` khi lỗi kết nối hoặc `502`/`503` **trước** khi nhận event đầu tiên. Áp dụng `ConnectTimeoutSeconds`, `FirstEventTimeoutSeconds`, `IdleTimeoutSeconds`. Không retry sau event đầu tiên. Không ném exception với lỗi upstream/JSON hỏng — trả `AgentStreamEvent.Error`. Log an toàn theo AC-8.
- **Đáp ứng**: AC-5, AC-8
- **Kiểm chứng**: `dotnet build backend/EasyTravel.sln` → 0 warning, 0 error.

### [x] Task 12 — Project test `Shared.AgentClient.Tests`
- **Layer / module**: `backend/tests/Shared.AgentClient.Tests`
- **File**: `Shared.AgentClient.Tests.csproj`, `AgentClientTests.cs` (tạo); thêm vào `backend/EasyTravel.sln`
- **Chi tiết**:
  - Dùng `HttpMessageHandler` giả test đủ các kịch bản: stream bình thường; `503` rồi thành công; `503` hai lần; không có event đầu; im lặng giữa chừng; `401`; JSON lỗi; parse mọi fixture trong `contracts/agent/v1/`.
  - Tìm thư mục fixture bằng cách đi ngược lên tới `EasyTravel.sln` (giống `FindBackendRoot` trong `ProjectReferenceTests`) rồi lấy `../contracts/agent/v1`; không copy fixture vào project test.
  - Test timeout dùng giá trị nhỏ (1 giây) và stream giả có thể treo bằng `Task.Delay(Timeout.Infinite, ct)` để không làm chậm suite.
- **Đáp ứng**: AC-5, AC-6
- **Kiểm chứng**: `dotnet test backend/tests/Shared.AgentClient.Tests` → pass.

### [x] Task 13 — Chuyển `Host` sang dùng `Shared.AgentClient`
- **Layer / module**: `Host`
- **File**: `backend/src/Host/Program.cs`, `backend/src/Host/Health/AgentHealthCheck.cs`, `backend/src/Host/Host.csproj` (sửa); `backend/src/Host/AgentOptions.cs` (xoá)
- **Chi tiết**: Gọi `AddAgentClient(builder.Configuration)`; `AgentHealthCheck` dùng `AgentClientOptions`. Giữ nguyên mọi test health hiện có.
- **Đáp ứng**: AC-5
- **Kiểm chứng**: `dotnet test backend/tests/Host.Tests` → pass.

### [x] Task 14 — Cập nhật `Architecture.Tests` cho `Shared.AgentClient`
- **Layer / module**: `Architecture.Tests`
- **File**: `backend/tests/Architecture.Tests/ProjectReferenceTests.cs`, `LayerDependencyTests.cs` (sửa)
- **Chi tiết**: Thêm luật đảm bảo `Shared.AgentClient` chỉ được tham chiếu từ `*.Infrastructure` và `Host`; `*.Domain`, `*.Application`, `*.Api`, `*.Contracts` và các module mỏng (Users/KB/Feedback) ngoài thư mục `Infrastructure` không được dùng namespace `EasyTravel.Shared.AgentClient`. `Architecture.Tests.csproj` thêm `ProjectReference` tới `Shared.AgentClient` nếu luật NetArchTest cần load assembly. Thực hiện kiểm tra âm (tạm tham chiếu từ `Trips.Application` → fail → hoàn tác).
- **Đáp ứng**: AC-7
- **Kiểm chứng**: `dotnet test backend/tests/Architecture.Tests` → pass.

### Tài liệu & kiểm tra cuối

### [x] Task 15 — Cập nhật tài liệu & `.env.example`
- **Layer / module**: Docs & cấu hình
- **File**: `docs/architecture.md`, `.agent-workspace/PROJECT-PROFILE.md`, `.env.example`, `README.md` (sửa)
- **Chi tiết**:
  - `docs/architecture.md`: ADR-002 thêm `Shared.AgentClient`; §5 trỏ tới `docs/agent-contract.md`; §11 đánh dấu mục "Agent API contract".
  - `PROJECT-PROFILE.md` §2–4: LLM, cấu trúc thư mục, lệnh chạy Agent có `--host 127.0.0.1`, xoá câu "Chưa có code".
  - `.env.example` và `README.md`: thêm các biến mới theo SPEC §9.
- **Đáp ứng**: AC-8, AC-9
- **Kiểm chứng**: Review diff xác nhận không có secret thật trong repo.

### [x] Task 16 — Kiểm tra toàn bộ & smoke Gemini thật
- **Đáp ứng**: AC-1 → AC-9
- **Kiểm chứng**:
  - Nếu `dotnet` không có trong PATH: `$env:PATH = "C:\Program Files\dotnet;$env:PATH"`.
  - .NET: `dotnet build backend/EasyTravel.sln` (0 warning) và `dotnet test backend/EasyTravel.sln` → xanh (Host.Tests cần Docker cho Testcontainers).
  - Agent: `cd agent && .\.venv\Scripts\ruff check . && .\.venv\Scripts\ruff format --check . && .\.venv\Scripts\mypy src && .\.venv\Scripts\lint-imports && .\.venv\Scripts\pytest` → xanh.
  - Web (không đổi nhưng chạy lại để chắc chắn): `cd web && npm run lint && npm run type-check && npm run test:unit -- --run && npm run build`.
  - E2E chế độ `fake`: `cd agent && .\.venv\Scripts\uvicorn easytravel_agent.api.app:create_app --factory --host 127.0.0.1 --port 8001`, rồi ở terminal khác:
    `curl.exe -N -X POST http://127.0.0.1:8001/v1/chat/stream -H "Content-Type: application/json" -H "X-Internal-Token: <token trong .env>" --data-binary "@contracts/agent/v1/<request fixture>.json"` → nhiều `event: delta` rồi `event: done`. Lặp lại không có header token → `401`.
  - Smoke thủ công Gemini thật (AC-9): người dùng tự đặt `AGENT_LLM_PROVIDER=gemini`, `AGENT_GEMINI_API_KEY`, `AGENT_GEMINI_MODEL` trong `.env` (agent không đọc hay in nội dung `.env`), chạy lại lệnh `curl.exe` ở trên → nhiều `delta` tiếng Việt rồi `done`. Ghi kết quả (không kèm key) vào "Ghi chú thực thi".

## Ghi chú thực thi
- **Task 1**: Tạo `docs/agent-contract.md` và bộ fixture `contracts/agent/v1/{chat-request.json, chat-stream-ok.sse, chat-stream-error.sse}`.
- **Tasks 2–9 (Python Agent)**:
  - Cài `google-genai` vào `agent/.venv`; trong `[tool.importlinter]` dùng `include_external_packages = true`, `forbidden_modules = ["google"]`, `allow_indirect_imports = true` (vì `import-linter` không cho phép subpackage ngoài `google.genai`, và `api.app` gọi hợp lệ gián tiếp qua `config.container`).
  - Dùng `json.dumps(..., ensure_ascii=False, separators=(",", ":"))` trong `_format_sse` để khớp byte-for-byte với fixture SSE.
  - Kết quả: `ruff check .` (pass), `ruff format --check .` (24 files formatted), `mypy src` (0 issues in 17 files), `lint-imports` (4 kept, 0 broken), `pytest` (24/24 passed).
- **Tasks 10–14 (.NET)**:
  - Dùng `<FrameworkReference Include="Microsoft.AspNetCore.App" />` cho `Shared.AgentClient` (tận dụng sẵn `System.Net.ServerSentEvents.SseParser` của `net10.0`, không thêm NuGet package ngoài SPEC).
  - Trong `AgentClient.StreamChatAsync`, truyền trực tiếp `streamCts.Token` vào `parser.EnumerateAsync(...)` và reset deadline bằng `CancelAfter` trước mỗi event để tránh `NotSupportedException` khi dispose iterator lúc timeout.
  - Kết quả: `dotnet build backend/EasyTravel.sln` (0 warning, 0 error), `dotnet format backend/EasyTravel.sln --verify-no-changes` (pass), `dotnet test backend/EasyTravel.sln` → `Shared.Kernel.Tests` (4/4), `Architecture.Tests` (48/48), `Shared.AgentClient.Tests` (8/8), `Host.Tests` (6/6).
  - **Kiểm tra âm (Task 14)**: tạm thêm `ProjectReference` từ `Trips.Application` sang `Shared.AgentClient` → `Only_Infrastructure_may_reference_Shared_AgentClient(moduleName: "Trips")` fail (1 failed / 1 passed) → đã hoàn tác.
- **Task 16 (E2E `fake`)**: chạy Agent trên `127.0.0.1:8001` → `POST /v1/chat/stream` với token hợp lệ trả `200 text/event-stream` khớp byte-for-byte với `chat-stream-ok.sse`; token sai trả `401`.
- **AC-9 (smoke Gemini thật)**: đã pass ở QA vòng 1 (`200`, 41 `delta` tiếng Việt, 1 `done`, 0 `error`, log/body không lộ API key).

## Blocker
Không còn blocker. Đã sửa `QA-1`–`QA-5`, sẵn sàng QA vòng 2.
