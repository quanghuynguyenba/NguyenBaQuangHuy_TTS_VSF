# PROJECT-PROFILE — Easy Travel

| Mục | Nội dung |
| :--- | :--- |
| Phiên bản | v0.3 |
| Cập nhật | 2026-12-21 |
| Trạng thái | Approved |

Gốc dự án: `working_space/EasyTravel/` (mọi đường dẫn bên dưới tương đối với thư mục này).

## 1. Tổng quan (bắt buộc)
- **Mục tiêu sản phẩm**: Trợ lý AI du lịch tiếng Việt — lập lịch trình theo sở thích/ngân sách, đồng hành xử lý phát sinh trong chuyến đi, thuyết minh tại điểm đến, gợi ý video short tham khảo. Không thanh toán/đặt chỗ.
- **Tài liệu gốc**:
  - Yêu cầu: `docs/requirement_analysis/` — `SRS.md`, `BRD.md`, `use-cases.md`, `user-stories.md`, `phan-tich-nghiep-vu-nguoi-dung-pham-vi.md` (nguồn chân lý của `F-*`, `BR-*`, `NFR-*`, câu hỏi mở §5)
  - Kiến trúc: `docs/architecture.md` — ADR-001 (modular monolith), ADR-002 (Clean Architecture per module)
  - Quy trình 7 phase & tiêu chí nghiệm thu AI: `docs/AI_AGENT_CHATBOT_DEVELOPMENT_PROCESS.md`
  - Checklist chất lượng: `docs/code-quality-checklist.md`
  - Tích hợp bản đồ: `docs/map-integration.md` (Goong + fallback OSM, cache, circuit breaker, rate limit) — xem các điểm cần sửa ở mục 10
- **Khu vực thí điểm**: **Hà Nội** (dữ liệu KB, test và eval đều ưu tiên Hà Nội)
- **Ngôn ngữ**: tài liệu tiếng Việt; code, tên symbol, commit message tiếng Anh; UI & hội thoại tiếng Việt.

## 2. Stack & runtime (bắt buộc)

| Thành phần | Công nghệ / phiên bản | Thư mục gốc |
| :--- | :--- | :--- |
| Product API | .NET 10 (LTS), ASP.NET Core Minimal API, EF Core + Npgsql | `backend/` |
| Frontend | Vue 3 + Vite + TypeScript, mobile-first | `web/` |
| AI Agent | Python 3.12, FastAPI, LangGraph, pydantic | `agent/` |
| Database | PostgreSQL 16 + pgvector (Docker image `pgvector/pgvector:pg16`) | `docker-compose.yml` |
| LLM / Embedding | **Google Gemini** (Gemini API, SDK `google-genai`; LangGraph qua `langchain-google-genai`). Model cụ thể chốt ở `F-01` (LLM) và `KB-RAG` (embedding) | `agent/` (adapter) |
| Bản đồ / địa điểm | **Goong Maps** REST API (chính) + OSM Nominatim / OSRM (dự phòng); bản đồ nền FE: MapLibre GL JS + OpenFreeMap | `backend/` (module KB/Places), `web/` |
| Weather, YouTube Data API, TTS | Chưa chốt provider (TTS: Open question #5) | — |
| Observability Agent | LangSmith (đề xuất trong SRS) | — |

Phiên bản .NET 10 / Python 3.12 / Node 22 / PostgreSQL 16: đã được người dùng duyệt (2026-12-21).

## 3. Kiến trúc (bắt buộc)
- **Kiểu tổng thể**: Modular monolith .NET + 1 process Python Agent riêng + Vue SPA — nguồn: `docs/architecture.md` ADR-001
- **Kiểu tổ chức code**: Clean Architecture per module (pragmatic) — ADR-002; Python Agent dùng Ports & Adapters
- **Module (.NET)**: `Users`, `Trips`, `Conversations`, `KB`, `Feedback`

### Layer & quy tắc phụ thuộc (.NET)

| Layer | Chứa gì | Được phụ thuộc vào |
| :--- | :--- | :--- |
| `<Module>.Domain` | Entity, value object, business rule (`BR-*`) | `Shared.Kernel` |
| `<Module>.Application` | Use case, port (interface) | Domain, `<Other>.Contracts` |
| `<Module>.Infrastructure` | EF Core (schema riêng), HTTP client tới Agent/API ngoài, cache | Application, Domain |
| `<Module>.Api` | Endpoint Minimal API, mapping request/response | Application, `<Module>.Contracts` |
| `<Module>.Contracts` | DTO + interface public cho module khác | Không gì |
| `Host` | Composition root, auth, config, middleware, health | Tất cả `*.Api`, `*.Infrastructure` |

- **Module đủ 4 layer**: `Trips`, `Conversations`. **Module mỏng** (1 project chia folder `Domain/ Application/ Infrastructure/ Api/` + project `Contracts`): `Users`, `KB`, `Feedback`.
- **Giao tiếp giữa module**: chỉ qua `<Module>.Contracts`; không FK/join chéo schema.
- **Enforce**: `backend/tests/Architecture.Tests` (NetArchTest.eNhancedEdition); Python: `import-linter`.

### Layer & quy tắc phụ thuộc (Python Agent)

| Package | Chứa gì | Được import |
| :--- | :--- | :--- |
| `domain` | Model thuần, rule BR-07/BR-09 | Không gì |
| `ports` | `Protocol` cho LLM, Places, Weather, Video, Narration, TTS | `domain` |
| `adapters` | Implement port bằng SDK/API thật | `ports`, `domain`, `config` |
| `graph` | LangGraph workflow, tool wrappers | `ports`, `domain` (**không** `adapters`) |
| `api` | FastAPI endpoints, schema contract với .NET | `graph`, `domain`, `config` |
| `config` | Settings, composition (chọn adapter theo env) | Tất cả |

### Cấu trúc thư mục chuẩn
```
backend/
  EasyTravel.sln
  src/
    Host/
    Shared/Shared.Kernel/
    Shared/Shared.AgentClient/
    Modules/
      Trips/{Trips.Domain, Trips.Application, Trips.Infrastructure, Trips.Api, Trips.Contracts}/
      Conversations/{…tương tự Trips}/
      Users/{Users, Users.Contracts}/
      KB/{KB, KB.Contracts}/
      Feedback/{Feedback, Feedback.Contracts}/
  tests/{Architecture.Tests, Host.Tests, <Module>.<Layer>.Tests}/
agent/
  pyproject.toml
  src/easytravel_agent/{domain, ports, adapters, graph, api, config}/
  tests/
web/
  src/{api, components, pages, stores}/
docker-compose.yml · .env.example · README.md
```

## 4. Lệnh (bắt buộc)

| Mục đích | Lệnh |
| :--- | :--- |
| Hạ tầng local | `docker compose up -d db` |
| DB migration (Users) | `dotnet tool restore && dotnet tool run dotnet-ef database update --project backend/src/Modules/Users/Users --startup-project backend/src/Host --context UsersDbContext` |
| DB rollback (Users) | `dotnet tool run dotnet-ef database update 0 --project backend/src/Modules/Users/Users --startup-project backend/src/Host --context UsersDbContext` |
| .NET build | `dotnet build backend/EasyTravel.sln` |
| .NET format check | `dotnet format backend/EasyTravel.sln --verify-no-changes` |
| .NET test | `dotnet test backend/EasyTravel.sln` (integration test cần Docker — Testcontainers) |
| .NET chạy | `dotnet run --project backend/src/Host` |
| Agent cài đặt | `cd agent && python -m venv .venv && .\.venv\Scripts\pip install -e ".[dev]"` |
| Agent lint | `cd agent && .\.venv\Scripts\ruff check . && .\.venv\Scripts\ruff format --check . && .\.venv\Scripts\mypy src && .\.venv\Scripts\lint-imports` |
| Agent test | `cd agent && .\.venv\Scripts\pytest` |
| Agent chạy | `cd agent && .\.venv\Scripts\uvicorn easytravel_agent.api.app:create_app --factory --host 127.0.0.1 --port 8001` |
| Web cài đặt | `cd web && npm ci` |
| Web lint | `cd web && npm run lint && npm run type-check` |
| Web test | `cd web && npm run test:unit -- --run` |
| Web build / chạy | `cd web && npm run build` · `npm run dev` |

## 5. Yêu cầu & quy tắc nghiệp vụ
- **Hệ mã**: `F-01`–`F-29`, `BR-01`–`BR-09`, `NFR-01`–`NFR-10`, `BV-01`–`BV-11`, `UC-01`–`UC-10`, `US-01`–`US-20`, `U-01`–`U-04` — `docs/requirement_analysis/`
- **Business rule bắt buộc có test**:
  - `BR-01` đủ 4 slot (điểm đến, thời lượng, ngân sách, solo/nhóm) trước khi sinh lịch; hỏi gộp tối đa 1–2 lượt
  - `BR-02` tổng chi phí ≤ ngân sách (sai số ≤ 10% kèm cảnh báo)
  - `BR-03` không xếp điểm đóng cửa; ETA giữa 2 điểm hợp lý
  - `BR-04` chỉ cập nhật lịch đang chạy sau khi user xác nhận — Agent chỉ trả proposal
  - `BR-05` thời tiết xấu → thay điểm trong nhà; khẩn cấp → chỉ thông tin hỗ trợ chung
  - `BR-06` dữ liệu chưa xác minh phải gắn nhãn "tham khảo"
  - `BR-07` thuyết minh 150–300 từ
  - `BR-08` GPS chỉ khi có quyền; luôn có fallback nhập tay
  - `BR-09` video short tối đa 3–5/điểm, chỉ metadata + link, lỗi API không chặn luồng
- **Ràng buộc từ nhà cung cấp**: Goong — không để lộ key ra browser, cache theo `map-integration.md`; Nominatim — bắt buộc `User-Agent` có email liên hệ, ≤ 1 req/s; Gemini — giới hạn tool calls mỗi lượt (`NFR-07`)
- **NFR ảnh hưởng code**: `NFR-01` (lập lịch < 5 phút, phát sinh < 15 giây, streaming), `NFR-03` (degrade khi LLM/API lỗi), `NFR-06` (timeout, retry giới hạn), `NFR-07` (cache, giới hạn tool calls), `NFR-04` (GPS opt-in, tối thiểu dữ liệu)

## 6. Quy ước code
- **Đặt tên**: thuật ngữ nghiệp vụ tiếng Anh (`Itinerary`, `ItineraryProposal`, `Trip`, `Stop`, `Conversation`, `Message`, `Place`, `Narration`). C#: PascalCase; Python: snake_case; Vue component: PascalCase `.vue`. Endpoint: `/api/<module>/…` kebab-case. Bảng DB: snake_case, mỗi module một schema.
- **Xử lý lỗi**: .NET dùng `Result`/`Error` trong Domain/Application, map sang ProblemDetails (RFC 9457) ở Api; Python raise lỗi domain, map ở `api`.
- **Logging**: structured log; không log PII, vị trí GPS chính xác, nội dung secret.
- **Validation**: ở biên Api (.NET) và schema pydantic (Agent).
- **API contract**: REST JSON; streaming chat dùng SSE (`TODO` chốt trong feature contract Agent).
- **Test**: .NET xUnit; Python pytest; Web Vitest. Unit test không gọi LLM/API trả phí thật.
- **Checklist chất lượng**: `docs/code-quality-checklist.md`

## 7. Bảo mật & cấu hình
- **Nguồn cấu hình**: biến môi trường; .NET dev dùng `dotnet user-secrets` cho chuỗi kết nối; Agent/Web đọc file `.env` (không commit). File mẫu: `.env.example` ở gốc dự án.
- **Dữ liệu nhạy cảm**: GPS, lịch sử di chuyển, ngân sách, lịch sử chat — thu thập tối thiểu, có đồng thuận (`NFR-04`). Chính sách thời hạn lưu: `TODO: Open question #9`.
- **Auth**: guest session mặc định qua cookie `et_guest` (`HttpOnly`, `SameSite=Lax`, `Path=/api`, opaque token lưu SHA-256 hash trong `users.guest_sessions`), fallback authorization policy tại `Host`; browser chỉ gọi .NET API. (Login đầy đủ: `F-05` sau MVP, Open question #2.)

## 8. Git & quy trình
- **Branch**: `feature/<ID>-<slug>` (đề xuất)
- **Commit**: Conventional Commits, tiếng Anh, có ID feature — vd. `feat(FND-01): add solution skeleton`
- **Agent tự commit**: **Không** — người dùng tự commit (đã xác nhận)
- **Definition of Done bổ sung**: build/lint/test xanh cả 3 runtime; `.env.example` cập nhật; docs liên quan cập nhật

## 9. Ngoài phạm vi / cấm
- Browser không gọi thẳng LLM hoặc Python Agent
- Agent không ghi DB itinerary/conversation trực tiếp; chỉ trả proposal
- Không thanh toán, OTA, scrape mạng xã hội, host lại video
- Không dùng nội dung video MXH làm nguồn sự thật cho giá/giờ mở cửa
- Không GPS chạy nền liên tục
- Không thêm dependency ngoài danh sách trong SPEC khi chưa hỏi

## 10. Mâu thuẫn & giả định cần xác nhận
- **Mâu thuẫn**: `AI_AGENT_CHATBOT_DEVELOPMENT_PROCESS.md` §VI đề xuất backend Python + cấu trúc `backend/src/agents/…`; `architecture.md` ADR-001 chốt .NET API + Python Agent riêng. → Profile theo **ADR-001**.
- **Mâu thuẫn**: process doc ví dụ tool `search_tiktok_videos`, `calculate_budget`; SRS §3.3 chốt danh sách tool khác (`search_short_videos`, YouTube ưu tiên). → Theo **SRS**.
- **Đã duyệt** (2026-12-21): phiên bản runtime; code trong `working_space/EasyTravel/` cạnh `docs/`; agent không tự commit; Python dùng `venv + pip`.
- **Câu hỏi mở đã chốt**: #1 Hà Nội · #3 Goong Maps + OSM fallback · #4 Google Gemini.
- **Câu hỏi mở còn lại**: #2 guest/login, #5 TTS, #6 nhắc lịch, #7 định dạng xuất, #8 KPI analytics, #9 lưu trữ dữ liệu, #10 nguồn số khẩn cấp, #11–13 video. Feature bị chặn: xem `.agent-workspace/ROADMAP.md`.

### Điểm cần sửa khi áp dụng `docs/map-integration.md` (xử lý trong feature `MAP-01`)
Code mẫu trong tài liệu **không dùng nguyên văn**; planner của `MAP-01` thiết kế lại theo Clean Architecture và sửa các điểm sau:
1. **Base URL sai** (nhiều khả năng do link bị rút gọn khi copy): Goong REST API là `https://rsapi.goong.io` (không phải `https://goong.io`); Nominatim là `https://nominatim.openstreetmap.org`; OSRM là `https://router.project-osrm.org`.
2. **Lộ API key qua log**: key Goong nằm trong query string, mà log mặc định của `HttpClient` ghi cả URL → phải redact query `api_key` trong log hoặc tắt log URL của client này.
3. **Nominatim cấm dùng cho autocomplete** và giới hạn 1 request/giây theo chính sách sử dụng của OSM; OSRM public server chỉ là demo, không dành cho production. → Fallback autocomplete khi Goong lỗi: trả danh sách rỗng + cho nhập tay (vẫn đúng `BR-08`); chỉ fallback geocode/route với throttle 1 req/s.
4. **Giả mạo IP vượt rate limit**: đọc thẳng `X-Forwarded-For` / `CF-Connecting-IP` và `KnownNetworks.Clear()` cho phép client tự đặt IP bất kỳ → chỉ tin forwarded headers từ proxy đã khai báo.
5. **Phủ dữ liệu**: Goong phục vụ autocomplete, geocode, routing/ETA, nhưng **không** có giờ mở cửa và mức giá — dữ liệu cần cho `BR-02`, `BR-03`. → Giờ mở cửa, giá, mô tả, thuyết minh địa điểm Hà Nội phải nằm trong **KB tự curate** (`F-26`); Goong dùng cho toạ độ, tìm kiếm địa chỉ và ETA.
6. **Phân bổ trách nhiệm**: Agent (Python) cần `search_places` / `estimate_travel_time`, còn tài liệu đặt proxy trong .NET. Đề xuất: module KB/Places (.NET) sở hữu toàn bộ tích hợp Goong (1 nơi giữ key, cache, circuit breaker); adapter Places/Routing của Agent gọi endpoint nội bộ của .NET. Thay đổi này cần cập nhật sơ đồ `docs/architecture.md` §2 (hiện vẽ Agent gọi thẳng Maps) — chốt trong `FND-02`/`MAP-01`.
7. Tài liệu viết cho .NET 8 + Controller; dự án dùng .NET 10 + Minimal API → chuyển tương đương.

### Lưu ý khi thiết kế Gemini embedding (`KB-RAG`)
Index HNSW/IVFFlat của pgvector cho kiểu `vector` giới hạn 2000 chiều, trong khi embedding Gemini mặc định có số chiều lớn hơn → cấu hình số chiều đầu ra (vd. 768 hoặc 1536) và cố định trong schema.

## Lịch sử thay đổi
| Phiên bản | Ngày | Thay đổi |
| :--- | :--- | :--- |
| v0.1 | 2026-12-21 | Khởi tạo từ docs Phase 1 + ADR-001/002 |
| v0.2 | 2026-12-21 | Người dùng duyệt giả định; chốt câu hỏi #1 (Hà Nội), #3 (Goong + OSM), #4 (Gemini); thêm điểm cần sửa của map-integration.md |
| v0.3 | 2026-12-21 | Chốt cơ chế guest session (FND-03), thêm lệnh DB migration/rollback cho `UsersDbContext` |
