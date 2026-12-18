# Bài học: Autonomy at Work (Tính tự chủ trong công việc)

> **Tư duy cốt lõi:** *Tự chủ (Autonomy) **không phải** là im lặng tự làm một mình đến khi bế tắc, mà là **chủ động làm chủ kết quả (Ownership)**, tự tìm cách giải quyết trước khi nhờ hỗ trợ, và **giao tiếp đúng lúc** với team/mentor.*

---

## 1. Autonomy at Work là gì?

Trong môi trường kỹ thuật và làm việc nhóm, **Autonomy** là khả năng:
- Hiểu rõ **mục tiêu cuối cùng** của công việc được giao (không chỉ làm máy móc từng dòng hướng dẫn).
- Tự lập kế hoạch, chia nhỏ đầu việc, tự tìm tài liệu/giải pháp khi gặp vấn đề mới.
- Biết **khi nào nên tự mày mò**, **khi nào cần hỏi** để không làm chậm tiến độ chung.
- Chịu trách nhiệm từ lúc nhận việc cho đến khi kết quả chạy ổn định thực tế.

### Phân biệt: Thụ động vs. Tự chủ đúng cách vs. Tự cô lập

| Biểu hiện | Quá thụ động (Dependent) | Tự chủ đúng cách (Autonomous) | Tự cô lập (Working in Silo) |
| :--- | :--- | :--- | :--- |
| **Khi nhận task** | Chờ chỉ từng bước mới làm | Hỏi rõ tiêu chí hoàn thành (DoD), tự lên plan thực hiện | Tự làm theo ý mình mà không xác nhận yêu cầu |
| **Khi gặp lỗi / kẹt** | Gặp lỗi là hỏi ngay lập tức, chưa tự đọc log/Google | Tự thử 2–3 hướng trong 15–30 phút; nếu vẫn kẹt thì hỏi kèm bối cảnh & đề xuất | Cố tự giải quyết 1–2 ngày không báo ai, làm trễ deadline cả team |
| **Báo cáo tiến độ** | Đợi mentor/lead hỏi mới trả lời | Chủ động cập nhật tiến độ, báo sớm ngay khi thấy rủi ro | Im lặng hoàn toàn cho đến ngày demo |

---

## 2. 4 Trụ cột của Autonomy at Work

### 2.1. Ownership Mindset (Tư duy làm chủ)
- **Làm chủ Outcome (kết quả), không chỉ Output (đầu việc):** Đừng nghĩ *"Mình code xong rồi là hết việc"*, hãy nghĩ *"Tính năng này đã chạy đúng, dễ bảo trì, test kỹ và sẵn sàng cho người dùng chưa?"*.
- Chủ động kiểm tra lại sản phẩm của mình (self-review) trước khi bàn giao hoặc gửi Pull Request.

### 2.2. Proactive Problem-Solving (Chủ động tự gỡ vướng)
Áp dụng **Quy tắc 15–30 phút & Công thức 4 bước khi hỏi**:
1. Tự đọc thông báo lỗi (stack trace), log, tài liệu chính thức hoặc thử 1–2 giải pháp trong khoảng 15–30 phút.
2. Nếu vẫn chưa ra, hãy chuẩn bị đủ **4 ý** trước khi nhắn hỏi mentor/đồng nghiệp:
   - **(1) Mục tiêu:** Mình đang cố gắng làm gì?
   - **(2) Đã thử:** Mình đã thử những cách nào và kết quả ra sao?
   - **(3) Điểm kẹt:** Lỗi cụ thể / đoạn code / giả thuyết hiện tại đang vướng ở đâu?
   - **(4) Đề xuất:** Mình đang nghiêng về hướng A hay B, nhờ anh/chị xác nhận giúp?

> *Ví dụ hỏi thông minh:*  
> *"Em đang làm luồng stream chat từ Python Agent qua .NET API. Em đã thử dùng `IAsyncEnumerable` và tắt buffering ở Nginx nhưng client Vue vẫn nhận cục data một lần khi kết thúc. Em nghi do middleware gzip của .NET đang buffer response. Em định tắt compression cho endpoint `/chat/stream` — anh/chị thấy hướng này ổn không ạ?"*

### 2.3. Clear & Early Communication (Giao tiếp sớm & rõ ràng)
- **Báo blocker sớm:** Nếu ước lượng một task mất 4 tiếng nhưng đến tiếng thứ 2 thấy có nguy cơ kéo dài thành 2 ngày, hãy báo ngay lúc đó — **không đợi đến hạn chót mới báo**.
- **Xác nhận lại khi mơ hồ:** Nếu yêu cầu chưa rõ, hãy tóm tắt lại theo cách hiểu của bạn (*"Theo em hiểu thì..."*) để chốt nhanh trước khi tốn công làm sai hướng.

### 2.4. Time & Priority Management (Quản lý thời gian & độ ưu tiên)
- Phân biệt việc **Quan trọng** và **Khẩn cấp**: Tập trung giải quyết việc cốt lõi tạo ra giá trị trước (ví dụ: luồng chạy chính) thay vì sa đà tối ưu tiểu tiết chưa cần thiết.
- Dùng **Top-Down** chia task lớn thành các phần nhỏ hoàn thành được trong 1–2 giờ để luôn giữ nhịp độ và dễ theo dõi tiến độ.

---

## 3. Liên hệ thực tế: Áp dụng cho TTS & Dự án **ĐiThôi**

1. **Trong vai trò Thực tập sinh (TTS) tại team:**
   - **Nhận bài học / task:** Chủ động ghi chép, hệ thống hóa bằng Mindmap/Markdown như hôm nay thay vì chỉ đọc lướt.
   - **Trước khi gửi code / tài liệu:** Tự rà soát theo checklist (Clean Code, đặt tên rõ ràng, kiểm tra edge case) để mentor tập trung góp ý về kiến trúc/tư duy thay vì phải sửa các lỗi vặt.
   - **Xin feedback chủ động:** Sau mỗi task, chủ động hỏi *"Phần này em có thể làm tốt hơn ở điểm nào?"* và ghi chú lại để không lặp lại lỗi cũ.

2. **Trong dự án ĐiThôi (`working_space/DiThoi`):**
   - Vì ĐiThôi đang phát triển theo mô hình gọn nhẹ (**1 Developer** — Modular Monolith `.NET` + `Vue` + `Python Agent`), **tính tự chủ là yếu tố sống còn**: không có ai đứng sau nhắc từng dòng code.
   - Tự giữ kỷ luật bằng tài liệu bạn đã xây hôm nay:
     - Dùng **Vertical Slice** để đảm bảo luôn có tiến độ chạy thật thay vì kẹt ở lý thuyết.
     - Tự rà [code-quality-checklist.md](../../working_space/DiThoi/docs/code-quality-checklist.md) trước mỗi commit để giữ ranh giới 5 module sạch sẽ và không bỏ sót fallback khi External API/LLM lỗi.

---

## 4. Bài tập thực hành: 3 Thói quen áp dụng từ ngày mai

- [ ] **Thói quen 1 (Khi bắt đầu ngày/task):** Dành 5 phút phác thảo Top-Down (3–5 ý chính + tiêu chí hoàn thành) trước khi nhảy vào code hay tìm hiểu chi tiết.
- [ ] **Thói quen 2 (Khi gặp lỗi/khó khăn):** Tự debug ít nhất 15–20 phút và soạn đủ **4 ý** *(Mục tiêu – Đã thử – Điểm kẹt – Đề xuất)* trước khi hỏi mentor/team.
- [ ] **Thói quen 3 (Khi kết thúc task / cuối ngày):** Tự kiểm tra lại kết quả (self-review) và chủ động cập nhật ngắn gọn tiến độ + điểm cần hỗ trợ (nếu có) cho mentor/team.
