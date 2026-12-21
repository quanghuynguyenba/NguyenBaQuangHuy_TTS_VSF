# Software Requirement Specification (SRS) — Easy Travel

| Mục | Nội dung |
| :--- | :--- |
| **Dự án** | Easy Travel |
| **Phiên bản** | v1.1 (Phase 1 Complete + ADR-001 architecture pointer) |
| **Ngày** | 2026-12-15 |
| **Tham chiếu BRD** | [BRD.md](./BRD.md) |
| **Chi tiết phân tích** | [phan-tich-nghiep-vu-nguoi-dung-pham-vi.md](./phan-tich-nghiep-vu-nguoi-dung-pham-vi.md) |

---

## 1. Giới thiệu

### 1.1. Mục đích
Đặc tả yêu cầu phần mềm chatbot/AI Agent `Easy Travel` đủ để chuyển sang **Phase 2 — System & Agent Design**.

### 1.2. Phạm vi sản phẩm
Trợ lý AI du lịch tiếng Việt: lập lịch, đồng hành khi đang đi, thuyết minh tại điểm, gợi ý video short tham khảo. **Không** gồm thanh toán hay sàn đặt chỗ ở MVP.

### 1.3. Định nghĩa viết tắt

| Thuật ngữ | Nghĩa |
| :--- | :--- |
| QT | Quy trình nghiệp vụ (1–3) |
| BV | Nghiệp vụ catalog |
| BR | Business Rule |
| F | Functional feature |
| NFR | Non-functional requirement |
| KB | Knowledge Base |

---

## 2. Tổng quan hệ thống

### 2.1. Góc nhìn người dùng
Người dùng chat với Agent trên Web mobile-first; có thể guest hoặc đăng nhập nhẹ; trong chuyến đi báo sự cố / nghe thuyết minh / xem video gợi ý.

### 2.2. Chức năng cấp cao (nhóm hệ thống — Phase 1.3)

| Nhóm | Nội dung |
| :--- | :--- |
| A. User Management | Guest, login nhẹ, sở thích; không RBAC đầy đủ |
| B. Conversation Management | Tạo/chat/lưu/tiếp tục phiên; thu thập ngữ cảnh |
| C. AI Agent | Intent, slot filling, RAG, tools, memory, tuân BR |
| D. Feedback | Rating, báo sai, cải thiện AI |
| E. Trip & Itinerary | Lập lịch, video short, theo dõi, GPS, xuất, tóm tắt |
| F. On-site Narration | Text / Q&A / TTS |
| G. Lightweight Ops | KB thủ công, observability |

Chi tiết bảng: §4.0 tài liệu phân tích.

### 2.3. Actors
- `U-01` Solo traveler, `U-02` Nhóm/cặp đôi, `U-03` Văn hóa–lịch sử, `U-04` Founder/ops.
- Hệ thống ngoài: LLM, Vector DB/KB, Maps/Places, Weather, YouTube (và TikTok/FB nếu hợp lệ), TTS, Observability.

---

## 3. Yêu cầu chức năng

Nguồn chân lý: mã `F-01`–`F-29` trong §4.1 tài liệu phân tích.

### 3.1. Must-have (MVP bắt buộc) — tóm tắt

| Nhóm | Mã tiêu biểu |
| :--- | :--- |
| Chat & ngữ cảnh | `F-01`, `F-02` |
| Lập lịch & chốt | `F-06`–`F-10`, `F-12` |
| Đồng hành | `F-13`–`F-18` |
| Thuyết minh | `F-20`–`F-22` |
| Ops KB | `F-26` |

### 3.2. Should-have / Could-have — tóm tắt

| Ưu tiên | Mã tiêu biểu |
| :--- | :--- |
| Should | `F-03`, `F-11`, `F-19`, `F-23`, `F-24`, `F-25`, `F-27`, `F-28` |
| Could | `F-04`, `F-05`, `F-29` |

### 3.3. Tools Agent (MVP sơ bộ)

`search_places`, `get_place_details`, `estimate_travel_time`, `get_weather`, `search_short_videos`, `retrieve_narration`, `text_to_speech`, `update_itinerary` (chỉ sau xác nhận).

Chi tiết: §4.0.C tài liệu phân tích · Use Cases: [use-cases.md](./use-cases.md).

### 3.4. Business Rules ràng buộc hành vi phần mềm

`BR-01`–`BR-09` là yêu cầu bắt buộc với Agent/Backend (ngữ cảnh tối thiểu, ngân sách, khả thi, xác nhận trước khi sửa lịch, thời tiết/an toàn, độ tin cậy, độ dài thuyết minh, GPS fallback, video chọn lọc).

---

## 4. Yêu cầu phi chức năng

| Mã | Nhóm | Tiêu chí chính |
| :--- | :--- | :--- |
| `NFR-01` | Performance | Lập lịch `< 5 phút`; phát sinh `< 15 giây`; thuyết minh cache `< 5 giây` |
| `NFR-02` | Scalability | Stateless API; scale sau khi thí điểm |
| `NFR-03` | Availability | Core ≥ 99% giờ dùng thử; degrade khi LLM/API lỗi; video/TTS best-effort |
| `NFR-04` | Security & Privacy | HTTPS; GPS opt-in; tối thiểu dữ liệu; disclaimer |
| `NFR-05` | Accuracy | Sai lệch địa điểm `< 5%`; không lấy sự thật từ video MXH |
| `NFR-06` | Reliability | Timeout/retry/fallback; không tự ghi đè lịch |
| `NFR-07` | Cost Optimization | Cache; giới hạn tool calls; kiểm soát LLM/API |
| `NFR-08` | Maintainability | 1 người vận hành; prompt/tool versioned |
| `NFR-09` | Integration | LLM, RAG, Maps, Weather, YouTube; không OTA/scrape |
| `NFR-10` | Platforms | Web mobile-first, tiếng Việt |

Chi tiết: §4.3 tài liệu phân tích.

---

## 5. Phạm vi (Scope)

### 5.1. In-Scope
Xem §4.1 (`F-*` + MoSCoW) và catalog `BV-*`.

### 5.2. Out-of-Scope (Phase 1)
Thanh toán, OTA, collab realtime, đa ngôn ngữ/quốc gia, offline, admin RBAC đầy đủ, social feed vô hạn, scrape MXH, tư vấn y tế/pháp lý, GPS nền liên tục, native store bắt buộc.

### 5.3. User Stories
[user-stories.md](./user-stories.md)

---

## 6. Ràng buộc kỹ thuật sơ bộ (đầu vào Phase 2)

### 6.1. Quyết định kiến trúc (đã chốt)
Xem chi tiết: [architecture.md](../architecture.md) — **ADR-001 Modular monolith**.

| Thành phần | Lựa chọn MVP |
| :--- | :--- |
| Style | **Modular monolith** (boundary sạch, chưa microservices) |
| Product API | **Một .NET API** — modules: `Users`, `Trips/Itinerary`, `Conversations`, `KB/Places`, `Feedback` |
| Frontend | **Một Vue SPA** (mobile-first); chỉ gọi .NET API |
| AI Agent | **Một Python process** riêng (LangGraph / tools / RAG); .NET gọi qua contract nội bộ |
| Data | PostgreSQL sở hữu bởi .NET modules; vector index cho RAG (Agent + sync từ KB) |
| Evolution | Có thể extract module → service sau khi có tín hiệu scale/ops |

### 6.2. Ràng buộc tích hợp khác
- Agent framework: LangGraph (hoặc tương đương) + tool calling + memory.
- RAG trên KB địa điểm & thuyết minh.
- YouTube Data API ưu tiên cho `search_short_videos`; TikTok/Facebook chỉ khi ToS/API cho phép.
- Observability (vd. LangSmith) cho `F-27`.
- Browser **không** gọi thẳng LLM/Agent.

Open questions còn lại: §5 tài liệu phân tích (không chặn đóng Phase 1; cần chốt sớm khi vào design).

---

## 7. Tiêu chí chấp nhận Phase 1 → Phase 2

- [x] BRD / SRS / Use Cases / User Stories có trong `docs/requirement_analysis/`
- [x] Functional + NFR + Scope đã định nghĩa
- [x] Actors, BV, BR, F, NFR có mã tham chiếu ổn định
- [ ] Open questions ưu tiên (khu thí điểm, Places API, LLM provider, YouTube-only) — theo dõi song song Phase 2
