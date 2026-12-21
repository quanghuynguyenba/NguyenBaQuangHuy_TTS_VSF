# Business Requirement Document (BRD) — Easy Travel

| Mục | Nội dung |
| :--- | :--- |
| **Dự án** | Easy Travel |
| **Phiên bản** | v1.0 (Phase 1 Complete) |
| **Ngày** | 2026-12-15 |
| **Tác giả** | Nguyễn Bá Quang Huy / Founder, Developer |
| **Nguồn chi tiết** | [phan-tich-nghiep-vu-nguoi-dung-pham-vi.md](./phan-tich-nghiep-vu-nguoi-dung-pham-vi.md) |

---

## 1. Tóm tắt điều hành

`Easy Travel` là trợ lý AI du lịch (tiếng Việt) giúp người dùng **lập lịch trình cá nhân hóa nhanh**, **đồng hành xử lý phát sinh khi đang đi**, và **thuyết minh tại điểm đến**. MVP không phải sàn đặt chỗ/thanh toán; tập trung vài địa phương thí điểm tại Việt Nam.

## 2. Vấn đề nghiệp vụ

- Lập lịch trình trước chuyến đi tốn thời gian, thông tin phân tán trên review/MXH.
- Trong chuyến đi thiếu người tư vấn khi mưa, hết tiền, đổi ý (đặc biệt solo).
- Tại di tích/danh lam thiếu thuyết minh ngắn, đáng tin.
- Người dùng lạc trong “biển thông tin” social, khó chọn điểm chất lượng.

Chi tiết: §2.1 tài liệu phân tích.

## 3. Mục tiêu & KPI

| Mục tiêu | KPI chính |
| :--- | :--- |
| Lập lịch cá nhân hóa nhanh | Có lịch hoàn chỉnh `< 5 phút` sau khi đủ ngữ cảnh |
| Đồng hành xử lý phát sinh | Phương án thay thế `< 15 giây`; ≥ 70% chọn theo PA mới |
| Thông tin đáng tin | Sai lệch địa điểm `< 5%` khu thí điểm |
| Hài lòng & dùng khi đang đi | Rating ≥ 4.0/5; ≥ 30% mở app trong chuyến đi |
| Chấp nhận lịch AI | ≥ 65% lưu/chốt lịch trình gợi ý |

## 4. Người dùng mục tiêu

| Mã | Nhóm | Ưu tiên |
| :--- | :--- | :--- |
| `U-01` | Solo traveler | Primary |
| `U-02` | Nhóm bạn / cặp đôi | Primary |
| `U-03` | Khám phá văn hóa / lịch sử | Secondary |
| `U-04` | Founder / vận hành nội dung | Secondary (nội bộ) |

Chi tiết persona & journey: §3 tài liệu phân tích.

## 5. Nghiệp vụ chính

Catalog `BV-01`–`BV-11` (thu thập nhu cầu, hỏi đáp/đề xuất địa điểm, lập lịch, chi phí, video short, thời tiết, ETA, xử lý phát sinh, thuyết minh, theo dõi/tóm tắt).

Ba quy trình cốt lõi:

1. **QT1** — Trước chuyến đi: nhu cầu → phương án + video tham khảo → tinh chỉnh → chốt.
2. **QT2** — Trong chuyến đi: theo dõi → sự cố → phương án thay thế → xác nhận cập nhật.
3. **QT3** — Tại điểm đến: xác định điểm → thuyết minh → hỏi đáp.

## 6. Quy tắc nghiệp vụ then chốt

`BR-01`–`BR-09`: ngữ cảnh tối thiểu, ngân sách, khả thi thời gian, không tự ghi đè lịch, ưu tiên thời tiết/an toàn, minh bạch độ tin cậy, thuyết minh ngắn, GPS opt-in + fallback, video short chọn lọc (không feed vô hạn).

## 7. Phạm vi sản phẩm

**In-scope (MVP):** chat Agent, lập/tinh chỉnh/chốt lịch, đồng hành phát sinh, thuyết minh, gợi ý video short (YouTube ưu tiên), feedback, KB thủ công.

**Out-of-scope:** thanh toán, OTA booking, collab realtime, đa ngôn ngữ/quốc gia, offline, admin RBAC đầy đủ, scrape MXH, tư vấn y tế/pháp lý.

Chi tiết: §4.1–4.2 tài liệu phân tích · [SRS.md](./SRS.md).

## 8. Giả định & ràng buộc

- Người dùng có smartphone + Internet khi đi.
- Độ phủ dữ liệu đủ tại khu thí điểm VN.
- Ngân sách API (LLM, Maps, YouTube…) có hạn → cache & giới hạn tool calls.
- 1 Founder/Developer → kiến trúc tinh gọn.

## 9. Rủi ro nghiệp vụ (sơ bộ)

| Rủi ro | Ảnh hưởng | Hướng giảm |
| :--- | :--- | :--- |
| Dữ liệu giờ/giá lệch thực tế | Sai lịch, mất tin tưởng | BR-06, KPI `< 5%`, cờ báo sai (`F-25`) |
| Quota/API MXH hạn chế | Thiếu video gợi ý | Best-effort; YouTube trước; không chặn lập lịch |
| Chi phí LLM cao | Không bền vững MVP | Cache, prompt gọn, giới hạn tools (`NFR-07`) |
| Open questions chưa chốt | Scope/API trôi | Theo dõi §5 tài liệu phân tích |

## 10. Tài liệu liên quan

- [SRS.md](./SRS.md)
- [user-stories.md](./user-stories.md)
- [use-cases.md](./use-cases.md)
- [phan-tich-nghiep-vu-nguoi-dung-pham-vi.md](./phan-tich-nghiep-vu-nguoi-dung-pham-vi.md)
- [Architecture (ADR-001 Modular monolith)](../architecture.md) — đầu vào Phase 2
