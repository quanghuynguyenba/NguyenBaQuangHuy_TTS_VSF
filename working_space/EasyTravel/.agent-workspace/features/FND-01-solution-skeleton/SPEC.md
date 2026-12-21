# SPEC — FND-01: Solution skeleton & health end-to-end

| Mục | Nội dung |
| :--- | :--- |
| Trạng thái | Done |
| Phiên bản | v1 |
| Module bị ảnh hưởng | Toàn bộ (tạo mới): Host, Shared.Kernel, 5 module .NET, Python Agent, Vue SPA |
| Profile | `.agent-workspace/PROJECT-PROFILE.md` v0.2 |

## 1. Mục tiêu & phạm vi
- **Mục tiêu**: Có một bộ khung chạy được của cả 3 runtime (.NET API, Python Agent, Vue SPA) + PostgreSQL, đúng cấu trúc ADR-001/ADR-002, với một luồng end-to-end tối thiểu: SPA → API → (DB, Agent) qua endpoint health. Quy tắc kiến trúc được kiểm tra tự động; mọi lệnh build/lint/test trong Profile §4 chạy được và xanh.
- **Trong phạm vi**:
  - `docker-compose.yml` cho PostgreSQL 16 + pgvector
  - .NET solution: Host, Shared.Kernel, 5 module rỗng đúng layer, `Architecture.Tests`, `Host.Tests`
  - Health check `GET /api/health` kiểm tra DB và Agent, có trạng thái degrade
  - Python Agent: cấu trúc ports & adapters, `GET /health`, import-linter, pytest
  - Vue SPA: trang trạng thái hệ thống gọi `/api/health` qua Vite proxy
  - `.env.example`, `.gitignore`, `.editorconfig`, `README.md` hướng dẫn chạy local
- **Ngoài phạm vi**:
  - Business feature bất kỳ (chat, lịch trình, KB…) và mọi gọi LLM
  - DbContext/migration của từng module (tạo khi module có entity đầu tiên)
  - Auth/guest session (FND-03), contract chat Agent & streaming (FND-02)
  - Container hoá api/agent/web, CI pipeline, deploy (OPS-01)

## 2. Truy vết yêu cầu

| Mã yêu cầu | Nội dung tóm tắt | Acceptance criteria |
| :--- | :--- | :--- |
| ADR-001 | Modular monolith .NET + Python Agent process + Vue SPA | AC-2, AC-5, AC-7 |
| ADR-002 | Clean Architecture per module; giao tiếp qua Contracts; enforce bằng architecture test | AC-3, AC-4, AC-6 |
| `NFR-03` | Agent/LLM down → API degrade, không sập | AC-5 |
| `NFR-02` | Stateless API | AC-5 (không state trong process) |
| `NFR-08` | 1 người vận hành được; cấu trúc rõ | AC-1, AC-9 |
| `NFR-04` | Không lộ cấu hình nhạy cảm | AC-8 |
| SRS §6.2 / Profile §9 | Browser không gọi thẳng Agent | AC-7 |

### Acceptance criteria
- **AC-1**: Given máy dev có Docker và file `.env` copy từ `.env.example`, When chạy `docker compose up -d db`, Then container `db` đạt trạng thái `healthy` và extension `vector` cài được (`CREATE EXTENSION IF NOT EXISTS vector` thành công).
- **AC-2**: `dotnet build backend/EasyTravel.sln` thành công với `TreatWarningsAsErrors=true`; solution có đúng các project trong §4.
- **AC-3**: `Architecture.Tests` pass, và **fail** nếu: (a) một project `*.Domain` tham chiếu `Microsoft.EntityFrameworkCore` hoặc `Microsoft.AspNetCore`; (b) một project `*.Application` tham chiếu `*.Infrastructure` hoặc `*.Api`; (c) một module tham chiếu project của module khác ngoài `*.Contracts`; (d) một project `*.Api` tham chiếu `*.Infrastructure`.
- **AC-4**: Mỗi module đăng ký vào Host qua extension method của chính module; Host là nơi duy nhất gọi các hàm đăng ký DI.
- **AC-5**: `GET /api/health`:
  - DB và Agent đều OK → `200`, `status = "Healthy"`
  - Agent không phản hồi / lỗi / quá timeout → `200`, `status = "Degraded"`, `checks.agent = "Unhealthy"`
  - DB không kết nối được → `503`, `status = "Unhealthy"`
  - Thời gian phản hồi tối đa ≈ timeout Agent + timeout DB (không treo)
- **AC-6**: Python Agent: `GET /health` trả `200` `{"status":"ok","version":"<pkg version>"}`; `lint-imports` **fail** nếu `graph` import `adapters` hoặc `domain` import bất kỳ package nội bộ nào khác.
- **AC-7**: Vue SPA trang `/` hiển thị trạng thái tổng và từng check (Database, Agent) bằng tiếng Việt; khi API lỗi mạng hiển thị thông báo lỗi thân thiện. SPA chỉ gọi URL tương đối `/api/...`; trong `web/` không có cấu hình URL Agent.
- **AC-8**: Không có secret trong repo: chuỗi kết nối .NET đọc từ env/user-secrets; `.env` nằm trong `.gitignore`; `.env.example` chỉ có giá trị giả.
- **AC-9**: Mọi lệnh trong Profile §4 chạy xanh trên máy sạch theo đúng hướng dẫn trong `README.md`.

## 3. Luồng dữ liệu
```mermaid
sequenceDiagram
  participant SPA as Vue SPA (Vite dev :5173)
  participant API as .NET Host (:5080)
  participant DB as PostgreSQL (:5432)
  participant AG as Python Agent (:8001)
  SPA->>API: GET /api/health (qua Vite proxy)
  par Health checks
    API->>DB: SELECT 1 (timeout 3s)
    DB-->>API: ok / lỗi
  and
    API->>AG: GET /health (timeout 2s)
    AG-->>API: 200 / lỗi / timeout
  end
  API-->>SPA: 200 Healthy|Degraded hoặc 503 Unhealthy + JSON
```

## 4. Thay đổi theo layer

Tất cả là **tạo mới**. Đường dẫn tương đối với `working_space/EasyTravel/`.

| Vị trí | File / symbol | Mô tả |
| :--- | :--- | :--- |
| Gốc | `docker-compose.yml`, `.env.example`, `.gitignore`, `.editorconfig`, `README.md` | Hạ tầng local & hướng dẫn |
| `backend/` | `EasyTravel.sln`, `global.json`, `Directory.Build.props`, `Directory.Packages.props` | Cấu hình chung, central package management |
| `backend/src/Shared/Shared.Kernel` | `Error`, `Result`, `Result<T>` | Kiểu trả kết quả dùng chung |
| `backend/src/Modules/Trips` | `Trips.Domain`, `Trips.Application`, `Trips.Infrastructure`, `Trips.Api`, `Trips.Contracts` | Module đủ 4 layer + Contracts, chưa có nghiệp vụ |
| `backend/src/Modules/Conversations` | 5 project tương tự Trips | như trên |
| `backend/src/Modules/{Users,KB,Feedback}` | `<M>` (folder `Domain/ Application/ Infrastructure/ Api/`) + `<M>.Contracts` | Module mỏng |
| `backend/src/Host` | `Program.cs`, `Health/AgentHealthCheck.cs`, `Health/HealthResponseWriter.cs`, `appsettings.json` | Composition root, health |
| `backend/tests/Architecture.Tests` | `LayerDependencyTests`, `ModuleBoundaryTests` | Enforce ADR-002 |
| `backend/tests/Host.Tests` | `HealthEndpointTests` | Test tích hợp health |
| `backend/tests/Shared.Kernel.Tests` | `ResultTests` | Unit test Result/Error |
| `agent/` | `pyproject.toml`, `.importlinter` (trong pyproject), `src/easytravel_agent/{domain,ports,adapters,graph,api,config}/`, `tests/` | Agent skeleton |
| `web/` | Vite + Vue 3 + TS project, `src/api/http.ts`, `src/api/health.ts`, `src/pages/SystemStatusPage.vue` | SPA skeleton |

## 5. Interface & DTO

### .NET — Shared.Kernel
```csharp
public sealed record Error(string Code, string Message)
{
    public static readonly Error None = new(string.Empty, string.Empty);
}

public class Result
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error Error { get; }
    public static Result Success();
    public static Result Failure(Error error);
}

public sealed class Result<T> : Result
{
    public T Value { get; } // ném InvalidOperationException nếu IsFailure
    public static Result<T> Success(T value);
    public static new Result<T> Failure(Error error);
}
```
Bất biến: `Success` luôn có `Error.None`; `Failure` không nhận `Error.None` (ném `ArgumentException`).

### .NET — đăng ký module (mẫu cho Trips; các module khác tương tự)
```csharp
// Trips.Application
public static class TripsApplicationModule
{ public static IServiceCollection AddTripsApplication(this IServiceCollection services); }

// Trips.Infrastructure
public static class TripsInfrastructureModule
{ public static IServiceCollection AddTripsInfrastructure(this IServiceCollection services, IConfiguration configuration); }

// Trips.Api
public static class TripsEndpoints
{ public static IEndpointRouteBuilder MapTripsEndpoints(this IEndpointRouteBuilder app); } // MapGroup("/api/trips"), chưa có endpoint

// Module mỏng (Users/KB/Feedback): một class trong project <M>
public static class UsersModule
{
    public static IServiceCollection AddUsersModule(this IServiceCollection services, IConfiguration configuration);
    public static IEndpointRouteBuilder MapUsersEndpoints(this IEndpointRouteBuilder app); // "/api/users"
}
```
Mỗi project có `public static class AssemblyReference { public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly; }` để architecture test tham chiếu.

### .NET — Host health
```csharp
public sealed class AgentOptions
{
    public const string SectionName = "Agent";
    public required Uri BaseUrl { get; init; }
    public int HealthTimeoutSeconds { get; init; } = 2;
}

public sealed class AgentHealthCheck(IHttpClientFactory httpClientFactory) : IHealthCheck
{
    public const string HttpClientName = "agent";
    // GET {BaseUrl}/health; 2xx → Healthy; khác/timeout/exception → HealthCheckResult(context.Registration.FailureStatus)
}
```
Đăng ký: `AddHealthChecks().AddNpgSql(connectionString, name: "database", failureStatus: Unhealthy, timeout: 3s).AddCheck<AgentHealthCheck>("agent", failureStatus: Degraded)`.

### Python — Agent
```python
# config/settings.py
class Settings(BaseSettings):
    model_config = SettingsConfigDict(env_prefix="AGENT_", env_file=("../.env", ".env"), extra="ignore")
    env: Literal["development", "test", "production"] = "development"
    log_level: str = "INFO"

# api/app.py
def create_app(settings: Settings | None = None) -> FastAPI: ...

# api/schemas.py
class HealthResponse(BaseModel):
    status: Literal["ok"]
    version: str
```

### TypeScript — Web
```ts
// src/api/health.ts
export type HealthStatus = 'Healthy' | 'Degraded' | 'Unhealthy'
export interface HealthReport {
  status: HealthStatus
  checks: Record<string, HealthStatus>
  durationMs: number
}
export async function fetchHealth(): Promise<HealthReport> // 200 và 503 đều parse body; lỗi mạng → throw ApiError

// src/api/http.ts
export class ApiError extends Error { constructor(message: string, public readonly status?: number) }
export async function getJson<T>(path: string, options?: { acceptStatuses?: number[] }): Promise<T>
```

## 6. API contract

**`GET /api/health`** — trạng thái hệ thống (.NET Host)

Response `200` (Healthy hoặc Degraded) / `503` (Unhealthy):
```json
{
  "status": "Degraded",
  "checks": { "database": "Healthy", "agent": "Unhealthy" },
  "durationMs": 2013
}
```
Không trả chi tiết exception, connection string hay URL nội bộ trong body.

**`GET /health`** — Python Agent (chỉ .NET gọi)

Response `200`:
```json
{ "status": "ok", "version": "0.1.0" }
```

## 7. Dữ liệu & migration
- Không tạo bảng. Script khởi tạo `docker/postgres/init/001-extensions.sql`: `CREATE EXTENSION IF NOT EXISTS vector;` mount vào `/docker-entrypoint-initdb.d`.
- Volume `pgdata` để giữ dữ liệu. Rollback: `docker compose down -v`.

## 8. Lỗi, edge case & NFR

| Tình huống | Xử lý mong đợi |
| :--- | :--- |
| Agent không chạy / sai URL | `agent = Unhealthy`, tổng `Degraded`, HTTP 200 trong ≤ ~2s |
| Agent trả 5xx | Như trên |
| Agent treo | Timeout `Agent:HealthTimeoutSeconds` (mặc định 2s) |
| DB không kết nối | Tổng `Unhealthy`, HTTP 503 trong ≤ ~3s |
| Thiếu `ConnectionStrings:Default` | Host fail fast lúc khởi động với thông báo rõ tên cấu hình thiếu |
| Thiếu `Agent:BaseUrl` | Fail fast tương tự (options validation `ValidateOnStart`) |
| SPA: API không chạy | Hiển thị "Không kết nối được máy chủ", nút "Thử lại" |
| SPA: nhận 503 | Hiển thị trạng thái Unhealthy từ body, không coi là lỗi mạng |

## 9. Cấu hình (`.env.example`)

| Biến | Ý nghĩa | Ví dụ (giả) | Bắt buộc |
| :--- | :--- | :--- | :--- |
| `POSTGRES_USER` | User DB local | `easytravel` | Có |
| `POSTGRES_PASSWORD` | Mật khẩu DB local | `change-me` | Có |
| `POSTGRES_DB` | Tên DB | `easytravel` | Có |
| `POSTGRES_PORT` | Cổng host | `5432` | Không |
| `ConnectionStrings__Default` | Chuỗi kết nối cho .NET (dev: đặt qua `dotnet user-secrets`) | `Host=localhost;Port=5432;Database=easytravel;Username=easytravel;Password=change-me` | Có |
| `Agent__BaseUrl` | URL Agent cho .NET | `http://localhost:8001` | Có |
| `Agent__HealthTimeoutSeconds` | Timeout health Agent | `2` | Không |
| `AGENT_ENV` | Môi trường Agent | `development` | Không |
| `AGENT_LOG_LEVEL` | Log level Agent | `INFO` | Không |
| `VITE_API_PROXY_TARGET` | Đích proxy `/api` của Vite dev | `http://localhost:5080` | Không |

Cổng cố định dev: API `5080` (`launchSettings.json`), Agent `8001`, Web `5173`.

## 10. Quyết định & đánh đổi
- **Health ở Host, không qua module** — health là hạ tầng, không phải nghiệp vụ; `IAgentGateway` cho nghiệp vụ sẽ thiết kế ở FND-02.
- **Agent down = Degraded, không Unhealthy** — theo `NFR-03`: chat/LLM lỗi thì API vẫn phục vụ phần còn lại. Đã loại: coi Agent là critical (sẽ làm load balancer rút API khi chỉ Agent lỗi).
- **Central package management** (`Directory.Packages.props`) — 1 người quản lý version cho ~20 project.
- **Không MediatR** ở skeleton — theo ADR-002 "không áp dụng ở MVP".
- **NetArchTest.eNhancedEdition** thay vì `NetArchTest.Rules` (bản gốc ngừng phát triển).
- **Không FluentAssertions** — bản 8 đổi giấy phép thương mại; dùng `Assert` của xUnit.
- **Integration test DB dùng Testcontainers** — test thật với Postgres; đánh đổi: cần Docker khi chạy `dotnet test`.
- **Tests Agent health trong Host.Tests** stub bằng `HttpMessageHandler` giả, không cần chạy Python.

## 11. Câu hỏi mở

| # | Câu hỏi | Loại | Giả định tạm | Trả lời |
| :--- | :--- | :--- | :--- | :--- |
| Q1 | Phiên bản runtime (.NET 10, Python 3.12, Node 22, PostgreSQL 16)? | Non-blocking | Dùng như giả định | Đồng ý (2026-12-21) |
| Q2 | Code đặt trong `working_space/EasyTravel/` cạnh `docs/`? | Non-blocking | Có | Đồng ý (2026-12-21) |
| Q3 | Agent có được tự commit sau mỗi task? | Non-blocking | Không; người dùng tự commit | Không tự commit (2026-12-21) |
| Q4 | Quản lý môi trường Python: `venv + pip` hay `uv`? | Non-blocking | `venv + pip` (không thêm công cụ) | `venv + pip` (2026-12-21) |
