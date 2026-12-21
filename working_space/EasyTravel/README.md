# Easy Travel

Trợ lý AI du lịch tiếng Việt (khu vực thí điểm: Hà Nội) — lập lịch trình theo sở thích và ngân sách, đồng hành xử lý phát sinh trong chuyến đi, thuyết minh tại điểm đến, và gợi ý video short tham khảo.

## Kiến trúc

- **Product API (`backend/`)**: .NET 10 Modular Monolith (Clean Architecture per module: `Trips`, `Conversations`, `Users`, `KB`, `Feedback`) + `Shared.Kernel` + `Host`.
- **AI Agent (`agent/`)**: Python 3.12 + FastAPI + LangGraph (Ports & Adapters).
- **Web SPA (`web/`)**: Vue 3 + Vite + TypeScript (mobile-first).
- **Database (`docker-compose.yml`)**: PostgreSQL 16 + `pgvector`.

Xem chi tiết tại [docs/](docs/) và [.agent-workspace/](.agent-workspace/).

## Yêu cầu cài đặt

- Docker Desktop
- .NET SDK 10
- Python 3.12
- Node.js 22+ & npm

## Cổng dịch vụ (local dev)

| Dịch vụ | URL |
| :--- | :--- |
| Web SPA (Vite) | `http://localhost:5173` |
| .NET API (`Host`) | `http://localhost:5080` |
| Python AI Agent | `http://127.0.0.1:8001` |
| PostgreSQL (`db`) | `localhost:5432` |

## Hướng dẫn chạy local

Mọi lệnh chạy từ thư mục `working_space/EasyTravel/` trừ khi có `cd`.

### 1. Tạo file `.env` và khởi động PostgreSQL

```powershell
copy .env.example .env
docker compose up -d db
docker compose ps
```

Kiểm tra extension `vector`:

```powershell
docker compose exec db psql -U easytravel -d easytravel -c "\dx"
```

### 2. Cấu hình user-secrets và chạy DB migration cho .NET Host

```powershell
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=easytravel;Username=easytravel;Password=change-me" --project backend/src/Host
dotnet tool restore
dotnet tool run dotnet-ef database update --project backend/src/Modules/Users/Users --startup-project backend/src/Host --context UsersDbContext
dotnet tool run dotnet-ef database update --project backend/src/Modules/Conversations/Conversations.Infrastructure --startup-project backend/src/Host --context ConversationsDbContext
```

Rollback migration `AddTripContext` (nếu cần):

```powershell
dotnet tool run dotnet-ef database update InitialConversations --project backend/src/Modules/Conversations/Conversations.Infrastructure --startup-project backend/src/Host --context ConversationsDbContext
```

### 3. Chạy Python AI Agent

```powershell
cd agent
python -m venv .venv
.\.venv\Scripts\pip install -e ".[dev]"
.\.venv\Scripts\uvicorn easytravel_agent.api.app:create_app --factory --host 127.0.0.1 --port 8001
```

(macOS/Linux dùng `.venv/bin/pip` và `.venv/bin/uvicorn`.)

Kiểm tra: `http://127.0.0.1:8001/health`

Lưu ý Windows: dùng `127.0.0.1` thay vì `localhost` cho `Agent:BaseUrl` để tránh độ trễ ~2s khi fallback IPv6 (`::1`) sang IPv4 (`127.0.0.1`).

### 4. Chạy .NET API (`Host`)

```powershell
dotnet run --project backend/src/Host
```

Kiểm tra: `http://localhost:5080/api/health`

### 5. Chạy Vue SPA

```powershell
cd web
npm ci
npm run dev
```

Mở trình duyệt tại `http://localhost:5173` (proxy `/api` → `http://localhost:5080`).

## Các lệnh build / lint / test

| Mục đích | Lệnh |
| :--- | :--- |
| Hạ tầng local | `docker compose up -d db` |
| .NET build | `dotnet build backend/EasyTravel.sln` |
| .NET format check | `dotnet format backend/EasyTravel.sln --verify-no-changes` |
| .NET test | `dotnet test backend/EasyTravel.sln` |
| .NET chạy | `dotnet run --project backend/src/Host` |
| Agent lint | `cd agent && .\.venv\Scripts\ruff check . && .\.venv\Scripts\ruff format --check . && .\.venv\Scripts\mypy src && .\.venv\Scripts\lint-imports` |
| Agent test | `cd agent && .\.venv\Scripts\pytest` |
| Agent chạy | `cd agent && .\.venv\Scripts\uvicorn easytravel_agent.api.app:create_app --factory --host 127.0.0.1 --port 8001` |
| Web lint | `cd web && npm run lint && npm run type-check` |
| Web test | `cd web && npm run test:unit -- --run` |
| Web build / chạy | `cd web && npm run build` · `npm run dev` |

## Tài liệu

- [docs/requirement_analysis/](docs/requirement_analysis/) — BRD, SRS, Use Cases, User Stories
- [docs/architecture.md](docs/architecture.md) — ADR-001 / ADR-002
- [docs/agent-contract.md](docs/agent-contract.md) — Contract v1 .NET ↔ Agent (`POST /v1/chat/stream`)
- [.agent-workspace/PROJECT-PROFILE.md](.agent-workspace/PROJECT-PROFILE.md) — Hồ sơ kỹ thuật dự án
- [.agent-workspace/features/FND-01-solution-skeleton/](.agent-workspace/features/FND-01-solution-skeleton/) — SPEC & PLAN cho skeleton
