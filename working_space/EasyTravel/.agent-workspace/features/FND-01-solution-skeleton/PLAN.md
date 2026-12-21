# PLAN — FND-01: Solution skeleton & health end-to-end

Ký hiệu: `[ ]` chưa làm · `[x]` xong · `[!]` bị chặn (xem Blocker) · `[~]` huỷ (ghi lý do)

Mọi đường dẫn tương đối với `working_space/EasyTravel/`. Lệnh chạy từ thư mục này trừ khi ghi `cd`.
Version package: dùng bản **stable mới nhất tương thích `net10.0`** tại thời điểm làm, khai báo một lần trong `backend/Directory.Packages.props`.

## Tasks

### Hạ tầng gốc

### [x] Task 1 — Tạo file gốc và Postgres local
- **File** (tạo):
  - `.gitignore` — `.env`, `**/bin/`, `**/obj/`, `.venv/`, `__pycache__/`, `.pytest_cache/`, `.mypy_cache/`, `.ruff_cache/`, `node_modules/`, `web/dist/`, `*.user`, `.vs/`, `.idea/`
  - `.editorconfig` — UTF-8, LF, indent 4 cho `*.cs`/`*.py`, 2 cho `*.{ts,vue,json,yml,md}`, `insert_final_newline = true`
  - `.env.example` — đúng bảng SPEC §9, giá trị giả
  - `docker-compose.yml` — service `db`: image `pgvector/pgvector:pg16`; env từ `.env`; port `${POSTGRES_PORT:-5432}:5432`; volume `pgdata:/var/lib/postgresql/data`; mount `./docker/postgres/init:/docker-entrypoint-initdb.d:ro`; healthcheck `pg_isready -U $${POSTGRES_USER} -d $${POSTGRES_DB}` mỗi 5s
  - `docker/postgres/init/001-extensions.sql` — `CREATE EXTENSION IF NOT EXISTS vector;`
- **Đáp ứng**: AC-1, AC-8
- **Kiểm chứng**: `copy .env.example .env` → `docker compose up -d db` → `docker compose ps` hiển thị `healthy` → `docker compose exec db psql -U easytravel -d easytravel -c "\dx"` có dòng `vector`

### .NET backend

### [x] Task 2 — Cấu hình chung solution .NET
- **File** (tạo):
  - `backend/global.json` — `sdk.version` = SDK 10 đang cài, `rollForward: latestFeature`
  - `backend/Directory.Build.props` — `TargetFramework net10.0`, `Nullable enable`, `ImplicitUsings enable`, `TreatWarningsAsErrors true`, `AnalysisLevel latest-recommended`, `EnforceCodeStyleInBuild true`
  - `backend/Directory.Packages.props` — `ManagePackageVersionsCentrally true`; khai báo: `Microsoft.Extensions.DependencyInjection.Abstractions`, `Microsoft.Extensions.Configuration.Abstractions`, `AspNetCore.HealthChecks.NpgSql`, `Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio`, `Microsoft.AspNetCore.Mvc.Testing`, `Testcontainers.PostgreSql`, `NetArchTest.eNhancedEdition`
  - `backend/EasyTravel.sln` — `dotnet new sln -n EasyTravel -o backend`
- **Đáp ứng**: AC-2
- **Kiểm chứng**: `dotnet sln backend/EasyTravel.sln list` chạy không lỗi

### [x] Task 3 — Shared.Kernel: `Error`, `Result`, `Result<T>` + unit test
- **File**: `backend/src/Shared/Shared.Kernel/{Shared.Kernel.csproj, Error.cs, Result.cs, AssemblyReference.cs}` (tạo); `backend/tests/Shared.Kernel.Tests/{Shared.Kernel.Tests.csproj, ResultTests.cs}` (tạo); thêm cả hai vào sln
- **Symbol**: theo SPEC §5 "Shared.Kernel"
- **Chi tiết**: `Result.Failure(Error.None)` ném `ArgumentException`; `Result<T>.Value` khi failure ném `InvalidOperationException`
- **Test**: `Success_has_no_error`, `Failure_with_none_error_throws`, `Value_of_failure_throws`, `Value_of_success_returns_value`
- **Đáp ứng**: AC-2
- **Kiểm chứng**: `dotnet test backend/tests/Shared.Kernel.Tests` → 4 test pass

### [x] Task 4 — Module Trips (4 layer + Contracts)
- **File** (tạo) trong `backend/src/Modules/Trips/`:
  - `Trips.Domain` (classlib) → ref `Shared.Kernel`
  - `Trips.Application` (classlib) → ref `Trips.Domain`; package `Microsoft.Extensions.DependencyInjection.Abstractions`; `TripsApplicationModule.AddTripsApplication`
  - `Trips.Infrastructure` (classlib, `<FrameworkReference Include="Microsoft.AspNetCore.App" />`) → ref `Trips.Application`; `TripsInfrastructureModule.AddTripsInfrastructure`
  - `Trips.Api` (classlib, FrameworkReference ASP.NET Core) → ref `Trips.Application`, `Trips.Contracts`; `TripsEndpoints.MapTripsEndpoints` (`MapGroup("/api/trips").WithTags("Trips")`, chưa endpoint)
  - `Trips.Contracts` (classlib, không reference)
  - Mỗi project: `AssemblyReference.cs`
- **Symbol**: theo SPEC §5 "đăng ký module"
- **Đáp ứng**: AC-2, AC-4
- **Kiểm chứng**: `dotnet build backend/EasyTravel.sln` thành công, 0 warning

### [x] Task 5 — Module Conversations (4 layer + Contracts)
- **File**: như Task 4, thay `Trips` → `Conversations`, route group `/api/conversations`
- **Đáp ứng**: AC-2, AC-4
- **Kiểm chứng**: `dotnet build backend/EasyTravel.sln` thành công

### [x] Task 6 — Module mỏng Users, KB, Feedback
- **File** (tạo) cho mỗi `<M>` ∈ {`Users`, `KB`, `Feedback`} trong `backend/src/Modules/<M>/`:
  - `<M>/<M>.csproj` (classlib, FrameworkReference ASP.NET Core) → ref `Shared.Kernel`, `<M>.Contracts`; folder rỗng `Domain/ Application/ Infrastructure/ Api/` (mỗi folder 1 file `.gitkeep`)
  - `<M>/<M>Module.cs` — `Add<M>Module(IServiceCollection, IConfiguration)`, `Map<M>Endpoints(IEndpointRouteBuilder)` (route group `/api/users`, `/api/kb`, `/api/feedback`)
  - `<M>.Contracts/<M>.Contracts.csproj`
  - `AssemblyReference.cs` mỗi project
- **Đáp ứng**: AC-2, AC-4
- **Kiểm chứng**: `dotnet build backend/EasyTravel.sln` thành công

### [x] Task 7 — Host: composition root
- **File** (tạo): `backend/src/Host/{Host.csproj (web), Program.cs, AgentOptions.cs, appsettings.json, appsettings.Development.json, Properties/launchSettings.json}`
- **Chi tiết**:
  - `Host.csproj` ref mọi `*.Api`, `*.Infrastructure`, `*.Application` của Trips/Conversations và project của Users/KB/Feedback; `UserSecretsId` cố định
  - `Program.cs`: gọi `AddTripsApplication/AddTripsInfrastructure`, tương tự Conversations, `AddUsersModule/AddKBModule/AddFeedbackModule`; `AddProblemDetails()`; `Map*Endpoints` cho 5 module; `public partial class Program;` cuối file (cho test)
  - `AgentOptions` bind section `Agent`, `.ValidateDataAnnotations().ValidateOnStart()` (`BaseUrl` `[Required]`)
  - Thiếu `ConnectionStrings:Default` → `throw new InvalidOperationException("Missing configuration 'ConnectionStrings:Default'")` trước khi build app
  - `appsettings.json`: `Agent:BaseUrl = http://localhost:8001`, `Agent:HealthTimeoutSeconds = 2`; **không** có connection string
  - `launchSettings.json`: profile `http`, `applicationUrl http://localhost:5080`
- **Đáp ứng**: AC-4, AC-8, SPEC §8 (fail fast)
- **Kiểm chứng**: `dotnet run --project backend/src/Host` **không** có connection string → thoát với thông báo trên; sau `dotnet user-secrets set "ConnectionStrings:Default" "<giá trị .env.example>" --project backend/src/Host` → khởi động lắng nghe `:5080`

### [x] Task 8 — Host: health check DB + Agent tại `/api/health`
- **File** (tạo): `backend/src/Host/Health/AgentHealthCheck.cs`, `backend/src/Host/Health/HealthResponseWriter.cs`; (sửa) `Program.cs`
- **Symbol**:
  - `AgentHealthCheck` theo SPEC §5; named HttpClient `"agent"` với `BaseAddress = AgentOptions.BaseUrl`, `Timeout = HealthTimeoutSeconds`
  - `HealthResponseWriter.WriteAsync(HttpContext, HealthReport)` → JSON `{ status, checks: { <name>: <status> }, durationMs }` (camelCase, không chứa exception/description)
- **Chi tiết**: `AddNpgSql(conn, name: "database", failureStatus: Unhealthy, timeout: 3s)`; `AddCheck<AgentHealthCheck>("agent", failureStatus: Degraded)`; `MapHealthChecks("/api/health", new() { ResponseWriter = HealthResponseWriter.WriteAsync, ResultStatusCodes = { [Healthy]=200, [Degraded]=200, [Unhealthy]=503 } })`
- **Đáp ứng**: AC-5
- **Kiểm chứng**: DB chạy, Agent chưa chạy → `curl -i http://localhost:5080/api/health` trả `200` + `"status":"Degraded"`, `"agent":"Unhealthy"` trong ≤ ~2s

### [x] Task 9 — Host.Tests: test tích hợp health
- **File** (tạo): `backend/tests/Host.Tests/{Host.Tests.csproj, HealthEndpointTests.cs, EasyTravelApiFactory.cs, StubAgentHandler.cs}`
- **Symbol**:
  - `EasyTravelApiFactory : WebApplicationFactory<Program>, IAsyncLifetime` — khởi `PostgreSqlContainer` (image `pgvector/pgvector:pg16`), override `ConnectionStrings:Default`; thay primary handler của HttpClient `"agent"` bằng `StubAgentHandler`
  - `StubAgentHandler : HttpMessageHandler` — cấu hình trả `200`, `500`, hoặc delay vượt timeout
- **Test**:
  - `Returns_200_Healthy_when_db_and_agent_ok`
  - `Returns_200_Degraded_when_agent_returns_500`
  - `Returns_200_Degraded_when_agent_times_out`
  - `Returns_503_Unhealthy_when_db_unreachable` (connection string trỏ cổng không mở)
  - `Response_body_does_not_leak_exception_details`
- **Đáp ứng**: AC-5
- **Kiểm chứng**: `dotnet test backend/tests/Host.Tests` → 5 test pass (cần Docker chạy)

### [x] Task 10 — Architecture.Tests: enforce ADR-002
- **File** (tạo): `backend/tests/Architecture.Tests/{Architecture.Tests.csproj, LayerDependencyTests.cs, ModuleBoundaryTests.cs, Modules.cs}`
- **Symbol**:
  - `Modules` — danh sách tĩnh `(string Name, Assembly[] Assemblies, Assembly Contracts)` cho 5 module, lấy qua `AssemblyReference`
  - `LayerDependencyTests` (theory theo module 4-layer): `Domain_does_not_depend_on_EfCore_or_AspNetCore`, `Domain_does_not_depend_on_Application_Infrastructure_Api`, `Application_does_not_depend_on_Infrastructure_or_Api`, `Api_does_not_depend_on_Infrastructure`
  - `ModuleBoundaryTests`: `Module_only_depends_on_other_modules_Contracts` (theory mọi cặp module)
- **Đáp ứng**: AC-3
- **Kiểm chứng**: `dotnet test backend/tests/Architecture.Tests` pass; **kiểm tra âm**: tạm thêm `ProjectReference` từ `Trips.Application` sang `Conversations.Application` + dùng 1 type của nó → test fail → hoàn tác (ghi kết quả vào "Ghi chú thực thi")

### [x] Task 11 — .NET: toàn bộ kiểm tra
- **Kiểm chứng**: `dotnet build backend/EasyTravel.sln` (0 warning) · `dotnet format backend/EasyTravel.sln --verify-no-changes` · `dotnet test backend/EasyTravel.sln` — đều xanh

### Python Agent

### [x] Task 12 — Agent package skeleton + `/health`
- **File** (tạo):
  - `agent/pyproject.toml` — project `easytravel-agent` `0.1.0`, `requires-python >=3.12`, deps: `fastapi`, `uvicorn[standard]`, `pydantic-settings`; extra `dev`: `pytest`, `httpx`, `ruff`, `mypy`, `import-linter`; build backend `hatchling`, package ở `src/`
  - `agent/src/easytravel_agent/__init__.py` — `__version__` đọc từ `importlib.metadata.version("easytravel-agent")`
  - `agent/src/easytravel_agent/{domain,ports,adapters,graph}/__init__.py` (rỗng, docstring 1 dòng mô tả vai trò)
  - `agent/src/easytravel_agent/config/{__init__.py, settings.py}` — `Settings` theo SPEC §5, `get_settings()` có `lru_cache`
  - `agent/src/easytravel_agent/api/{__init__.py, app.py, schemas.py}` — `create_app(settings)`, route `GET /health` → `HealthResponse`
  - Không tạo `.env.example` riêng cho Agent; dùng `.env` gốc dự án (`env_file=("../.env", ".env")`)
- **Đáp ứng**: AC-6
- **Kiểm chứng**: `cd agent && python -m venv .venv && .venv/Scripts/pip install -e ".[dev]"` (Windows) → `uvicorn easytravel_agent.api.app:create_app --factory --port 8001` → `curl http://localhost:8001/health` = `{"status":"ok","version":"0.1.0"}`

### [x] Task 13 — Agent: lint, type check, import contracts, test
- **File** (sửa) `agent/pyproject.toml`:
  - `[tool.ruff]` `target-version py312`, `line-length 100`; `[tool.ruff.lint] select = ["E","F","I","B","UP","SIM","ASYNC"]`
  - `[tool.mypy]` `strict = true`, `packages = ["easytravel_agent"]`, `mypy_path = "src"`
  - `[tool.importlinter]` `root_package = easytravel_agent`; contract 1 (forbidden): `graph` không import `adapters`; contract 2 (forbidden): `domain` không import `ports`, `adapters`, `graph`, `api`, `config`; contract 3 (forbidden): `ports` không import `adapters`, `graph`, `api`
  - `[tool.pytest.ini_options]` `testpaths = ["tests"]`
- **File** (tạo): `agent/tests/test_health.py` — `test_health_returns_ok_and_version` (dùng `fastapi.testclient.TestClient(create_app())`)
- **Đáp ứng**: AC-6
- **Kiểm chứng**: `cd agent && ruff check . && ruff format --check . && mypy src && lint-imports && pytest` — đều xanh; **kiểm tra âm**: tạm thêm `import easytravel_agent.adapters` vào `graph/__init__.py` → `lint-imports` fail → hoàn tác

### Vue SPA

### [x] Task 14 — Scaffold web
- **File**: tạo `web/` bằng `npm create vue@latest web -- --ts --vitest --eslint` (hoặc tạo tay tương đương); xoá component/asset demo
- **Chi tiết**:
  - `package.json` scripts: `dev`, `build`, `preview`, `lint`, `type-check` (`vue-tsc --build`), `test:unit` (`vitest`)
  - `vite.config.ts`: `server.port 5173`; `server.proxy['/api'] = { target: env.VITE_API_PROXY_TARGET ?? 'http://localhost:5080', changeOrigin: true }` (dùng `loadEnv` với `envDir: '..'` để đọc `.env` gốc)
  - `index.html`: `lang="vi"`, `<meta name="viewport" content="width=device-width, initial-scale=1">`, title `Easy Travel`
- **Đáp ứng**: AC-7, AC-9
- **Kiểm chứng**: `cd web && npm ci && npm run lint && npm run type-check && npm run build` — đều xanh

### [x] Task 15 — Web: lớp gọi API
- **File** (tạo): `web/src/api/http.ts`, `web/src/api/health.ts`, `web/src/api/__tests__/health.spec.ts`
- **Symbol**: theo SPEC §5 "TypeScript"
- **Chi tiết**: `getJson` chỉ nhận path bắt đầu bằng `/api/`; status không thuộc `2xx` hoặc `acceptStatuses` → `ApiError(message, status)`; lỗi mạng → `ApiError('NETWORK_ERROR')`; `fetchHealth` gọi `getJson('/api/health', { acceptStatuses: [503] })`
- **Test** (mock `fetch`): `parses_healthy_200`, `parses_unhealthy_503_without_throwing`, `throws_ApiError_on_network_error`, `throws_ApiError_on_500`
- **Đáp ứng**: AC-7
- **Kiểm chứng**: `cd web && npm run test:unit -- --run` → 4 test pass

### [x] Task 16 — Web: trang trạng thái hệ thống
- **File** (tạo): `web/src/pages/SystemStatusPage.vue`, `web/src/components/HealthBadge.vue`, `web/src/pages/__tests__/SystemStatusPage.spec.ts`; (sửa) `web/src/App.vue` render `SystemStatusPage`
- **Chi tiết**:
  - Nhãn tiếng Việt: Healthy → "Hoạt động tốt", Degraded → "Hoạt động hạn chế", Unhealthy → "Gián đoạn"; tên check: `database` → "Cơ sở dữ liệu", `agent` → "Trợ lý AI"
  - Trạng thái loading; lỗi mạng → "Không kết nối được máy chủ" + nút "Thử lại"
  - Mobile-first: một cột, chạm được (nút ≥ 44px)
- **Test** (mock `fetchHealth`): `shows_overall_and_each_check`, `shows_error_and_retry_on_network_error`, `retry_calls_fetch_again`
- **Đáp ứng**: AC-7
- **Kiểm chứng**: `cd web && npm run test:unit -- --run && npm run lint && npm run type-check` — xanh

### Tài liệu & kiểm tra cuối

### [x] Task 17 — README chạy local
- **File** (tạo): `README.md` (gốc dự án)
- **Nội dung**: yêu cầu cài đặt (Docker, .NET SDK 10, Python 3.12, Node 22); các bước: copy `.env` → `docker compose up -d db` → user-secrets → chạy Agent → chạy API → chạy Web; bảng lệnh lấy từ Profile §4; cổng 5080/8001/5173; link `docs/` và `.agent-workspace/`
- **Đáp ứng**: AC-9
- **Kiểm chứng**: làm theo README trên terminal mới, từng bước chạy được

### [x] Task 18 — Kiểm tra end-to-end & toàn bộ lệnh
- **Kiểm chứng**:
  - Toàn bộ lệnh build/lint/test trong Profile §4 cho .NET, Agent, Web — đều xanh
  - Chạy cả 3 + DB, mở `http://localhost:5173` → "Hoạt động tốt", 2 check xanh
  - Tắt Agent → tải lại → "Hoạt động hạn chế", "Trợ lý AI: Gián đoạn"
  - `docker compose stop db` → tải lại → "Gián đoạn"
  - `git status` không có `.env`, `bin/`, `obj/`, `.venv/`, `node_modules/`
  - Cập nhật SPEC sang `In Review`; cập nhật Profile §4 nếu lệnh thực tế khác đề xuất
- **Đáp ứng**: AC-1 → AC-9

## Ghi chú thực thi
- Đã tạo đầy đủ toàn bộ file mã nguồn cho root/Docker, Python Agent, Vue SPA, `.NET` backend (21 project + `EasyTravel.sln`) và `README.md`.
- **Task 12–13 (Python Agent)**: `ruff check .` (pass), `ruff format --check .` (11 files already formatted), `mypy src` (0 issues in 10 source files), `lint-imports` (3 kept, 0 broken), `pytest` (1 passed). **Kiểm tra âm**: thêm tạm `import easytravel_agent.adapters` vào `graph/__init__.py` → `lint-imports` fail (`Graph must not import adapters BROKEN`, exit code 1) → đã hoàn tác.
- **Task 14–16 (Vue SPA)**:
  - Lệch nhỏ: dùng `eslint.config.mjs` thay vì `eslint.config.ts` vì ESLint 9.39.5 yêu cầu cài thêm `jiti` khi load config TypeScript (không muốn thêm dependency ngoài SPEC).
  - Dùng `npm install` (chưa có `package-lock.json` trước đó); từ giờ repo có `web/package-lock.json` nên `npm ci` dùng được.
  - Kết quả: `npm run lint` (pass), `npm run type-check` (pass), `npm run test:unit -- --run` (2 files, 7/7 tests passed), `npm run build` (pass).
- **`.NET` (`backend/`)**: Đã cài `.NET SDK 10.0.405` qua `winget`; chỉnh nhỏ trong quá trình verify:
  - Nâng `Testcontainers.PostgreSql` từ `4.3.0` lên `4.17.0` trong `Directory.Packages.props` để xử lý `NU1903` (transitive `SSH.NET` 2024.2.0).
  - Bổ sung `.editorconfig` tắt `CA1716`/`CA1000` (cho `Shared.Kernel`, `Error`, `Result<T>` theo SPEC §5) và `CA1707` (cho tên test có `_` trong `backend/tests/**/*.cs`).
  - `LayerDependencyTests.cs`: đổi `HaveDependencyOn` → `HaveDependencyOnAny` (API của `NetArchTest.eNhancedEdition` 1.4.3).
  - `EasyTravelApiFactory.cs`: dùng constructor `new PostgreSqlBuilder("pgvector/pgvector:pg16")` và `builder.UseSetting(...)` (cùng `HealthEndpointTests.cs`) để config có mặt trước khi `Program.cs` đọc `ConnectionStrings:Default`.
  - `HealthResponseWriter.cs`: map check không phải `Healthy` sang `"Unhealthy"` trong `checks` trong khi giữ tổng `status = "Degraded"` (HTTP `200`) khi chỉ Agent lỗi (đúng SPEC AC-5).
- **Task 1 (Docker / DB)**: `copy .env.example .env`, `docker compose up -d db`, `easytravel-db-1` đạt `healthy` trên `:5432`; `\dx` có extension `vector 1.0.0`.
- **Task 11 (.NET)**: `dotnet build backend/EasyTravel.sln --no-restore` (0 warning, 0 error); `dotnet format backend/EasyTravel.sln --verify-no-changes --no-restore` (pass); `dotnet test backend/EasyTravel.sln --no-build` → `Shared.Kernel.Tests` (4/4), `Architecture.Tests` (28/28), `Host.Tests` (5/5).
- **Task 10 (kiểm tra âm `Architecture.Tests`)**: tạm thêm `ProjectReference` từ `Trips.Application` sang `Conversations.Application` và gọi `ConversationsApplicationModule.AddConversationsApplication(services)` trong `TripsApplicationModule.cs` → `dotnet test backend/tests/Architecture.Tests` fail (`Module_only_depends_on_other_modules_Contracts(sourceName: "Trips", targetName: "Conversations")`, 1 failed / 27 passed) → đã hoàn tác và chạy lại pass (28/28).
- **Task 18 (E2E `:5173`, `:5080`, `:8001`, `:5432`)**:
  - Cả 3 + DB chạy: `:8001/health` → `200 {"status":"ok","version":"0.1.0"}`; `:5080/api/health` → `200 {"status":"Healthy","checks":{"database":"Healthy","agent":"Healthy"},"durationMs":2}`; `:5173/api/health` (Vite proxy) → `200` `Healthy`; `:5173/` → `200` HTML (`Easy Travel`).
  - Tắt Agent: `:5080/api/health` và `:5173/api/health` → `200 {"status":"Degraded","checks":{"database":"Healthy","agent":"Unhealthy"},...}`.
  - Tắt DB (`docker compose stop db`): `:5080/api/health` và `:5173/api/health` → `503 {"status":"Unhealthy","checks":{"database":"Unhealthy","agent":"Unhealthy"},...}`.
  - Đã bật lại DB (`docker compose start db`) và dọn process tạm.

## Blocker
Không còn blocker. `SPEC.md` đã chuyển sang `In Review`.
