# Architecture — ĐiThôi

| Mục | Nội dung |
| :--- | :--- |
| **Phiên bản** | v0.1 (Phase 2 kickoff) |
| **Ngày** | 2026-12-15 |
| **Quyết định chính** | **Modular monolith** (khuyến nghị) + **Python AI Agent process** riêng |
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
  Agent --> VDB[(Vector DB / embeddings)]
  Agent --> Ext["External APIs\nMaps · Weather · YouTube …"]
  ModKB --> DB
  ModKB -.-> VDB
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

## 4. Python AI Agent process

Process riêng, không nhồi LangGraph vào .NET.

| Thành phần | Vai trò |
| :--- | :--- |
| LangGraph (hoặc tương đương) | Orchestration đa bước: intent → tools → reason → answer |
| Tool calling | `search_places`, `get_place_details`, `estimate_travel_time`, `get_weather`, `search_short_videos`, `retrieve_narration`, `text_to_speech`, đề xuất itinerary patch |
| RAG | Truy xuất KB/thuyết minh qua Vector DB |
| Memory | Ngữ cảnh ngắn hạn theo `conversation_id` / `trip_id` (load từ API hoặc truyền vào request) |
| Observability | Trace tool/LLM (vd. LangSmith) — `F-27` |

**Hướng gọi (MVP):**
`.NET API` (Conversations / Trips) → `POST /agent/...` (Python) → stream/JSON → API persist + trả SPA.

Agent **không** tự `UPDATE` itinerary đã chốt; trả về proposal → module Trips commit sau xác nhận UI.

---

## 5. Frontend (Vue SPA)

- Mobile-first chat UI + màn lịch trình / theo dõi / thuyết minh / video deep-link.
- Gọi **chỉ** .NET API (không gọi thẳng Agent/LLM từ browser).
- Auth: guest token hoặc login nhẹ do module Users phát hành.

---

## 6. Data ownership (sơ bộ)

| Store | Owner | Ghi chú |
| :--- | :--- | :--- |
| PostgreSQL | .NET modules | Users, Conversations, Trips, Feedback, KB records |
| Vector index | Agent (+ sync từ KB module) | Embeddings thuyết minh/địa điểm |
| Object/cache (optional) | Shared | Cache Places / weather / video search (`NFR-07`) |

---

## 7. Alignment với NFR

| NFR | Cách kiến trúc đáp ứng |
| :--- | :--- |
| `NFR-01` Performance | Stream từ Agent; tool song song trong Python; cache ở API/Agent |
| `NFR-02` Scalability | Scale `api` và `agent` process độc lập trước khi tách module |
| `NFR-03` Availability | Agent/LLM down → API degrade; video/TTS best-effort |
| `NFR-07` Cost | Giới hạn tool calls trong Agent; cache kết quả |
| `NFR-08` Maintainability | Module folders + 2 runtimes rõ (.NET / Python); 1 người vẫn vận hành được |

---

## 8. Evolution path (khi nào tách service)

Chỉ extract khi có tín hiệu rõ, ví dụ:
- Agent QPS/latency đòi scale GPU/worker riêng rất khác API.
- KB indexing trở thành pipeline nặng → service data.
- Nhiều client/team chạm cùng module.

Thứ tự extract gợi ý: **Agent** (đã là process) → **KB indexing** → **Trips** (nếu cần).

---

## 9. Out of scope kiến trúc (MVP)

- Mesh / nhiều DB per module / event bus bắt buộc.
- Browser gọi thẳng LLM.
- Scrape MXH; OTA/payment services.

---

## 10. Next design docs (Phase 2)

- [ ] Module folder structure (.NET) + dependency rules
- [ ] Agent API contract (.NET ↔ Python) + streaming
- [ ] DB schema sơ bộ theo module
- [ ] Agent workflow (LangGraph) chi tiết theo UC-01–07
- [ ] Prompt & tool schemas
