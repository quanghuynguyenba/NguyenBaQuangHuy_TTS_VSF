# SPEC — FND-02: Contract .NET ↔ Agent + Gemini adapter

| Mục | Nội dung |
| :--- | :--- |
| Trạng thái | Done |
| Phiên bản | v1 |
| Module bị ảnh hưởng | `Shared.AgentClient` (mới), `Host`, `Architecture.Tests`, `agent/` (domain, ports, adapters, graph, api, config), `contracts/agent/v1/` (mới), `docs/agent-contract.md` (mới) |
| Profile | `.agent-workspace/PROJECT-PROFILE.md` v0.2 |

## 1. Mục tiêu & phạm vi
- **Mục tiêu**: Chuẩn hoá hợp đồng giao tiếp v1 giữa .NET API và Python AI Agent qua `POST /v1/chat/stream` (SSE streaming), cung cấp client dùng chung `Shared.AgentClient` có timeout/retry/fallback an toàn, và triển khai `LLMPort` trên Agent với 2 adapter (`fake` cho test xác định và `gemini` cho smoke/chạy thật).
- **Trong phạm vi**:
  - Tài liệu contract `docs/agent-contract.md` và bộ fixture dùng chung `contracts/agent/v1/` cho contract test hai phía (xUnit & pytest).
  - Python Agent: `domain/chat.py`, `ports/llm.py`, `adapters/fake_llm.py`, `adapters/gemini_llm.py`, `graph/chat.py` (`run_chat`), `config/container.py`, router `POST /v1/chat/stream` có xác thực `X-Internal-Token` và `X-Request-Id`.
  - .NET: project dùng chung `backend/src/Shared/Shared.AgentClient` (`AgentClientOptions`, DTO v1, `IAgentClient`, `AddAgentClient`), chuyển `AgentOptions` từ `Host` sang `Shared.AgentClient`, cập nhật `Architecture.Tests` và thêm `Shared.AgentClient.Tests`.
  - Cập nhật `docs/architecture.md`, `PROJECT-PROFILE.md`, `.env.example`, `README.md`.
- **Ngoài phạm vi**:
  - Lưu transcript hội thoại và giao diện chat trên SPA (`F-01`).
  - Intent classification, slot filling và LangGraph workflow/tools (`F-02`).
  - Chiều Agent gọi ngược .NET để lấy dữ liệu bản đồ (`MAP-01`).
  - Gemini embedding cho RAG (`KB-RAG`).
  - LangSmith observability (`F-27`).

## 2. Truy vết yêu cầu

| Mã yêu cầu | Nội dung tóm tắt | Acceptance criteria |
| :--- | :--- | :--- |
| `NFR-01` | Streaming phản hồi chat qua SSE | AC-1, AC-6, AC-9 |
| `NFR-03` | Degrade an toàn khi LLM/Agent lỗi, không ném exception ra luồng gọi | AC-4, AC-5 |
| `NFR-04` | Không log nội dung chat hay API key | AC-2, AC-8 |
| `NFR-06` | Timeout, retry giới hạn, fail-fast cấu hình | AC-3, AC-4, AC-5 |
| ADR-002 | Kiểm soát chiều phụ thuộc kiến trúc tự động | AC-7 |
| Architecture §11 | Chốt Agent API contract v1 | AC-1, AC-6 |

### Acceptance criteria
- **AC-1**: Agent stream đúng thứ tự `delta`* rồi `done`. Mọi stream kết thúc bằng đúng 1 event `done` hoặc `error`.
- **AC-2**: Validation request trả `422`; thiếu hoặc sai `X-Internal-Token` trả `401` (không mở stream); body lỗi không lộ stack trace hay API key.
- **AC-3**: Khi `AGENT_LLM_PROVIDER=gemini` mà thiếu `AGENT_GEMINI_API_KEY` hoặc `AGENT_GEMINI_MODEL`, Agent fail fast ngay khi khởi động với thông báo rõ tên biến cấu hình.
- **AC-4**: LLM vượt `AGENT_LLM_TIMEOUT_SECONDS` → stream phát event `error` với `code = "LLM_TIMEOUT"`, không treo.
- **AC-5**: `IAgentClient`:
  - Agent không kết nối được hoặc trả `502`/`503` trước khi mở stream → retry tối đa `MaxRetries` (mặc định `1`) lần, sau đó phát 1 event `error` với `code = "LLM_UNAVAILABLE"`, **không ném exception**.
  - Không nhận event đầu tiên trong `FirstEventTimeoutSeconds`, hoặc im lặng quá `IdleTimeoutSeconds` giữa các event → phát `error` với `code = "LLM_TIMEOUT"`.
  - Không retry sau khi đã nhận event đầu tiên.
- **AC-6**: `IAgentClient` parse đúng mọi transcript fixture trong `contracts/agent/v1/`. Agent với adapter `fake` sinh output khớp fixture (xác định).
- **AC-7**:
  - `Architecture.Tests`: `Shared.AgentClient` chỉ được tham chiếu từ `*.Infrastructure` và `Host`; `*.Domain`, `*.Application`, `*.Api` không được tham chiếu.
  - `import-linter`: `graph` không import `adapters`; `api` không import trực tiếp SDK `google.genai`.
- **AC-8**: Không log nội dung chat (`content`) hay API key (`AGENT_GEMINI_API_KEY`, `X-Internal-Token`); log chỉ ghi `conversationId`, `requestId`, số message, độ dài ký tự, thời gian xử lý.
- **AC-9**: Smoke thủ công với Gemini thật (`AGENT_LLM_PROVIDER=gemini` + API key hợp lệ): `curl -N` nhận được nhiều event `delta` tiếng Việt rồi kết thúc bằng `done`.

## 3. Luồng dữ liệu
```mermaid
sequenceDiagram
  participant Mod as Module.Infrastructure
  participant Cli as Shared.AgentClient
  participant Api as Agent API (/v1/chat/stream)
  participant Run as graph.chat (run_chat)
  participant Llm as LLMPort (fake | gemini)
  Mod->>Cli: StreamChatAsync(request, ct)
  Cli->>Api: POST /v1/chat/stream (X-Internal-Token, X-Request-Id)
  Api->>Api: Verify token (constant-time) & validate body
  Api->>Run: messages, timeout
  Run->>Llm: stream(messages, system_prompt)
  Llm-->>Run: text chunks
  Run-->>Api: StreamEvent (delta* -> done | error)
  Api-->>Cli: SSE: event delta | done | error
  Cli-->>Mod: IAsyncEnumerable<AgentStreamEvent>
```

## 4. Thay đổi theo layer

| Layer / vị trí | File / symbol | Tạo / Sửa | Mô tả |
| :--- | :--- | :--- | :--- |
| Contract & Docs | `docs/agent-contract.md` | Tạo | Đặc tả contract v1 (HTTP, headers, SSE events, error codes) |
| Fixtures | `contracts/agent/v1/*.json`, `*.sse` | Tạo | Fixture request + transcript SSE dùng chung cho pytest và xUnit |
| Agent `domain` | `agent/src/easytravel_agent/domain/chat.py` | Tạo | `Role`, `ChatMessage`, `StreamEvent` (`delta`/`done`/`error`), validation constants |
| Agent `ports` | `agent/src/easytravel_agent/ports/llm.py` | Tạo | Protocol `LLMPort.stream(messages, system_prompt)` |
| Agent `adapters` | `agent/src/easytravel_agent/adapters/fake_llm.py` | Tạo | Adapter xác định chia theo từ cho dev/test |
| Agent `adapters` | `agent/src/easytravel_agent/adapters/gemini_llm.py` | Tạo | Adapter Google Gemini (`google-genai`, `client.aio.models.generate_content_stream`) |
| Agent `graph` | `agent/src/easytravel_agent/graph/chat.py` | Tạo | `run_chat()` bọc `asyncio.timeout`, map exception sang `StreamEvent` lỗi |
| Agent `config` | `agent/src/easytravel_agent/config/settings.py`, `container.py` | Sửa / Tạo | Bổ sung env Gemini/token/timeout, `SecretStr`, validate khi start, `build_llm()` |
| Agent `api` | `agent/src/easytravel_agent/api/chat.py`, `app.py` | Tạo / Sửa | Router `POST /v1/chat/stream`, kiểm tra `X-Internal-Token` constant-time, log an toàn |
| Agent config | `agent/pyproject.toml` | Sửa | Thêm `google-genai`, thêm contract `import-linter` cho `api` / `google.genai` |
| Agent tests | `agent/tests/test_chat_*.py` | Tạo | Unit test domain, fake/gemini adapter, `run_chat`, settings fail-fast, API & contract fixtures |
| .NET `Shared` | `backend/src/Shared/Shared.AgentClient/*` | Tạo | `AgentClientOptions`, DTO v1, `IAgentClient`, `AgentClient`, `AddAgentClient` |
| .NET `Shared.Tests` | `backend/tests/Shared.AgentClient.Tests/*` | Tạo | Unit test retry, timeout, fallback, 401, JSON lỗi, contract fixture |
| .NET `Host` | `backend/src/Host/Program.cs`, `Health/AgentHealthCheck.cs`, `AgentOptions.cs` | Sửa / Xoá | Dùng `AddAgentClient`, chuyển `AgentOptions` sang `Shared.AgentClient` |
| .NET `Architecture.Tests` | `ProjectReferenceTests.cs`, `LayerDependencyTests.cs` | Sửa | Enforce `Shared.AgentClient` chỉ được tham chiếu từ `*.Infrastructure` và `Host` |
| Docs & env | `docs/architecture.md`, `PROJECT-PROFILE.md`, `.env.example`, `README.md`, `backend/EasyTravel.sln` | Sửa | Đồng bộ kiến trúc, biến môi trường, hướng dẫn chạy |

## 5. Interface & DTO

### .NET — `Shared.AgentClient`
```csharp
public sealed class AgentClientOptions
{
    public const string SectionName = "Agent";
    [Required] public required Uri BaseUrl { get; init; }
    [Required] public required string InternalToken { get; init; }
    [Range(1, 60)] public int HealthTimeoutSeconds { get; init; } = 2;
    [Range(1, 30)] public int ConnectTimeoutSeconds { get; init; } = 3;
    [Range(1, 120)] public int FirstEventTimeoutSeconds { get; init; } = 20;
    [Range(1, 120)] public int IdleTimeoutSeconds { get; init; } = 30;
    [Range(0, 3)] public int MaxRetries { get; init; } = 1;
}

public enum AgentMessageRole { User, Assistant }

public sealed record AgentMessage(AgentMessageRole Role, string Content);

public sealed record AgentChatRequest(
    Guid ConversationId,
    string Locale,
    IReadOnlyList<AgentMessage> Messages);

public abstract record AgentStreamEvent
{
    public sealed record Delta(string Text) : AgentStreamEvent;
    public sealed record Done(string FinishReason) : AgentStreamEvent;
    public sealed record Error(string Code, string Message, bool Retryable) : AgentStreamEvent;
}

public interface IAgentClient
{
    IAsyncEnumerable<AgentStreamEvent> StreamChatAsync(
        AgentChatRequest request,
        string? requestId = null,
        CancellationToken cancellationToken = default);
}

public static class AgentClientServiceCollectionExtensions
{
    public static IServiceCollection AddAgentClient(
        this IServiceCollection services,
        IConfiguration configuration);
}
```

### Python — Agent
```python
# domain/chat.py
MAX_MESSAGES = 50
MAX_CONTENT_LENGTH = 4000

Role = Literal["user", "assistant"]

@dataclass(frozen=True)
class ChatMessage:
    role: Role
    content: str

@dataclass(frozen=True)
class DeltaEvent:
    text: str

@dataclass(frozen=True)
class DoneEvent:
    finish_reason: str = "stop"

@dataclass(frozen=True)
class ErrorEvent:
    code: Literal["LLM_TIMEOUT", "LLM_UNAVAILABLE", "INVALID_REQUEST", "INTERNAL"]
    message: str
    retryable: bool

StreamEvent = DeltaEvent | DoneEvent | ErrorEvent

# ports/llm.py
class LLMPort(Protocol):
    def stream(
        self,
        messages: Sequence[ChatMessage],
        system_prompt: str | None = None,
    ) -> AsyncIterator[str]: ...

# graph/chat.py
async def run_chat(
    llm: LLMPort,
    messages: Sequence[ChatMessage],
    *,
    timeout_seconds: float,
    system_prompt: str | None = None,
) -> AsyncIterator[StreamEvent]: ...
```

## 6. API contract

**`POST /v1/chat/stream`** — Python Agent (chỉ .NET API gọi nội bộ)

Headers:
- `X-Internal-Token` (bắt buộc) — shared token xác thực giữa .NET và Agent; thiếu hoặc sai → `401`.
- `X-Request-Id` (tuỳ chọn) — correlation ID truyền tiếp để trace/log.

Request (`application/json`):
```json
{
  "conversationId": "00000000-0000-0000-0000-000000000001",
  "locale": "vi-VN",
  "messages": [
    { "role": "user", "content": "Gợi ý lịch trình 1 ngày ở Hà Nội" }
  ]
}
```
Ràng buộc: `messages` từ 1 đến 50 phần tử; mỗi `content` không rỗng và tối đa 4000 ký tự; message cuối cùng phải có `role = "user"`.

Response `200` (`text/event-stream`):
```text
event: delta
data: {"text":"Xin chào "}

event: delta
data: {"text":"Hà Nội."}

event: done
data: {"finishReason":"stop"}
```

Lỗi trong stream (sau khi đã mở SSE):
```text
event: error
data: {"code":"LLM_TIMEOUT","message":"Yêu cầu tới trợ lý AI quá thời gian.","retryable":true}
```

| HTTP / Event | Mã lỗi | Khi nào |
| :--- | :--- | :--- |
| `401` | — | Thiếu hoặc sai `X-Internal-Token` (không mở stream) |
| `422` | `INVALID_REQUEST` | Request sai schema hoặc vi phạm giới hạn số message / độ dài / message cuối không phải `user` |
| SSE `error` | `LLM_TIMEOUT` | LLM vượt `AGENT_LLM_TIMEOUT_SECONDS` hoặc client vượt `FirstEventTimeoutSeconds` / `IdleTimeoutSeconds` |
| SSE `error` | `LLM_UNAVAILABLE` | Lỗi kết nối / 502 / 503 từ Agent hoặc SDK Gemini không khả dụng |
| SSE `error` | `INTERNAL` | Lỗi không mong đợi khác trong Agent |

`GET /health` giữ nguyên, không yêu cầu `X-Internal-Token`.

## 7. Dữ liệu & migration
- Không thay đổi database hay schema.

## 8. Lỗi, edge case & NFR

| Tình huống | Xử lý mong đợi |
| :--- | :--- |
| Thiếu/sai `X-Internal-Token` | Trả `401`, không mở stream, không gọi LLM |
| `messages` rỗng / > 50 / `content` > 4000 / cuối không phải `user` | Trả `422` |
| `AGENT_LLM_PROVIDER=gemini` thiếu key hoặc model | Agent fail fast khi khởi động |
| Agent trả `502`/`503` hoặc lỗi kết nối trước khi stream | `IAgentClient` retry tối đa `MaxRetries` (1), sau đó phát `error LLM_UNAVAILABLE`, không ném exception |
| Agent im lặng trước event đầu > `FirstEventTimeoutSeconds` | `IAgentClient` phát `error LLM_TIMEOUT`, không retry |
| Agent im lặng giữa hai event > `IdleTimeoutSeconds` | `IAgentClient` phát `error LLM_TIMEOUT`, không retry |
| LLM chạy quá `AGENT_LLM_TIMEOUT_SECONDS` | `run_chat` bắt timeout bằng `asyncio.timeout`, phát `error LLM_TIMEOUT` |
| Client ngắt kết nối giữa chừng | Agent dừng stream sạch, không log traceback lỗi |
| JSON payload SSE sai định dạng | `IAgentClient` phát `error INTERNAL`, không ném exception |
| Log bảo mật (`NFR-04`) | Không log nội dung chat, API key, hay token |

## 9. Cấu hình (`.env.example`)

| Biến | Ý nghĩa | Ví dụ (giả) | Bắt buộc |
| :--- | :--- | :--- | :--- |
| `AGENT_LLM_PROVIDER` | Adapter LLM (`fake` hoặc `gemini`) | `fake` | Không (mặc định `fake`) |
| `AGENT_GEMINI_API_KEY` | API key Google Gemini | `` | Khi `provider=gemini` |
| `AGENT_GEMINI_MODEL` | Tên model Gemini (lấy model hiện hành từ Google AI Studio) | `` | Khi `provider=gemini` |
| `AGENT_INTERNAL_TOKEN` | Shared token xác thực .NET → Agent | `change-me-internal-token` | Có |
| `AGENT_LLM_TIMEOUT_SECONDS` | Timeout tối đa cho mỗi lượt gọi LLM | `60` | Không |
| `Agent__InternalToken` | Token phía .NET gửi trong `X-Internal-Token` | `change-me-internal-token` | Có |
| `Agent__ConnectTimeoutSeconds` | Timeout kết nối tới Agent | `3` | Không |
| `Agent__FirstEventTimeoutSeconds` | Timeout chờ event đầu tiên | `20` | Không |
| `Agent__IdleTimeoutSeconds` | Timeout im lặng giữa 2 event | `30` | Không |
| `Agent__MaxRetries` | Số lần retry trước khi mở stream | `1` | Không |

## 10. Quyết định & đánh đổi
- **Một project dùng chung `backend/src/Shared/Shared.AgentClient`** — tránh lặp lại logic SSE/timeout/retry ở từng module; mỗi module vẫn khai báo port riêng ở `Application` và adapter mỏng ở `Infrastructure`. Cập nhật ADR-002 và `PROJECT-PROFILE.md` §3 để bổ sung project này.
- **Chưa dùng LangGraph ở `FND-02`** — luồng hiện tại chỉ là pass-through `run_chat(llm, messages)` không có branching/intent/tools; thêm LangGraph sớm chỉ tăng độ phức tạp và dependency chưa cần thiết. Sẽ đưa LangGraph vào ở `F-02` khi có intent/slot filling và tool calling.
- **Chọn adapter bằng `AGENT_LLM_PROVIDER=fake|gemini`** — unit test chạy nhanh, không tốn chi phí hay phụ thuộc mạng; smoke thủ công xác minh tích hợp Gemini thật.
- **Chuyển `AgentOptions` từ `Host` sang `Shared.AgentClient`** — health check và chat client dùng chung một cấu hình `Agent:*`, tránh lệch `BaseUrl` hoặc timeout.
- **Fixture dùng chung tại `contracts/agent/v1/`** — phát hiện sớm lệch schema giữa Python và .NET mà không cần chạy E2E nặng cho mọi thay đổi nhỏ.
- **Chỉ làm chiều .NET → Agent** — chiều Agent → .NET (lấy dữ liệu bản đồ) thuộc `MAP-01` để giữ lát cắt gọn.

## 11. Câu hỏi mở

| # | Câu hỏi | Loại | Giả định tạm (nếu Non-blocking) | Trả lời |
| :--- | :--- | :--- | :--- | :--- |
| Q1 | Tên model Gemini dùng cho smoke/chạy thật? | Non-blocking | Chọn theo danh sách model hiện hành trên Google AI Studio khi thực thi, khai báo trong `.env`. | — |
| Q2 | Cơ chế xác thực giữa .NET và Agent khi deploy production? | Non-blocking | Shared token `X-Internal-Token` cho dev/MVP; xem lại khi triển khai `OPS-01`. | — |
