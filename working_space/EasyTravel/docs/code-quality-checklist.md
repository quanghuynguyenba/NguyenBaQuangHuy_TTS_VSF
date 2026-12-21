# Code Quality & Pre-Commit Checklist — Easy Travel

> **Tham chiếu:** [architecture.md](./architecture.md) (Modular Monolith `.NET` + `Vue SPA` + `Python AI Agent`)

---

## 1. Checklist Clean Code trước khi Commit

- [ ] **Đặt tên rõ ràng:** Tên biến, hàm, class, endpoint thể hiện đúng thuật ngữ nghiệp vụ (`ItineraryProposal`, `ConfirmTrip`, `GuestSession`).
- [ ] **Luồng điều khiển sạch:** Đã dùng Early Return (Guard Clauses) cho các bước validate đầu vào chưa? Tránh `if/else` lồng sâu và Magic Numbers.
- [ ] **Giữ ranh giới Module (.NET):** Có gọi chéo bảng DB giữa các module `.NET` (`Users`, `Trips`, `Conversations`, `KB`, `Feedback`) không? (Phải giao tiếp qua Application Service / Interface nội bộ).
- [ ] **Xử lý lỗi & Fallback:** Các lỗi từ External API (Maps, Weather, YouTube, TTS) hoặc LLM/RAG có được log và xử lý fallback rõ ràng (`NFR-03`) thay vì nuốt lỗi im lặng không?
- [ ] **Linter & Formatter:** Đã chạy linter/formatter tương ứng trước khi commit chưa?
  - `.NET`: `dotnet format` / Roslyn Analyzers
  - `Python`: `ruff check` & `ruff format` (và `mypy` nếu có type check)
  - `Vue / TS`: `eslint` / `prettier` / `vue-tsc`

---

## 2. Kiểm tra nhanh theo từng tầng kiến trúc

### `.NET Modular Monolith`
- [ ] Tách đúng trách nhiệm (SRP): Controller chỉ nhận/trả HTTP; logic điều phối ở Service; validate ở Validator; truy vấn DB ở Repository.
- [ ] Module `Trips` chỉ commit thay đổi lịch trình đã chốt sau khi có xác nhận từ user (`BR-04`), không để Agent tự ghi đè DB.

### `Python AI Agent`
- [ ] Tách biệt **Orchestration (LangGraph)** và **Tools** (`search_places`, `get_weather`, `retrieve_narration`, `text_to_speech`) để viết Unit Test mock được mà không tốn token LLM (`NFR-07`).
- [ ] Có giới hạn số vòng lặp tool (`max_iterations`) và timeout cho mỗi External API call.
- [ ] Contract JSON trả về cho `.NET API` được validate rõ ràng (schema/Pydantic).

### `Vue SPA`
- [ ] Mọi request chỉ đi qua `.NET API`, không gọi thẳng LLM hoặc Python Agent từ browser.
- [ ] Trạng thái loading, error và stream bị ngắt giữa chừng được hiển thị rõ ràng cho người dùng.
