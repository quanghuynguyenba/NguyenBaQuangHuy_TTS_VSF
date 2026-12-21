# User Stories — Easy Travel

| Mục | Nội dung |
| :--- | :--- |
| **Phiên bản** | v1.0 (Phase 1 Complete) |
| **Ngày** | 2026-12-15 |
| **Format** | As a … I want … so that … |
| **Tham chiếu** | [use-cases.md](./use-cases.md) · `F-*` / `BR-*` / `NFR-*` |

> **Ghi chú ưu tiên:** `P0` = Must-have MVP · `P1` = Should-have · `P2` = Could-have

---

## Epic A — Hội thoại & ngữ cảnh

### US-01 — Chat với trợ lý AI `(P0)`
**As a** du khách (`U-01`/`U-02`),  
**I want** chat tiếng Việt với AI Agent,  
**so that** tôi mô tả nhu cầu tự nhiên và nhận phản hồi liền mạch.

**Acceptance criteria**
- [ ] Gửi được tin nhắn và nhận phản hồi trong phiên.
- [ ] Hỗ trợ streaming hoặc phản hồi từng phần khi hợp lý.
- [ ] Phiên không mất ngữ cảnh ngắn hạn trong cuộc hội thoại (`F-01`, `NFR-01`).

**UC:** `UC-01`

### US-02 — Thu thập đủ ngữ cảnh trước khi lập lịch `(P0)`
**As a** du khách,  
**I want** Agent chỉ hỏi thêm tối đa 1–2 lượt những gì còn thiếu,  
**so that** tôi có lịch nhanh mà không bị hỏi dài dòng.

**Acceptance criteria**
- [ ] Đủ 4 thông tin: điểm đến, thời lượng, ngân sách, solo/nhóm trước khi sinh lịch (`BR-01`).
- [ ] Phần còn lại dùng mặc định hợp lý và được nêu rõ giả định (`F-02`).

**UC:** `UC-02`

### US-03 — Lưu và mở lại hội thoại / lịch `(P1)`
**As a** du khách,  
**I want** xem lại hội thoại và lịch đã chốt,  
**so that** tôi tiếp tục tinh chỉnh hoặc chạy chuyến đi sau.

**Acceptance criteria**
- [ ] Lưu được phiên/lịch đã chốt và mở lại (`F-03`).

**UC:** `UC-01`, `UC-05`

---

## Epic B — Lập lịch trình trước chuyến đi

### US-04 — Nhận 1–3 phương án lịch trình `(P0)`
**As a** solo traveler hoặc người lập kế hoạch nhóm,  
**I want** AI sinh lịch theo ngày/khung giờ kèm dự trù chi phí,  
**so that** tôi chọn được phương án phù hợp gu và túi tiền trong vài phút.

**Acceptance criteria**
- [ ] Có 1–3 phương án sau khi đủ ngữ cảnh (`F-06`).
- [ ] Tổng chi phí ≤ ngân sách hoặc cảnh báo nếu sai số ≤ 10% (`BR-02`, `F-08`).
- [ ] Không xếp điểm đóng cửa; ETA hợp lý (`BR-03`, `F-07`).
- [ ] Trải nghiệm tới lịch hoàn chỉnh `< 5 phút` khi ngữ cảnh đủ (`NFR-01`).

**UC:** `UC-03`

### US-05 — Tinh chỉnh lịch bằng chat `(P0)`
**As a** du khách,  
**I want** thêm/bớt điểm, đổi giờ qua chat,  
**so that** lịch khớp sở thích thực tế của tôi/nhóm.

**Acceptance criteria**
- [ ] Thêm/bớt/đổi khung giờ được phản ánh lại lịch (`F-09`).
- [ ] Thông tin chưa chắc gắn nhãn tham khảo (`F-12`, `BR-06`).

**UC:** `UC-03`

### US-06 — Xem video short mới theo điểm `(P1)`
**As a** du khách,  
**I want** xem vài video short mới/liên quan về điểm trong lịch,  
**so that** tôi cảm nhận thực tế trước khi chốt mà không lạc trong MXH.

**Acceptance criteria**
- [ ] Tối đa 3–5 video/điểm nổi bật; có nền tảng, tiêu đề, link gốc (`F-28`, `BR-09`).
- [ ] Nhãn “nội dung MXH — mang tính tham khảo”.
- [ ] Lỗi API không chặn lập lịch (`NFR-03`).
- [ ] Phase 1 ưu tiên YouTube Shorts.

**UC:** `UC-04`

### US-07 — Chốt lịch trình chính thức `(P0)`
**As a** du khách,  
**I want** xác nhận một bản lịch chính thức và bật theo dõi chuyến đi,  
**so that** Agent đồng hành đúng kế hoạch đã chọn.

**Acceptance criteria**
- [ ] Sau xác nhận, lịch có trạng thái đang chạy (`F-10`).

**UC:** `UC-05`

### US-08 — Xuất lịch cho nhóm `(P1)`
**As a** người lập kế hoạch nhóm (`U-02`),  
**I want** sao chép lịch dạng văn bản rõ ràng,  
**so that** tôi share nhanh cho bạn bè.

**Acceptance criteria**
- [ ] Xuất/copy được nội dung lịch dễ đọc (`F-11`).

**UC:** `UC-10`

---

## Epic C — Đồng hành trong chuyến đi

### US-09 — Theo dõi tiến độ lịch `(P0)`
**As a** du khách đang đi,  
**I want** thấy chặng hiện tại/sắp tới,  
**so that** tôi biết việc tiếp theo là gì.

**Acceptance criteria**
- [ ] Hiển thị tiến độ lịch đang chạy; nhắc khung giờ cơ bản (`F-13`).

**UC:** `UC-05`

### US-10 — Báo sự cố và nhận phương án thay thế `(P0)`
**As a** solo traveler,  
**I want** báo mưa/hết tiền/đổi ý và nhận 1–3 phương án thay trong thời gian ngắn,  
**so that** tôi không bị kẹt giữa chuyến đi.

**Acceptance criteria**
- [ ] Nhận PA kèm tác động chi phí/thời gian trong mục tiêu `< 15 giây` (`F-14`, `F-15`, `NFR-01`).
- [ ] Thời tiết xấu ưu tiên điểm trong nhà; khẩn cấp chỉ đưa thông tin hỗ trợ chung (`BR-05`, `F-17`).

**UC:** `UC-06`

### US-11 — Xác nhận trước khi đổi lịch đang chạy `(P0)`
**As a** du khách,  
**I want** chỉ cập nhật lịch sau khi tôi chọn phương án,  
**so that** Agent không tự ý ghi đè kế hoạch của tôi.

**Acceptance criteria**
- [ ] Không gọi cập nhật lịch trước xác nhận (`BR-04`, `F-16`).

**UC:** `UC-06`

### US-12 — Vị trí GPS có quyền + fallback `(P0)`
**As a** du khách,  
**I want** chỉ chia sẻ GPS khi đồng ý, hoặc tự chọn vị trí,  
**so that** tôi vẫn dùng được app khi từ chối/yếu GPS.

**Acceptance criteria**
- [ ] Xin quyền rõ ràng; có nhập/chọn thủ công (`BR-08`, `F-18`, `NFR-04`).

**UC:** `UC-05`, `UC-07`

---

## Epic D — Thuyết minh tại điểm đến

### US-13 — Nghe/đọc thuyết minh ngắn `(P0)`
**As a** người thích văn hóa (`U-03`) hoặc solo (`U-01`),  
**I want** thuyết minh 150–300 từ về nơi tôi đang đứng,  
**so that** tôi hiểu điểm nhấn lịch sử/văn hóa mà không cần hướng dẫn viên.

**Acceptance criteria**
- [ ] Xác định điểm bằng GPS hoặc chọn thủ công (`F-20`).
- [ ] Nội dung đúng độ dài; ưu tiên KB đã kiểm chứng (`F-21`, `BR-06`, `BR-07`).

**UC:** `UC-07`

### US-14 — Hỏi đáp sâu tại chỗ `(P0)`
**As a** du khách tại điểm đến,  
**I want** hỏi thêm chi tiết về địa điểm,  
**so that** tôi thỏa mãn tò mò ngay tại chỗ.

**Acceptance criteria**
- [ ] Q&A giữ ngữ cảnh địa điểm hiện tại (`F-22`).

**UC:** `UC-07`

### US-15 — Thuyết minh audio `(P1)`
**As a** du khách đang đi bộ,  
**I want** nghe audio ~1–2 phút,  
**so that** tôi không phải đọc dài trên điện thoại.

**Acceptance criteria**
- [ ] TTS đọc được bài thuyết minh; có thể bất đồng bộ sau text (`F-23`, `NFR-01`).

**UC:** `UC-07`

---

## Epic E — Phản hồi & vận hành

### US-16 — Đánh giá trải nghiệm `(P1)`
**As a** du khách,  
**I want** chấm điểm hữu ích của AI sau tương tác/chuyến đi,  
**so that** sản phẩm cải thiện theo KPI hài lòng.

**Acceptance criteria**
- [ ] Rating 1–5 + ghi chú ngắn (`F-24`, `F-19`).

**UC:** `UC-08`

### US-17 — Báo địa điểm sai lệch `(P1)`
**As a** du khách,  
**I want** gắn cờ đóng cửa/sai giá/sai vị trí,  
**so that** dữ liệu được sửa kịp.

**Acceptance criteria**
- [ ] Gửi được báo cáo sai lệch (`F-25`).

**UC:** `UC-08`

### US-18 — Cập nhật Knowledge Base `(P0` ops`)`
**As a** Founder (`U-04`),  
**I want** import/cập nhật địa điểm & thuyết minh khu thí điểm một cách đơn giản,  
**so that** độ chính xác giữ `< 5%` sai lệch.

**Acceptance criteria**
- [ ] Có quy trình/cách cập nhật KB không cần admin console lớn (`F-26`, `NFR-08`).

**UC:** `UC-09`

---

## Epic F — Tài khoản nhẹ (optional)

### US-19 — Guest trước, đăng nhập sau `(P2)`
**As a** du khách mới,  
**I want** dùng ngay không bắt buộc tài khoản và đăng nhập sau để đồng bộ,  
**so that** tôi không ma sát ở lần đầu.

**Acceptance criteria**
- [ ] Guest session hoạt động; login nhẹ đồng bộ lịch sử khi bật (`F-05`) — phụ thuộc open question #2.

**UC:** `UC-01`

### US-20 — Lưu hồ sơ sở thích `(P2)`
**As a** du khách quay lại,  
**I want** hệ thống nhớ gu ăn uống/khám phá cơ bản,  
**so that** lần sau lập lịch nhanh hơn.

**Acceptance criteria**
- [ ] Lưu/đọc được sở thích cơ bản (`F-04`).

**UC:** `UC-02`, `UC-03`

---

## Ma trận Epic → Use Case

| Epic | User Stories | Use Cases |
| :--- | :--- | :--- |
| A Hội thoại | US-01–03 | UC-01, UC-02 |
| B Lập lịch | US-04–08 | UC-03, UC-04, UC-05, UC-10 |
| C Đồng hành | US-09–12 | UC-05, UC-06 |
| D Thuyết minh | US-13–15 | UC-07 |
| E Feedback/Ops | US-16–18 | UC-08, UC-09 |
| F Tài khoản | US-19–20 | UC-01–03 |
