# Use Cases — Easy Travel

| Mục | Nội dung |
| :--- | :--- |
| **Phiên bản** | v1.0 (Phase 1 Complete) |
| **Ngày** | 2026-12-15 |
| **Tham chiếu** | [SRS.md](./SRS.md) · [phan-tich-nghiep-vu-nguoi-dung-pham-vi.md](./phan-tich-nghiep-vu-nguoi-dung-pham-vi.md) |

---

## 1. Use Case Diagram

```mermaid
flowchart LR
  subgraph Actors
    U01["U-01 Solo traveler"]
    U02["U-02 Group / couple"]
    U03["U-03 Culture explorer"]
    U04["U-04 Founder / Ops"]
  end

  subgraph System["Easy Travel System"]
    UC01["UC-01 Chat với AI Agent"]
    UC02["UC-02 Thu thập nhu cầu chuyến đi"]
    UC03["UC-03 Lập & tinh chỉnh lịch trình"]
    UC04["UC-04 Xem gợi ý video short"]
    UC05["UC-05 Chốt lịch & theo dõi chuyến đi"]
    UC06["UC-06 Báo sự cố / đổi lịch"]
    UC07["UC-07 Thuyết minh tại điểm đến"]
    UC08["UC-08 Đánh giá & báo sai lệch"]
    UC09["UC-09 Quản lý KB tối giản"]
    UC10["UC-10 Xuất lịch trình văn bản"]
  end

  subgraph External["External Systems"]
    LLM["LLM"]
    KB["Knowledge Base / Vector DB"]
    Maps["Maps / Places API"]
    Weather["Weather API"]
    YT["YouTube Data API"]
    TTS["TTS Provider"]
  end

  U01 --> UC01
  U01 --> UC02
  U01 --> UC03
  U01 --> UC04
  U01 --> UC05
  U01 --> UC06
  U01 --> UC07
  U01 --> UC08

  U02 --> UC01
  U02 --> UC03
  U02 --> UC04
  U02 --> UC05
  U02 --> UC06
  U02 --> UC10
  U02 --> UC08

  U03 --> UC01
  U03 --> UC07
  U03 --> UC03
  U03 --> UC04

  U04 --> UC09
  U04 --> UC08

  UC01 -.-> LLM
  UC03 -.-> Maps
  UC03 -.-> KB
  UC03 -.-> LLM
  UC04 -.-> YT
  UC06 -.-> Weather
  UC06 -.-> Maps
  UC06 -.-> LLM
  UC07 -.-> KB
  UC07 -.-> TTS
  UC07 -.-> LLM
```

---

## 2. Danh sách Use Case

| Mã | Tên | Actor chính | QT / BV | F liên quan | Ưu tiên |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `UC-01` | Chat với AI Agent | U-01, U-02, U-03 | BV-02 | F-01, F-03 | Must |
| `UC-02` | Thu thập nhu cầu chuyến đi | U-01, U-02 | QT1, BV-01 | F-02 | Must |
| `UC-03` | Lập & tinh chỉnh lịch trình | U-01, U-02, U-03 | QT1, BV-03–05 | F-06–F-09, F-12 | Must |
| `UC-04` | Xem gợi ý video short | U-01, U-02, U-03 | QT1, BV-06 | F-28, F-29 | Should |
| `UC-05` | Chốt lịch & theo dõi chuyến đi | U-01, U-02 | QT1–2, BV-11 | F-10, F-13, F-18 | Must |
| `UC-06` | Báo sự cố / đổi lịch có xác nhận | U-01, U-02 | QT2, BV-07–09 | F-14–F-17 | Must |
| `UC-07` | Thuyết minh tại điểm đến | U-01, U-03 | QT3, BV-10 | F-20–F-23 | Must (TTS Should) |
| `UC-08` | Đánh giá & báo sai lệch | U-01–U-04 | BV-11 | F-19, F-24, F-25 | Should |
| `UC-09` | Quản lý KB tối giản | U-04 | — | F-26, F-27 | Must (ops) |
| `UC-10` | Xuất lịch trình văn bản | U-02 | BV-04 | F-11 | Should |

---

## 3. Mô tả Use Case chính

### UC-01 — Chat với AI Agent
- **Tác nhân kích hoạt:** Người dùng mở app và gửi tin nhắn.
- **Luồng chính:** Hệ thống duy trì phiên → Agent hiểu intent → trả lời (stream) → (optional) lưu lịch sử.
- **Ngoại lệ:** LLM timeout → thông báo lỗi thân thiện, giữ phiên.

### UC-02 — Thu thập nhu cầu chuyến đi
- **Tiền điều kiện:** Đang ở UC-01, intent lập lịch.
- **Luồng chính:** Agent kiểm tra đủ 4 slot (điểm đến, thời lượng, ngân sách, solo/nhóm) → hỏi gộp tối đa 1–2 lượt → nêu giả định nếu dùng mặc định (`BR-01`).
- **Đầu ra:** Ngữ cảnh đủ để gọi UC-03.

### UC-03 — Lập & tinh chỉnh lịch trình
- **Luồng chính:** Agent gọi tools Places/ETA/KB → sinh 1–3 phương án + dự trù chi phí → kiểm tra ngân sách/khả thi (`BR-02`, `BR-03`) → user chat chỉnh → cập nhật phương án.
- **Đầu ra:** Phương án ứng viên (chưa chốt).

### UC-04 — Xem gợi ý video short
- **Luồng chính:** Với điểm nổi bật, gọi `search_short_videos` → hiển thị 3–5 mục (metadata + deep-link) + nhãn tham khảo (`BR-09`).
- **Ngoại lệ:** API lỗi / không có video → ẩn khối, không chặn UC-03.

### UC-05 — Chốt lịch & theo dõi chuyến đi
- **Luồng chính:** User xác nhận chốt → lưu trạng thái “đang chạy” → hiển thị tiến độ / nhắc khung giờ cơ bản → GPS chỉ khi được cấp quyền, không thì nhập thủ công (`BR-08`).

### UC-06 — Báo sự cố / đổi lịch có xác nhận
- **Tác nhân kích hoạt:** User báo mưa / hết tiền / đổi ý / mệt… hoặc hệ thống có tín hiệu thời tiết.
- **Luồng chính:** Thu thập ngữ cảnh hiện tại → đề xuất 1–3 PA trong `< 15 giây` → user chọn → mới `update_itinerary` (`BR-04`, `BR-05`).
- **Ngoại lệ khẩn cấp:** Ưu tiên thông tin liên hệ hỗ trợ; không tư vấn y tế/pháp lý.

### UC-07 — Thuyết minh tại điểm đến
- **Luồng chính:** Xác định điểm (GPS/thủ công) → `retrieve_narration` (150–300 từ) → optional TTS → Q&A sâu (`BR-06`, `BR-07`).

### UC-08 — Đánh giá & báo sai lệch
- **Luồng chính:** Sau tương tác/chuyến đi: rating 1–5; gắn cờ đóng cửa/sai giá/sai vị trí phục vụ U-04.

### UC-09 — Quản lý KB tối giản
- **Actor:** U-04.
- **Luồng chính:** Import/cập nhật địa điểm & thuyết minh khu thí điểm; xem log Agent cơ bản.

### UC-10 — Xuất lịch trình văn bản
- **Actor:** U-02 (người lập kế hoạch nhóm).
- **Luồng chính:** Sao chép/xuất lịch đã có dạng văn bản rõ ràng để share chat nhóm.

---

## 4. Quan hệ Include / Extend (tóm tắt)

| Quan hệ | Mô tả |
| :--- | :--- |
| UC-03 **include** UC-02 | Lập lịch cần ngữ cảnh tối thiểu |
| UC-03 **extend** UC-04 | Video short kèm sau khi có phương án |
| UC-05 **extend** UC-06 | Trong lúc theo dõi có thể phát sinh đổi lịch |
| UC-05 **extend** UC-07 | Trong chuyến đi có thể mở thuyết minh |
| UC-03 / UC-05 **extend** UC-10 | Có thể xuất lịch sau khi có bản rõ ràng |
