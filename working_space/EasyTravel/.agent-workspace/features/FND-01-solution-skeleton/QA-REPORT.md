# QA-REPORT — FND-01: Solution skeleton & health end-to-end

Trạng thái lỗi: `OPEN` → `FIXED` (executor) → `VERIFIED` / `REOPENED` (QA) · `WONT_FIX` (executor, kèm lý do; chỉ Medium/Low hoặc ngoài SPEC)

---

## Vòng 1 — 2026-12-21 — **FAIL**

### Kiểm tra tự động

| Lệnh | Kết quả |
| :--- | :--- |
| `dotnet build backend/EasyTravel.sln` | ✅ 0 warning, 0 error |
| `dotnet format backend/EasyTravel.sln --verify-no-changes` | ✅ |
| `dotnet test backend/EasyTravel.sln` (trước khi QA thêm test) | ✅ Shared.Kernel 4/4 · Architecture 28/28 · Host 5/5 |
| `dotnet test` Architecture + Host (sau khi QA thêm test) | ✅ Architecture 44/44 · Host 5/5 |
| `docker compose ps` + `\dx` | ✅ `db` healthy, extension `vector` 1.0.0 |
| `ruff check` · `ruff format --check` · `mypy src` · `lint-imports` · `pytest` | ✅ 1 passed |
| `npm run lint` · `npm run type-check` · `npm run test:unit -- --run` · `npm run build` | ✅ 8/8 sau khi QA thêm 1 test |
| E2E `GET /api/health` khi Agent + DB chạy | ❌ lần gọi `localhost` đầu tiên trả `Degraded` / `agent=Unhealthy` dù Agent đang chạy (`QA-1`) |
| E2E tắt Agent | ✅ `200 Degraded`, `agent=Unhealthy`, ~2s |
| E2E tắt DB | ✅ `503 Unhealthy` |
| SPA `/` | ✅ nhãn tiếng Việt; 503 hiện "Gián đoạn", không hiện lỗi mạng |
| Fail-fast thiếu `ConnectionStrings:Default` | ✅ process thoát, thông báo đúng tên cấu hình |

### Đối chiếu Acceptance criteria

| AC | Code | Test | Kết quả |
| :--- | :--- | :--- | :--- |
| AC-1 | `docker-compose.yml`, `docker/postgres/init/001-extensions.sql` | Kiểm tra tay: container healthy + `\dx` có `vector` | ✅ |
| AC-2 | `backend/EasyTravel.sln` (21 project) | `dotnet build` 0 warning | ✅ |
| AC-3 | Layer/module csproj đúng chiều phụ thuộc | `LayerDependencyTests`, `ModuleBoundaryTests`; QA thêm `ProjectReferenceTests` vì test cũ chỉ bắt dependency khi type được dùng | ✅ code hiện tại; lỗ hổng test đã được QA bịt |
| AC-4 | `Program.cs` gọi `Add*Module` / `Map*Endpoints` | Không có test tự động; review `Program.cs` | ✅ |
| AC-5 | `Program.cs`, `AgentHealthCheck`, `HealthResponseWriter` | `HealthEndpointTests` pass với stub; E2E thật với `Agent:BaseUrl=http://localhost:8001` fail lần đầu | ❌ `QA-1` |
| AC-6 | `agent/.../api/app.py`, import-linter contracts | `test_health_returns_ok_and_version`; executor đã kiểm tra âm `lint-imports` | ✅ |
| AC-7 | `SystemStatusPage.vue`, `http.ts`, `vite.config.ts` | `health.spec.ts`, `SystemStatusPage.spec.ts`; `web/` không chứa URL Agent | ✅ |
| AC-8 | `.gitignore`, `.env.example`, `appsettings.json` không có connection string | `.env` bị gitignore; không có secret thật trong repo | ✅ |
| AC-9 | `README.md` | Các lệnh Profile §4 chạy xanh trên máy này | ✅ với ghi chú `QA-4` |

### Danh sách lỗi

| ID | Mức | Vị trí | Mô tả | Cách khắc phục | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| QA-1 | High | `backend/src/Host/appsettings.json:10`, `backend/src/Host/Health/AgentHealthCheck.cs:16`, `.env.example:9` | Trên Windows, `http://localhost:8001/health` mất ~2030–2055 ms (fallback IPv6 vì uvicorn mặc định chỉ listen IPv4), trong khi `http://127.0.0.1:8001/health` mất ~10 ms. Timeout health Agent mặc định là 2 giây, nên `GET /api/health` trả `Degraded` / `checks.agent=Unhealthy` dù Agent đang chạy. Đo được: lần gọi đầu `durationMs=2001`; các lần sau Healthy vì kết nối đã cache. SPA lần mở đầu hiện "Hoạt động hạn chế" / "Trợ lý AI: Gián đoạn". AC-5 yêu cầu Agent OK thì `status=Healthy`. | Chọn một hoặc kết hợp: chạy Agent với `--host localhost` hoặc dual-stack; đổi URL mặc định sang `http://127.0.0.1:8001`; tăng timeout health. Thêm kiểm tra E2E hoặc ghi rõ trong README cách bind Agent. | FIXED — đổi `Agent:BaseUrl` mặc định sang `http://127.0.0.1:8001` (`appsettings.json`, `.env.example`, `.env`) và ghi rõ `--host 127.0.0.1` + lý do IPv6 fallback trong `README.md`. Lần gọi lạnh đầu tiên tới `/api/health`: `200 Healthy` (`durationMs=191`, lần 2 `4ms`). |
| QA-2 | Medium | `backend/src/Host/Health/AgentHealthCheck.cs:22` | `catch (Exception)` nuốt mọi lỗi health Agent, không log. Checklist chất lượng yêu cầu lỗi external API phải được log, không nuốt im lặng. Body HTTP vẫn không lộ chi tiết — đúng SPEC — nhưng vận hành không truy được nguyên nhân Degraded. | Inject `ILogger<AgentHealthCheck>` và log warning kèm loại lỗi (không log URL nội bộ nếu chứa secret). | FIXED — inject `ILogger<AgentHealthCheck>` và dùng `[LoggerMessage]` log warning kèm HTTP status code hoặc `ExceptionType` (không log URL/message/secret). |
| QA-3 | Medium | `backend/tests/Host.Tests/HealthEndpointTests.cs` | SPEC §8 yêu cầu fail-fast khi thiếu `Agent:BaseUrl`. Không có test tự động. QA thử `Agent__BaseUrl=` nhưng Host vẫn start vì `appsettings.json` vẫn cấp `BaseUrl`, nên hành vi "thiếu hẳn key" chưa được chứng minh bằng test. | Thêm test khởi động Host với `Agent:BaseUrl` bị xoá / không hợp lệ và assert process không listen. | FIXED — thêm test `Fails_fast_when_agent_base_url_missing` trong `HealthEndpointTests.cs` (`UseSetting("Agent:BaseUrl", "")` → ném `OptionsValidationException`); pass. |
| QA-4 | Low | `README.md:59`, `README.md:77` | README bảo `pip install` / `uvicorn` không qua `.venv\Scripts\...` sau bước tạo venv, và `npm install` thay vì `npm ci` như Profile §4. Máy sạch làm đúng từng dòng README vẫn có thể gọi nhầm Python hệ thống. | Sửa README dùng interpreter/uvicorn trong `.venv` và `npm ci`. | FIXED — sửa bảng lệnh `README.md` dùng `.\.venv\Scripts\uvicorn` kèm `--host 127.0.0.1` và bước cài `web/` dùng `npm ci`. |
| QA-5 | Low | `backend/src/Host/Program.cs:81` | `public partial class Program;` nằm namespace global, lệch quy ước file-scoped namespace của phần còn lại. Cần cho `WebApplicationFactory<Program>`. | Giữ nếu test cần; hoặc chuyển sang `InternalsVisibleTo` nếu muốn đồng bộ style. Không chặn. | WONT_FIX — giữ `public partial class Program;` theo SPEC/PLAN Task 7 để hỗ trợ `WebApplicationFactory<Program>` với top-level statements; không chặn. |

### Test QA đã thêm
- `backend/tests/Architecture.Tests/ProjectReferenceTests.cs` — AC-3 ở mức `.csproj` (Domain không reference EF/ASP.NET, Application/Api không reference ngược layer, module chỉ reference `*.Contracts`, Contracts không reference gì) — 16 test, pass. Production hiện tại không vi phạm.
- `backend/tests/Host.Tests/HealthEndpointTests.cs` — Healthy có `durationMs`; timeout Agent không treo quá 4 giây — pass.
- `web/src/pages/__tests__/SystemStatusPage.spec.ts` — `shows_unhealthy_from_503_body_without_network_error` — pass.

### Ngoài phạm vi (không tính verdict)
- Profile §4 vẫn ghi "Chưa có code — lệnh dưới đây là đề xuất" dù FND-01 đã tạo lệnh thật. Việc cập nhật Profile thuộc executor/profiler, không phải lỗi runtime của FND-01.
- Cảnh báo Starlette/httpx khi chạy pytest đến từ dependency, không làm test đỏ.

### Verdict
**FAIL** — còn `QA-1` mức High đang `OPEN`. Build/lint/test tự động xanh, nhưng AC-5 không đạt ổn định trên máy Windows khi Agent được gọi qua `localhost`.

---

## Vòng 2 — 2026-12-21 — **PASS**

### Kiểm tra tự động

| Lệnh | Kết quả |
| :--- | :--- |
| `dotnet build backend/EasyTravel.sln` | ✅ 0 warning, 0 error |
| `dotnet format backend/EasyTravel.sln --verify-no-changes` | ✅ |
| `dotnet test backend/EasyTravel.sln` | ✅ Shared.Kernel 4/4 · Architecture 44/44 · Host 6/6 |
| Agent lint + `pytest` | ✅ 1 passed |
| Web lint / type-check / unit / build | ✅ 8/8 |
| E2E lạnh: Agent `--host 127.0.0.1`, `GET /api/health` lần đầu | ✅ `200 Healthy`, `durationMs=3` (API) / SPA lần mở đầu "Hoạt động tốt", 194 ms |
| E2E tắt Agent | ✅ `200 Degraded`, log `Agent health check failed with TaskCanceledException.` |

### Xác minh lỗi vòng trước

| ID | Trạng thái mới | Ghi chú |
| :--- | :--- | :--- |
| QA-1 | VERIFIED | `appsettings.json` và `.env.example` dùng `http://127.0.0.1:8001`. Host log xác nhận gọi `GET http://127.0.0.1:8001/health` và nhận 200 sau ~37 ms. Lần gọi lạnh `/api/health` trả Healthy, không còn Degraded giả. README ghi `--host 127.0.0.1` và lý do IPv6. |
| QA-2 | VERIFIED | `AgentHealthCheck` log warning kèm `ExceptionType` hoặc HTTP status. Body `/api/health` vẫn không lộ exception. |
| QA-3 | VERIFIED | `Fails_fast_when_agent_base_url_missing` có trong `HealthEndpointTests` và nằm trong 6/6 Host.Tests pass. |
| QA-4 | VERIFIED | README dùng `.\.venv\Scripts\pip`, `.\.venv\Scripts\uvicorn ... --host 127.0.0.1`, và `npm ci`. |
| QA-5 | WONT_FIX | Chấp nhận: `public partial class Program;` cần cho `WebApplicationFactory<Program>`. |

### Đối chiếu Acceptance criteria

| AC | Kết quả |
| :--- | :--- |
| AC-1 … AC-4, AC-6 … AC-9 | ✅ giữ nguyên từ vòng 1; regression build/test xanh |
| AC-5 | ✅ Healthy khi Agent + DB chạy; Degraded khi Agent tắt |

### Lỗi mới

| ID | Mức | Vị trí | Mô tả | Cách khắc phục | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| QA-6 | Low | `SPEC.md` §9, `PLAN.md` Task 7 | SPEC/PLAN vẫn ghi ví dụ `Agent__BaseUrl=http://localhost:8001`, lệch với bản sửa QA-1. Không ảnh hưởng runtime. | Cập nhật ví dụ sang `http://127.0.0.1:8001` khi chỉnh docs. | OPEN |

### Test QA đã thêm
- Không thêm test mới ở vòng 2. Test executor thêm cho QA-3 đã được chạy lại và pass.

### Ngoài phạm vi (không tính verdict)
- Profile §4 vẫn ghi lệnh Agent không có `--host 127.0.0.1` và vẫn nói "Chưa có code". Nên cập nhật Profile cho khớp README, không chặn FND-01.

### Verdict
**PASS** — không còn lỗi `Critical`/`High` mở; Medium đã `FIXED` và được xác minh; AC-5 đạt trên lần gọi lạnh. `QA-6` Low không chặn.
