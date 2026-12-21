# ROADMAP — Easy Travel MVP

| Mục | Nội dung |
| :--- | :--- |
| Phiên bản | v0.2 |
| Cập nhật | 2026-12-21 |
| Nguồn | `PROJECT-PROFILE.md` v0.2 · SRS v1.1 · use-cases · user-stories · process doc §IV (5 sprint) · `docs/map-integration.md` |
| Đã chốt | Thí điểm **Hà Nội** · LLM/embedding **Google Gemini** · Bản đồ **Goong Maps** + OSM fallback |

Mỗi dòng là một **feature cắt dọc** (vertical slice): một lần đi qua `architect-planner` → `implementation-executor` → `qa-code-reviewer`, có thư mục riêng trong `features/`. Thứ tự đã tính phụ thuộc; feature cùng milestone có thể đổi chỗ nếu không phụ thuộc nhau.

Trạng thái: `Planned` · `Draft` · `Ready` · `In Progress` · `In Review` · `Done` · `Blocked`

## 1. Lộ trình

### M0 — Nền tảng (Phase 2 design → code skeleton)

| ID | Feature | Yêu cầu | Phụ thuộc | Chặn bởi câu hỏi | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `FND-01` | Solution skeleton 3 runtime + Postgres + health end-to-end + architecture tests | ADR-001/002, `NFR-02`, `NFR-03`, `NFR-08` | — | — | **Done** |
| `FND-02` | Contract .NET ↔ Agent (SSE `POST /v1/chat/stream`, `Shared.AgentClient` có timeout/retry/fallback, `LLMPort` fake + Gemini) | `NFR-01`, `NFR-03`, `NFR-04`, `NFR-06`, architecture §11 | FND-01 | — | **Done** |
| `FND-03` | Guest session: module Users phát token ẩn danh qua cookie `HttpOnly` (DB lưu hash, schema `users`, migration EF Core đầu tiên), mọi API mặc định yêu cầu phiên, `IGuestContext` cho module khác | `F-05` (phần guest), `US-19`, `NFR-04` | FND-01 | #2 (Non-blocking: giả định guest trước) | **Done** |

### M1 — Hội thoại (UC-01, UC-02)

| ID | Feature | Yêu cầu | Phụ thuộc | Chặn bởi câu hỏi | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `F-01` | Lưu hội thoại + chat UI + system prompt (dùng `Shared.AgentClient` & Gemini adapter từ `FND-02`) | `F-01`, `US-01`, `UC-01` | FND-02, FND-03 | — | Planned |
| `F-02` | Intent + slot filling ngữ cảnh tối thiểu | `F-02`, `BR-01`, `US-02`, `UC-02` | F-01 | — | Planned |

### M2 — Bản đồ, Knowledge Base & RAG (process Phase 3)

| ID | Feature | Yêu cầu | Phụ thuộc | Chặn bởi câu hỏi | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `MAP-01` | Tích hợp Goong trong module KB/Places: autocomplete, geocode, reverse geocode, route/ETA; cache; circuit breaker; fallback OSM; rate limit; endpoint cho SPA và endpoint nội bộ cho Agent | `F-07`, `F-18`, `BR-03`, `BR-08`, `NFR-03`, `NFR-06`, `NFR-07`, `docs/map-integration.md` | FND-01 | — (phải xử lý 7 điểm cần sửa trong Profile §10) | Planned |
| `F-26` | Import/cập nhật KB địa điểm & thuyết minh **Hà Nội** (CLI/script, không admin console): toạ độ lấy qua Goong; giờ mở cửa, giá, mô tả, thuyết minh do curate | `F-26`, `US-18`, `UC-09` | FND-01, MAP-01 | — (độ phủ KB tối thiểu chốt trong SPEC) | Planned |
| `KB-RAG` | Embedding Gemini + pgvector + retrieval + bộ eval retrieval (câu hỏi về Hà Nội) | `F-21`, `F-12`, `NFR-05` | F-26 | — (chọn model & số chiều embedding trong SPEC) | Planned |

### M3 — Lập lịch trình (UC-03, UC-05 phần chốt)

| ID | Feature | Yêu cầu | Phụ thuộc | Chặn bởi câu hỏi | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `F-06` | Sinh 1–3 phương án lịch + kiểm tra khả thi + ngân sách + nhãn độ tin cậy (tools `search_places`, `get_place_details`, `estimate_travel_time`) | `F-06`, `F-07`, `F-08`, `F-12`, `BR-02`, `BR-03`, `BR-06`, `US-04` | F-02, KB-RAG, MAP-01 | — | Planned |
| `F-09` | Tinh chỉnh lịch qua chat | `F-09`, `US-05` | F-06 | — | Planned |
| `F-10` | Chốt lịch, trạng thái "đang chạy" (module Trips) | `F-10`, `US-07` | F-09 | — | Planned |

### M4 — Đồng hành trong chuyến đi (UC-05, UC-06)

| ID | Feature | Yêu cầu | Phụ thuộc | Chặn bởi câu hỏi | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `F-18` | Vị trí GPS opt-in + nhập tay (autocomplete & reverse geocode qua MAP-01, bản đồ MapLibre) | `F-18`, `BR-08`, `US-12` | MAP-01 | #9 (thời hạn lưu vị trí) | Planned |
| `F-13` | Theo dõi tiến độ + nhắc khung giờ in-app | `F-13`, `US-09` | F-10 | **#6 push vs in-app** | Planned |
| `F-14` | Báo sự cố → 1–3 phương án thay thế → xác nhận mới cập nhật lịch (`get_weather`) | `F-14`–`F-17`, `BR-04`, `BR-05`, `US-10`, `US-11` | F-10, F-18 | #10 nguồn số khẩn cấp | Planned |

### M5 — Thuyết minh tại điểm (UC-07)

| ID | Feature | Yêu cầu | Phụ thuộc | Chặn bởi câu hỏi | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `F-20` | Xác định điểm + thuyết minh văn bản 150–300 từ + Q&A tại chỗ | `F-20`–`F-22`, `BR-06`, `BR-07`, `US-13`, `US-14` | KB-RAG, F-18 | — | Planned |
| `F-23` | Thuyết minh audio TTS có cache | `F-23`, `US-15` | F-20 | **#5 TTS trong MVP?** | Planned |

### M6 — Should-have

| ID | Feature | Yêu cầu | Phụ thuộc | Chặn bởi câu hỏi | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `F-03` | Danh sách / mở lại hội thoại & lịch đã chốt | `F-03`, `US-03` | F-10 | #2, #9 | Planned |
| `F-28` | Video short YouTube theo điểm (metadata + deep-link, cache) | `F-28`, `BR-09`, `US-06`, `UC-04` | F-06 | **#11, #12, #13** | Planned |
| `F-11` | Xuất lịch dạng văn bản | `F-11`, `US-08`, `UC-10` | F-10 | **#7 định dạng** | Planned |
| `F-24` | Rating + báo sai lệch + tóm tắt cuối chuyến | `F-19`, `F-24`, `F-25`, `US-16`, `US-17`, `UC-08` | F-10 | #8 | Planned |
| `F-27` | Observability Agent (LangSmith trace, latency, cost) | `F-27`, `NFR-06`, `NFR-07` | F-01 | — | Planned |

### M7 — Kiểm thử, đánh giá & triển khai (process Phase 6–7)

| ID | Feature | Yêu cầu | Phụ thuộc | Chặn bởi câu hỏi | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `EVAL-01` | Bộ test dataset Agent (intent, tool selection, safety) + ngưỡng nghiệm thu (process §V.4) | process §6.3–6.8 | F-14, F-20 | — | Planned |
| `OPS-01` | Container hoá api/agent/web, deploy, monitoring | `NFR-03`, process §7 | EVAL-01 | Chưa chọn hạ tầng deploy | Planned |

### Could-have (sau MVP)
`F-04` hồ sơ sở thích · `F-05` đăng nhập đầy đủ · `F-29` đổi bộ video.

## 2. Câu hỏi mở cần chốt sớm

Đã chốt (2026-12-21): #1 Hà Nội · #3 Goong Maps + OSM fallback · #4 Google Gemini.

Quyết định thiết kế sẽ chốt trong SPEC của feature tương ứng (không cần hỏi trước):

| Quyết định | Feature |
| :--- | :--- |
| Agent gọi bản đồ qua endpoint nội bộ của .NET hay gọi thẳng Goong (đề xuất: qua .NET) | MAP-01 (FND-02 chỉ làm chiều .NET → Agent) |
| Model Gemini cho chat / intent | FND-02 (chọn để smoke, SPEC Q1) · F-01 chốt cho chat thật |
| Model + số chiều embedding (≤ 2000 để dùng index pgvector) | KB-RAG |
| Độ phủ KB Hà Nội tối thiểu (số địa điểm, loại hình, khu vực) | F-26 |

Câu hỏi còn mở, theo thứ tự ảnh hưởng tới lộ trình:

| # | Câu hỏi (docs §5) | Chặn | Cần trước |
| :--- | :--- | :--- | :--- |
| 2 | Guest trước, login sau? | FND-03 (đang giả định guest) | FND-03 |
| 6 | Nhắc lịch push hay in-app | F-13 | M4 |
| 5 | TTS trong MVP? | F-23 | M5 |
| 10 | Nguồn số khẩn cấp | F-14 | M4 |
| 9 | Thời hạn lưu vị trí / chat | F-18, F-03 | M4 |
| 7, 8, 11–13 | Xuất lịch, KPI analytics, video | M6 | M6 |

## 3. Đối chiếu với 5 sprint trong process doc

| Sprint (process §IV) | Milestone tương ứng |
| :--- | :--- |
| Sprint 1 — Requirement & Architecture | Phase 1 docs (xong) + M0 |
| Sprint 2 — Knowledge Base & RAG | M2 (thêm MAP-01) |
| Sprint 3 — Agent Development | M1 (phần Agent) + M3/M4/M5 (tools, workflow) |
| Sprint 4 — Application & Integration | M1, M3, M4, M5 (phần .NET/Vue) |
| Sprint 5 — Testing & Deployment | M7 |

Khác biệt có chủ đích: roadmap cắt **dọc theo feature** (mỗi feature đi đủ Agent + API + UI + test) thay vì cắt **ngang theo tầng** như process doc, để có sản phẩm chạy được sớm và QA theo từng feature.
