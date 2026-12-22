# Architecture — Easy Travel

| Mục | Nội dung |
| :--- | :--- |
| **Phiên bản** | v0.2 (Phase 2 — thêm ADR-002 Clean Architecture) |
| **Ngày** | 2026-12-21 |
| **Quyết định chính** | **Modular monolith** (khuyến nghị) + **Python AI Agent process** riêng · **Clean Architecture bên trong từng module** (pragmatic) |
| **Tham chiếu** | [SRS.md](./requirement_analysis/SRS.md) · [BRD.md](./requirement_analysis/BRD.md) · Process Phase 2 |

---

## 1. Architecture Decision Record (ADR-001)

### Status
**Accepted** — baseline cho MVP / Phase 2 design.

### Context
MVP do 1 Founder/Developer; cần ranh giới code rõ (Users, Trips, Conversations, KB, Feedback, Agent) nhưng **tránh** chi phí vận hành microservices (nhiều deploy, network latency, distributed tracing bắt buộc). Agent (LangGraph / tools / RAG) phù hợp Python ecosystem; phần product API & SPA có thể nằm stack .NET + Vue.

### Decision
Dùng **modular monolith**:

1. **Một deployable product backend** — ưu tiên **một .NET API** (hoặc một app backend tương đương) + **một Vue SPA**.
2. **Tách module bên trong** theo bounded context (không phải service mạng riêng).
3. **Một process Python riêng** cho **AI Agent** (LangGraph, tool calling, RAG) — gọi từ .NET API qua HTTP/gRPC nội bộ hoặc queue queue, cùng môi trường deploy khi cần.

Giữ boundary sạch như microservices (module API nội bộ, không cross-DB lung tung), nhưng **không** trả “network/ops tax”. Sau này có thể **extract** một module thành service thật nếu tải/đội ngũ đòi hỏi.

### Consequences
| (+) | (−) |
| :--- | :--- |
| Ship nhanh, debug đơn giản, 1–2 pipeline deploy | Phải kỷ luật module boundary (không “big ball of mud”) |
| Share DB/transaction dễ cho Users/Trips/Conversations | Scale độc lập từng module hạn chế hơn microservices |
| Agent Python tách process → chọn đúng stack AI | Thêm 1 process cần healthcheck/contract API Agent |
| Extract dần được | Contract giữa .NET ↔ Python phải version sớm |

### Alternatives considered
| Phương án | Lý do không chọn (MVP) |
| :--- | :--- |
| Full microservices (Users, Trips, Agent, KB…) | Ops nặng, premature cho 1 người |
| All-in-one Python (API + Agent + SPA BFF) | Hợp lệ, nhưng quyết định product API = .NET + Vue đã chọn; Agent vẫn Python |
| Serverless function per use case | Phức tạp state/conversation/memory; khó quan sát Agent đa bước |

---

## 2. High-level topology

```mermaid
flowchart TB
  User["User (mobile browser)"] --> SPA["Vue SPA"]
  SPA --> API[".NET Modular Monolith API"]

  subgraph Monolith[".NET API — Modular Monolith"]
    ModUsers["Module: Users"]
    ModTrips["Module: Trips / Itinerary"]
    ModConv["Module: Conversations"]
    ModKB["Module: KB / Places"]
    ModFeedback["Module: Feedback"]
    Host["Shared: Auth, Config, Persistence, Gateway to Agent"]
  end

  API --> ModUsers
  API --> ModTrips
  API --> ModConv
  API --> ModKB
  API --> ModFeedback
  Host --> DB[(PostgreSQL)]
  Host --> Agent["Python AI Agent Process\n(LangGraph / Tools / RAG)"]

  Agent --> LLM["LLM Provider"]
  Agent --> Ext["External APIs\nWeather · YouTube …"]
  Agent --> ModKB
  ModKB --> Maps["Maps (Goong + OSM fallback)"]
  ModKB --> DB
  ModKB --> VDB[(Vector DB / pgvector)]
```

**Deploy shape (MVP):**
- `web` — Vue SPA (static / CDN)
- `api` — .NET modular monolith
- `agent` — Python process (LangGraph worker/service)
- `db` — PostgreSQL (+ vector extension hoặc vector DB riêng nếu cần)

---

## 3. Module boundaries (.NET)

| Module | Trách nhiệm chính | Map SRS / F-* (gợi ý) |
| :--- | :--- | :--- |
| **Users** | Guest session, đăng nhập nhẹ, hồ sơ sở thích | `F-04`, `F-05` · nhóm A |
| **Trips / Itinerary** | Phương án lịch, chốt, theo dõi chuyến, xuất lịch, cập nhật sau xác nhận | `F-06`–`F-11`, `F-13`–`F-19` · nhóm E |
| **Conversations** | Tạo/lưu/tiếp tục/xóa phiên chat, message log, gắn trip | `F-01`–`F-03` · nhóm B |
| **KB / Places** | Địa điểm curate, thuyết minh text, import KB tối giản; facade tới Places API metadata nếu cache | `F-20`–`F-22`, `F-26` · một phần C/F/G |
| **Feedback** | Rating, báo sai lệch địa điểm | `F-24`, `F-25` · nhóm D |

### Quy tắc boundary
- Module **không** gọi thẳng persistence/table của module khác; qua **application service / interface** nội bộ.
- **Trips** sở hữu itinerary state; Agent chỉ đề xuất → API áp dụng sau khi user confirm (`BR-04`).
- **Conversations** sở hữu transcript; Agent nhận context qua contract, không ghi DB conversation trực tiếp nếu có thể tránh.
- **KB / Places** là nguồn sự thật địa điểm/thuyết minh cho RAG; video short = metadata/link, không host video.

---

## 4. Clean Architecture bên trong module (ADR-002)

### Status
**Accepted** — áp dụng cho .NET API và Python Agent từ Phase 2.

### Context
ADR-001 quyết định **cách chia & deploy** hệ thống (modular monolith + Agent process). Còn thiếu quy tắc **tổ chức code bên trong** mỗi module để: giữ business rule (`BR-01`–`BR-09`) độc lập framework, thay được provider ngoài (LLM, Maps, Weather, YouTube, TTS — `NFR-09`), và test được logic mà không cần DB/API thật. Đồng thời MVP chỉ 1 người (`NFR-08`) → không được over-engineer.

### Decision
Áp dụng **Clean Architecture theo từng module** (không phải một bộ layer chung cho cả app), ở mức **pragmatic**:

1. Module có nghiệp vụ thật (**Trips/Itinerary**, **Conversations**) → đủ 4 layer: `Domain` · `Application` · `Infrastructure` · `Api`.
2. Module mỏng/CRUD (**Feedback**, phần lớn **Users**, **KB/Places**) → 1 project chia folder theo layer; được gộp `Application` + `Infrastructure` nếu logic đơn giản.
3. Giao tiếp giữa module chỉ qua `*.Contracts` (DTO + interface public).
4. Python Agent dùng biến thể nhẹ **Ports & Adapters (hexagonal)**.

### Cấu trúc thư mục (.NET)

```
src/
  Host/                          # Program.cs, DI composition, auth, config, middleware
  Shared/
    Shared.Kernel/               # Result, Error, base Entity/ValueObject, IClock, domain event base
    Shared.AgentClient/          # HTTP + SSE client dùng chung gọi Python Agent (chỉ Infrastructure & Host)
  Modules/
    Trips/
      Trips.Domain/              # Itinerary, Stop, TripStatus, ItineraryProposal; BR-02/03/04 — không dependency
      Trips.Application/         # Use cases (CreateDraft, ApplyProposal, ConfirmItinerary…), ports: IItineraryRepository, IAgentGateway
      Trips.Infrastructure/      # EF Core (schema `trips`), Agent HTTP client, cache
      Trips.Api/                 # Endpoints, request/response mapping
      Trips.Contracts/           # DTO + interface public cho module khác
    Conversations/               # Cấu trúc tương tự Trips
    Users/                       # 1 project: Domain/ Application/ Infrastructure/ Api/ (folder)
    KB/                          # 1 project + Contracts
    Feedback/                    # 1 project + Contracts
tests/
  Trips.Domain.Tests/
  Trips.Application.Tests/
  Architecture.Tests/            # NetArchTest — enforce dependency rules
```

### Dependency rules

```mermaid
flowchart LR
  Api["*.Api"] --> App["*.Application"]
  Infra["*.Infrastructure"] --> App
  App --> Domain["*.Domain"]
  Domain --> Kernel["Shared.Kernel"]
  App -.-> OtherContracts["OtherModule.Contracts"]
  Host --> Api
  Host --> Infra
```

| Quy tắc | Ý nghĩa |
| :--- | :--- |
| `Domain` không phụ thuộc gì (trừ `Shared.Kernel`) | Không EF Core, không HTTP, không ASP.NET trong Domain |
| `Application` chỉ phụ thuộc `Domain` | Định nghĩa **port** (interface); không biết DB/API cụ thể |
| `Infrastructure` implement port của `Application` | EF Core, HTTP client tới Agent/Maps/Weather, cache |
| `Api` chỉ gọi `Application` | Controller/endpoint mỏng, không chứa business rule |
| Module A chỉ tham chiếu `B.Contracts` | Cấm reference `B.Domain` / `B.Infrastructure` / table của B |
| `Host` là composition root duy nhất | Đăng ký DI cho mọi module |

Enforce bằng **project reference** + **architecture test** (NetArchTest) trong CI.

### Mapping nghiệp vụ → layer (ví dụ)

| Nghiệp vụ | Layer | Ghi chú |
| :--- | :--- | :--- |
| `BR-04` chỉ sửa lịch sau xác nhận | `Trips.Domain` (`Itinerary.ApplyProposal` yêu cầu trạng thái confirmed) | Agent chỉ trả `ItineraryProposal` |
| `BR-02` ngân sách, `BR-03` khả thi | `Trips.Domain` (domain service / invariant) | Test unit không cần DB |
| Gọi Agent, timeout/retry/fallback (`NFR-03`, `NFR-06`) | `Trips.Infrastructure` / `Conversations.Infrastructure` (adapter `IAgentGateway`) | Degrade tập trung 1 chỗ |
| Lưu transcript | `Conversations.Application` + `Infrastructure` | Agent không ghi DB trực tiếp |
| Cache Places/Weather (`NFR-07`) | `Infrastructure` (decorator quanh adapter) | Application không biết có cache |

### Persistence
- **Một PostgreSQL**, mỗi module **một schema riêng** (`users`, `trips`, `conversations`, `kb`, `feedback`), DbContext riêng và bảng lịch sử migration riêng (`<schema>.__ef_migrations_history`).
- Migration chạy bằng lệnh tường minh (`dotnet tool run dotnet-ef database update …`), không tự migrate khi Host khởi động.
- Không join/FK chéo schema; cần dữ liệu module khác → gọi qua `Contracts`.
- Giúp extract module thành service sau này (§9).

### Python AI Agent — Ports & Adapters

```
agent/
  domain/          # Model thuần: ItineraryProposal, Place, NarrationChunk; rule BR-07/BR-09
  ports/           # Protocol: PlacesPort, WeatherPort, VideoPort, NarrationRetriever, TTSPort, LLMPort
  adapters/        # GoogleMapsAdapter, OpenWeatherAdapter, YouTubeAdapter, VectorRetriever, TTS…
  graph/           # LangGraph workflow — chỉ phụ thuộc ports
  api/             # FastAPI endpoints (contract với .NET), streaming
  config/          # Composition: chọn adapter theo env
```

- Tool của LangGraph gọi **port**, không gọi SDK trực tiếp → mock được khi eval Agent, đổi provider không đụng graph.
- Prompt & tool schema versioned trong repo (`NFR-08`).

### Không áp dụng ở MVP (tránh over-engineering)
- MediatR/CQRS cho mọi use case — chỉ thêm khi handler/pipeline thật sự phình.
- Repository bọc mọi bảng — module CRUD dùng DbContext trực tiếp trong `Application`/`Infrastructure` gộp là chấp nhận được.
- Tách project cho từng layer ở module mỏng.
- Domain events xuyên module qua message bus — dùng in-process event/interface trước.

### Consequences
| (+) | (−) |
| :--- | :--- |
| Business rule (`BR-*`) test được độc lập DB/LLM | Nhiều project/boilerplate hơn ở Trips & Conversations |
| Đổi provider ngoài chỉ sửa adapter | Cần kỷ luật + architecture test để không “lủng” layer |
| Boundary module rõ → dễ extract service | Mapping DTO ↔ Domain tốn công |
| Pragmatic: module mỏng vẫn đơn giản | Hai mức độ chặt chẽ khác nhau cần ghi rõ trong code review |

---

## 5. Python AI Agent process

Process riêng, không nhồi LangGraph vào .NET.

| Thành phần | Vai trò |
| :--- | :--- |
| LangGraph (hoặc tương đương) | Orchestration đa bước: intent → tools → reason → answer |
| Tool calling | `search_places`, `get_place_details`, `estimate_travel_time`, `get_weather`, `search_short_videos`, `retrieve_narration`, `text_to_speech`, đề xuất itinerary patch |
| RAG | Truy xuất KB/thuyết minh qua Vector DB |
| Memory | Ngữ cảnh ngắn hạn theo `conversation_id` / `trip_id` (load từ API hoặc truyền vào request) |
| Observability | Trace tool/LLM (vd. LangSmith) — `F-27` |

**Hướng gọi (MVP):**
`.NET API` (Conversations / Trips qua `Shared.AgentClient`) → `POST /v1/chat/stream` (Python Agent, xác thực `X-Internal-Token`) → SSE stream → API persist + trả SPA. Chi tiết contract: [docs/agent-contract.md](./agent-contract.md).

Agent **không** tự `UPDATE` itinerary đã chốt; trả về proposal → module Trips commit sau xác nhận UI.

---

## 6. Frontend (Vue SPA)

- Mobile-first chat UI + màn lịch trình / theo dõi / thuyết minh / video deep-link.
- Gọi **chỉ** .NET API (không gọi thẳng Agent/LLM từ browser).
- Auth: guest session mặc định bằng cookie `et_guest` (`HttpOnly`, `SameSite=Lax`, `Path=/api`, `Secure` ngoài `Development`) chứa opaque token; DB chỉ lưu SHA-256 hash tại `users.guest_sessions`. `Host` áp dụng fallback authorization policy yêu cầu scheme `GuestSession` (endpoint công khai phải gắn `AllowAnonymous`). Endpoint ghi dữ liệu ở các feature sau phải yêu cầu `Content-Type: application/json` để giảm rủi ro CSRF.

---

## 7. Data ownership (sơ bộ)

| Store | Owner | Ghi chú |
| :--- | :--- | :--- |
| PostgreSQL | .NET modules | Mỗi module 1 schema (`users`, `trips`, `conversations`, `kb`, `feedback`); không FK chéo schema |
| Vector index | Agent (+ sync từ KB module) | Embeddings thuyết minh/địa điểm |
| Object/cache (optional) | Shared | Cache Places / weather / video search (`NFR-07`) |

---

## 8. Alignment với NFR

| NFR | Cách kiến trúc đáp ứng |
| :--- | :--- |
| `NFR-01` Performance | Stream từ Agent; tool song song trong Python; cache ở API/Agent |
| `NFR-02` Scalability | Scale `api` và `agent` process độc lập trước khi tách module |
| `NFR-03` Availability | Agent/LLM down → API degrade; video/TTS best-effort; fallback tập trung trong adapter Infrastructure (§4) |
| `NFR-06` Reliability | Timeout/retry trong adapter; `BR-04` (không tự ghi đè lịch) nằm trong `Trips.Domain` |
| `NFR-07` Cost | Giới hạn tool calls trong Agent; cache kết quả (decorator ở Infrastructure) |
| `NFR-08` Maintainability | Module folders + Clean Architecture per module (§4) + 2 runtimes rõ (.NET / Python); 1 người vẫn vận hành được |
| `NFR-09` Integration | Provider ngoài sau port/adapter → đổi provider không sửa Domain/Application/graph |

---

## 9. Evolution path (khi nào tách service)

Chỉ extract khi có tín hiệu rõ, ví dụ:
- Agent QPS/latency đòi scale GPU/worker riêng rất khác API.
- KB indexing trở thành pipeline nặng → service data.
- Nhiều client/team chạm cùng module.

Thứ tự extract gợi ý: **Agent** (đã là process) → **KB indexing** → **Trips** (nếu cần).

---

## 10. Out of scope kiến trúc (MVP)

- Mesh / nhiều DB per module / event bus bắt buộc.
- Browser gọi thẳng LLM.
- Scrape MXH; OTA/payment services.

---

## 11. Next design docs (Phase 2)

- [x] Module folder structure (.NET) + dependency rules — xem §4 (ADR-002)
- [x] Setup solution skeleton + `Architecture.Tests` (NetArchTest) theo §4
- [x] Agent API contract (.NET ↔ Python) + streaming — xem [docs/agent-contract.md](./agent-contract.md)
- [ ] DB schema sơ bộ theo module
- [ ] Agent workflow (LangGraph) chi tiết theo UC-01–07
- [ ] Prompt & tool schemas
