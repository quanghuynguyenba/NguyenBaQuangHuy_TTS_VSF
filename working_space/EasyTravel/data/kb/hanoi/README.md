# Bộ dữ liệu Knowledge Base — Hà Nội

Thư mục này chứa dữ liệu địa điểm và thuyết minh Hà Nội cho **Easy Travel**. Toàn bộ bản ghi khởi đầu ở trạng thái `unverified` (dùng nhãn *tham khảo* cho tới khi Founder xác minh thực tế).

Danh sách kiểm tra Founder: `.agent-workspace/features/F-26-kb-import/UNVERIFIED-DATA.md`.

## Cấu trúc
- `places.json`: danh sách địa điểm (slug kebab-case duy nhất).
- `narrations.json`: danh mục bài thuyết minh liên kết `placeSlug` ↔ file `.md`.
- `narrations/<slug>.md`: nội dung thuyết minh 150–300 từ (`BR-07`), UTF-8, không front matter.

## Quy trình cập nhật
1. Chỉnh sửa `places.json`, `narrations.json`, hoặc file `.md`.
2. Kiểm tra file (không cần DB/mạng):
   ```powershell
   dotnet run --project backend/tools/KbCli -- validate data/kb/hanoi
   ```
3. Điền toạ độ còn thiếu (nếu có):
   ```powershell
   dotnet run --project backend/tools/KbCli -- geocode data/kb/hanoi
   ```
4. Xem lại `git diff`, sau đó import idempotent vào PostgreSQL:
   ```powershell
   dotnet run --project backend/tools/KbCli -- import data/kb/hanoi
   ```
5. Kiểm tra báo cáo độ phủ:
   ```powershell
   dotnet run --project backend/tools/KbCli -- stats
   ```

## Quy ước quan trọng
- **Không đổi `slug`** của bản ghi đang dùng: đổi `slug` sẽ được xem như xoá mềm bản cũ (`is_active = false`) và tạo bản mới.
- Chỉ chuyển `verification.status` sang `"verified"` khi đã kiểm chứng thực tế, kèm `verifiedAt` (`yyyy-MM-dd`) và `verifiedBy`.
- Dữ liệu chưa xác minh giờ mở cửa / giá nên để `null` kèm ghi chú rõ ràng.
