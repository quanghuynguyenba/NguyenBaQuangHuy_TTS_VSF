# Kế hoạch học tập Ngày 01 — 18/12/2026 (`tts.vsf-day01-181226`)

> **Mục tiêu:** Xây dựng nền tảng vững chắc về tư duy có cấu trúc (Top-down + Xmind), phân tích sản phẩm, kiến thức kỹ thuật cốt lõi (Clean Code, SOLID, Design Patterns) và tư duy chủ động trong công việc (Autonomy at Work).

---

## Tổng quan lịch trình (Chiều – Tối)

| Khung giờ | Thời lượng | Chủ đề | Kết quả đầu ra (Deliverable) |
| :--- | :--- | :--- | :--- |
| **13:30 – 14:15** | 45 phút | 1. Tư duy Top-Down & Mindmap (Xmind) | Bộ khung / template Xmind |
| **14:15 – 15:15** | 60 phút | 2. Nghiên cứu một sản phẩm (Product Research) | Mindmap phân tích sản phẩm trên 1 trang |
| **15:15 – 15:30** | 15 phút | *Nghỉ giải lao* | — |
| **15:30 – 16:30** | 60 phút | 3. Clean Code & Code Quality | Checklist Clean Code + ghi chú refactor |
| **16:30 – 17:45** | 75 phút | 4. Nguyên lý SOLID & 10 Design Patterns | Tóm tắt Pattern + sơ đồ Xmind |
| **17:45 – 18:15** | 30 phút | 5. Autonomy at Work (Tính tự chủ trong công việc) | Các nguyên tắc hành động cá nhân |
| **Buổi tối (Tùy chọn)** | 30 phút | Tổng kết & Chiêm nghiệm cuối ngày | Hoàn thành checklist & đúc kết bài học |

---

## Kế hoạch chi tiết từng bài học

### 1. Tư duy Top-Down dùng Mindmap (Công cụ Xmind)
- **Mục tiêu:** Hiểu cách chia nhỏ vấn đề phức tạp từ bức tranh tổng thể xuống các chi tiết có thể thực thi được bằng Xmind.
- **Khái niệm trọng tâm:**
  - Tư duy Top-down so với Bottom-up (bắt đầu từ mục tiêu/vấn đề cốt lõi → các nhánh lớn → nhánh con → đầu việc cụ thể).
  - Nguyên lý MECE (*Mutually Exclusive, Collectively Exhaustive* — Không trùng lặp, Không bỏ sót) để tổ chức các nhánh mạch lạc.
  - Các tính năng cơ bản của Xmind: Central Topic (Chủ đề trung tâm), Main Topics (Nhánh chính), Subtopics (Nhánh con), Relationships (Liên kết), Callouts (Ghi chú nổi), Markers/Tags và phím tắt (`Tab` để tạo nhánh con, `Enter` để tạo nhánh ngang hàng).
- **Bài tập thực hành:**
  - [x] Cài đặt/mở Xmind và tạo một mindmap mới cho kế hoạch học hôm nay hoặc một dự án mẫu.
  - [x] Luyện tập phân rã ít nhất 3 cấp độ bằng phím tắt `Tab` / `Enter`.

---

### 2. Nghiên cứu một sản phẩm (Product Research)
- **Mục tiêu:** Áp dụng tư duy Top-Down + Xmind để phân tích một sản phẩm thực tế một cách có hệ thống.
- **Khái niệm trọng tâm (Khung phân tích sản phẩm):**
  - **Vấn đề & Người dùng mục tiêu (Problem & Target Users):** Ai là người dùng? Sản phẩm giải quyết nỗi đau (pain point) nào?
  - **Giá trị cốt lõi (Core Value Proposition):** Tại sao người dùng chọn sản phẩm này thay vì các giải pháp thay thế?
  - **Tính năng chính & Luồng người dùng (Key Features & User Flows):** Các luồng chính (onboarding, vòng lặp cốt lõi, giữ chân người dùng).
  - **Mô hình kinh doanh (Business Model):** Sản phẩm kiếm tiền bằng cách nào? (Freemium, thuê bao định kỳ, sàn giao dịch, v.v.)
  - **Công nghệ & Kiến trúc (Tổng quan):** Nền tảng (web/mobile), các tích hợp chính, điểm mạnh về khả năng mở rộng/UX.
  - **Điểm mạnh, Điểm yếu & Cơ hội (Strengths, Weaknesses & Opportunities):** Có thể cải thiện điều gì?
- **Bài tập thực hành:**
  - [ ] Chọn 1 sản phẩm (ví dụ: Notion, Grab, Spotify, hoặc một sản phẩm liên quan đến team của bạn).
  - [ ] Xây dựng một **Xmind theo hướng Top-Down** bao phủ 6 nhánh nêu trên.
  - [ ] Tóm tắt 3 điểm đúc kết quan trọng nhất bằng gạch đầu dòng.

---

### 3. Clean Code & Code Quality
- **Mục tiêu:** Nắm vững các nguyên tắc và thói quen giúp code dễ đọc, dễ bảo trì và dễ review.
- **Khái niệm trọng tâm:**
  - **Đặt tên có ý nghĩa (Meaningful Naming):** Tên biến, hàm, class thể hiện rõ mục đích sử dụng.
  - **Hàm (Functions):** Nhỏ gọn, đơn nhiệm (single-responsibility), ít lồng nhau (shallow nesting), dùng early return, hạn chế số lượng tham số.
  - **Comment & Định dạng (Formatting):** Giải thích *tại sao* (why), không giải thích *làm gì* (what); giữ style nhất quán.
  - **DRY, KISS & YAGNI:** Tránh lặp lại code nhưng không thiết kế quá phức tạp (over-engineering).
  - **Xử lý lỗi & Code Smells:** Hàm quá dài, god class, magic number, chuỗi `if/else` lồng sâu.
- **Bài tập thực hành:**
  - [ ] Xem lại một đoạn code có sẵn (hoặc một đoạn code nhỏ) và chỉ ra ít nhất 3 code smells.
  - [ ] Viết một **Clean Code Checklist** cá nhân (5–7 quy tắc cần kiểm tra trước mỗi lần commit).

---

### 4. Nguyên lý SOLID & 10 Design Patterns
- **Mục tiêu:** Hiểu các nguyên lý thiết kế hướng đối tượng và nhận biết khi nào nên áp dụng các design pattern phổ biến.
- **Phần A — Nguyên lý SOLID (25 phút):**
  - **S** — Single Responsibility Principle (SRP - Nguyên lý đơn nhiệm)
  - **O** — Open/Closed Principle (OCP - Nguyên lý đóng/mở)
  - **L** — Liskov Substitution Principle (LSP - Nguyên lý thay thế Liskov)
  - **I** — Interface Segregation Principle (ISP - Nguyên lý phân tách interface)
  - **D** — Dependency Inversion Principle (DIP - Nguyên lý đảo ngược phụ thuộc)
- **Phần B — 10 Design Patterns thiết yếu (50 phút):**
  - *Nhóm Khởi tạo - Creational (3):* **Singleton**, **Factory Method**, **Builder**
  - *Nhóm Cấu trúc - Structural (3):* **Adapter**, **Decorator**, **Facade**
  - *Nhóm Hành vi - Behavioral (4):* **Strategy**, **Observer**, **Command**, **State** (hoặc **Template Method**)
- **Bài tập thực hành:**
  - [ ] Tạo một sơ đồ Xmind tóm tắt SOLID + 10 pattern được phân nhóm theo Creational / Structural / Behavioral.
  - [ ] Với mỗi pattern, ghi lại **1 câu mô tả vấn đề nó giải quyết** + **1 ví dụ thực tế**.

---

### 5. Autonomy at Work (Tính tự chủ trong công việc)
- **Mục tiêu:** Rèn luyện tinh thần làm chủ (ownership), giao tiếp rõ ràng và thói quen tự giải quyết vấn đề khi làm việc nhóm.
- **Khái niệm trọng tâm:**
  - **Tư duy làm chủ (Ownership Mindset):** Chịu trách nhiệm cho kết quả cuối cùng, không chỉ làm cho xong đầu việc được giao.
  - **Chủ động giải quyết vấn đề:** Trước khi nhờ hỗ trợ, hãy chuẩn bị sẵn: *(1) Mình đang cố gắng làm gì, (2) Đã thử những cách nào, (3) Đang bị kẹt ở đâu, (4) Các phương án đề xuất*.
  - **Quản lý thời gian & Độ ưu tiên:** Phân biệt việc khẩn cấp và việc quan trọng; báo cáo sớm khi gặp trở ngại (blocker).
  - **Phản hồi & Học hỏi liên tục:** Chủ động xin feedback, ghi chép lại bài học và theo dõi đến cùng.
- **Bài tập thực hành:**
  - [ ] Viết ra 3 thói quen cụ thể bạn sẽ áp dụng ngay từ ngày mai (ví dụ: cách báo cáo tiến độ, cách đặt câu hỏi, cách tự gỡ vướng).

---

## Checklist cuối ngày
- [ ] Đã tạo Xmind cho bài **Nghiên cứu sản phẩm**
- [ ] Đã tạo Xmind / ghi chú cho **SOLID & 10 Design Patterns**
- [ ] Đã soạn xong **Clean Code Checklist** cá nhân
- [ ] Đã xác định **3 thói quen Autonomy at Work**
- [ ] Đã ghi lại các câu hỏi mở để trao đổi với mentor/team vào ngày mai


## Mindmap Link:
https://app.xmind.com/share/NlkZxJGX?xid=SCGuF6I9