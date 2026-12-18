# Kế hoạch học tập Ngày 01 — 18/12/2026 (`tts.vsf-day01-181226`)

> **Mục tiêu:** Xây dựng nền tảng vững chắc về tư duy có cấu trúc (Top-down + Xmind), phân tích sản phẩm, kiến thức kỹ thuật cốt lõi (Clean Code, SOLID, Design Patterns) và tư duy chủ động trong công việc (Autonomy at Work).

---

## Tổng quan lịch trình & Tài liệu từng mục

| Khung giờ | Thời lượng | Chủ đề | Trạng thái | Tài liệu / Đầu ra |
| :--- | :--- | :--- | :--- | :--- |
| **13:30 – 14:15** | 45 phút | 1. Tư duy Top-Down & Mindmap (Xmind) | ✅ Hoàn thành | [top-down-approach-using-Mindmap.md](./sections/top-down-approach-using-Mindmap.md) · [Mindmap PNG](./images/software-testing-mind-map.png) |
| **14:15 – 15:15** | 60 phút | 2. Nghiên cứu một sản phẩm (Product Research) | ✅ Đã viết docs *(chưa vẽ Mindmap)* | [requirement_analysis](../../working_space/DiThoi/docs/requirement_analysis/README.md) · [architecture.md](../../working_space/DiThoi/docs/architecture.md) |
| **15:15 – 15:30** | 15 phút | *Nghỉ giải lao* | — | — |
| **15:30 – 16:30** | 60 phút | 3. Clean Code & Code Quality | ✅ Hoàn thành | [clean-code-code-quality.md](./sections/clean-code-code-quality.md) · [Checklist ĐiThôi](../../working_space/DiThoi/docs/code-quality-checklist.md) |
| **16:30 – 17:45** | 75 phút | 4. Nguyên lý SOLID & 10 Design Patterns | ✅ Hoàn thành | [solid-principles.md](./sections/solid-principles.md) · [design-pattern.md](./sections/design-pattern.md) |
| **17:45 – 18:15** | 30 phút | 5. Autonomy at Work (Tính tự chủ trong công việc) | ✅ Hoàn thành | [autonomy-at-work.md](./sections/autonomy-at-work.md) |
| **Buổi tối (Tùy chọn)** | 30 phút | Tổng kết & Chiêm nghiệm cuối ngày | ⏳ Đang cập nhật | Hoàn thành checklist & đúc kết bài học |

---

## Kế hoạch chi tiết từng bài học

### 1. Tư duy Top-Down dùng Mindmap (Công cụ Xmind)
> **Ghi chú chi tiết:** [top-down-approach-using-Mindmap.md](./sections/top-down-approach-using-Mindmap.md)

- **Mục tiêu:** Hiểu cách chia nhỏ vấn đề phức tạp từ bức tranh tổng thể xuống các chi tiết có thể thực thi được bằng Xmind.
- **Khái niệm trọng tâm:**
  - Tư duy Top-down so với Bottom-up (bắt đầu từ mục tiêu/vấn đề cốt lõi → các nhánh lớn → nhánh con → đầu việc cụ thể) và cách kết hợp Hybrid (áp dụng cho dự án **ĐiThôi**).
  - Nguyên lý MECE (*Mutually Exclusive, Collectively Exhaustive* — Không trùng lặp, Không bỏ sót) để tổ chức các nhánh mạch lạc.
  - Các tính năng cơ bản của Xmind: Central Topic, Main Topics, Subtopics, Relationships, Callouts, Markers/Tags và phím tắt (`Tab`, `Enter`).
- **Bài tập thực hành:**
  - [x] Cài đặt/mở Xmind và tạo một mindmap mới cho kế hoạch học hôm nay hoặc một dự án mẫu.
  - [x] Luyện tập phân rã ít nhất 3 cấp độ bằng phím tắt `Tab` / `Enter` ([software-testing-mind-map.png](./images/software-testing-mind-map.png)).

---

### 2. Nghiên cứu một sản phẩm (Product Research)
> **Tài liệu đã viết (Dự án ĐiThôi):** [README.md](../../working_space/DiThoi/docs/requirement_analysis/README.md) · [BRD.md](../../working_space/DiThoi/docs/requirement_analysis/BRD.md) · [SRS.md](../../working_space/DiThoi/docs/requirement_analysis/SRS.md) · [architecture.md](../../working_space/DiThoi/docs/architecture.md)

- **Mục tiêu:** Áp dụng tư duy Top-Down để phân tích một sản phẩm thực tế một cách có hệ thống.
- **Khái niệm trọng tâm (Khung phân tích sản phẩm):**
  - **Vấn đề & Người dùng mục tiêu (Problem & Target Users):** Ai là người dùng? Sản phẩm giải quyết nỗi đau (pain point) nào?
  - **Giá trị cốt lõi (Core Value Proposition):** Tại sao người dùng chọn sản phẩm này thay vì các giải pháp thay thế?
  - **Tính năng chính & Luồng người dùng (Key Features & User Flows):** Các luồng chính (onboarding, vòng lặp cốt lõi, giữ chân người dùng).
  - **Mô hình kinh doanh (Business Model):** Sản phẩm kiếm tiền bằng cách nào? (Freemium, thuê bao định kỳ, sàn giao dịch, v.v.)
  - **Công nghệ & Kiến trúc (Tổng quan):** Nền tảng (web/mobile), các tích hợp chính, điểm mạnh về khả năng mở rộng/UX.
  - **Điểm mạnh, Điểm yếu & Cơ hội (Strengths, Weaknesses & Opportunities):** Có thể cải thiện điều gì?
- **Trạng thái thực hiện:**
  - [x] Đã phân tích và viết bộ docs đầy đủ cho sản phẩm **ĐiThôi** (`BRD`, `SRS`, `use-cases`, `user-stories`, `architecture`).
  - [ ] *(Tùy chọn sau này)* Vẽ Xmind tóm tắt sản phẩm trên 1 trang nếu cần trình bày trực quan.

---

### 3. Clean Code & Code Quality
> **Ghi chú chi tiết:** [clean-code-code-quality.md](./sections/clean-code-code-quality.md) · **Checklist dự án:** [code-quality-checklist.md](../../working_space/DiThoi/docs/code-quality-checklist.md)

- **Mục tiêu:** Nắm vững các nguyên tắc và thói quen giúp code dễ đọc, dễ bảo trì và dễ review.
- **Khái niệm trọng tâm:**
  - **Đặt tên có ý nghĩa (Meaningful Naming):** Tên biến, hàm, class thể hiện rõ mục đích sử dụng.
  - **Hàm (Functions):** Nhỏ gọn, đơn nhiệm (SRP), ít lồng nhau (Early Return / Guard Clauses), hạn chế số lượng tham số.
  - **Comment & Định dạng (Formatting):** Giải thích *tại sao* (why), không giải thích *làm gì* (what); không nuốt lỗi im lặng.
  - **DRY, KISS & YAGNI:** Tránh lặp lại code nhưng không thiết kế quá phức tạp (over-engineering).
  - **Code Quality & Static Analysis:** SonarQube, Roslyn, StyleCop, Ruff/Mypy, ESLint/Prettier và mối liên hệ với Testing.
- **Bài tập thực hành:**
  - [x] Nhận diện các Code Smells phổ biến và cách refactor.
  - [x] Viết **Clean Code Checklist** áp dụng thực tế trước khi commit cho dự án **ĐiThôi** ([code-quality-checklist.md](../../working_space/DiThoi/docs/code-quality-checklist.md)).

---

### 4. Nguyên lý SOLID & 10 Design Patterns
> **Ghi chú chi tiết:** [solid-principles.md](./sections/solid-principles.md) · [design-pattern.md](./sections/design-pattern.md)

- **Mục tiêu:** Hiểu các nguyên lý thiết kế hướng đối tượng và nhận biết khi nào nên (và không nên) áp dụng các design pattern phổ biến.
- **Phần A — Nguyên lý SOLID:**
  - **S** — Single Responsibility Principle (SRP - Nguyên lý đơn nhiệm)
  - **O** — Open/Closed Principle (OCP - Nguyên lý đóng/mở)
  - **L** — Liskov Substitution Principle (LSP - Nguyên lý thay thế Liskov)
  - **I** — Interface Segregation Principle (ISP - Nguyên lý phân tách interface)
  - **D** — Dependency Inversion Principle (DIP - Nguyên lý đảo ngược phụ thuộc)
- **Phần B — 10 Design Patterns thiết yếu:**
  - *Nhóm Khởi tạo - Creational (3):* **Singleton**, **Factory Method**, **Builder**
  - *Nhóm Cấu trúc - Structural (3):* **Adapter**, **Decorator**, **Facade**
  - *Nhóm Hành vi - Behavioral (4):* **Strategy**, **Observer**, **Command**, **State**
- **Bài tập thực hành:**
  - [x] Tạo sơ đồ Mindmap tóm tắt **SOLID** (Mermaid + cấu trúc Xmind) trong [solid-principles.md](./sections/solid-principles.md).
  - [x] Với mỗi pattern, ghi lại lý thuyết dễ hiểu, khi nào nên/không nên dùng, ví dụ C# và ứng dụng thực tế vào **ĐiThôi**.

---

### 5. Autonomy at Work (Tính tự chủ trong công việc)
> **Ghi chú chi tiết:** [autonomy-at-work.md](./sections/autonomy-at-work.md)

- **Mục tiêu:** Rèn luyện tinh thần làm chủ (ownership), giao tiếp rõ ràng và thói quen tự giải quyết vấn đề khi làm việc nhóm.
- **Khái niệm trọng tâm:**
  - **Tư duy làm chủ (Ownership Mindset):** Chịu trách nhiệm cho kết quả cuối cùng, không chỉ làm cho xong đầu việc được giao.
  - **Chủ động giải quyết vấn đề:** Quy tắc 15–30 phút và công thức 4 bước trước khi hỏi: *(1) Mục tiêu, (2) Đã thử, (3) Điểm kẹt, (4) Đề xuất*.
  - **Quản lý thời gian & Độ ưu tiên:** Phân biệt việc khẩn cấp và việc quan trọng; báo cáo sớm khi gặp trở ngại (blocker).
  - **Phản hồi & Học hỏi liên tục:** Chủ động xin feedback, ghi chép lại bài học và theo dõi đến cùng.
- **Bài tập thực hành:**
  - [x] Viết ra 3 thói quen cụ thể sẽ áp dụng ngay từ ngày mai trong [autonomy-at-work.md](./sections/autonomy-at-work.md).

---

## Checklist cuối ngày
- [x] Đã hoàn thành bộ docs phân tích sản phẩm **ĐiThôi** *(chưa dự định vẽ Mindmap)*
- [x] Đã tạo Mindmap / ghi chú cho **SOLID & 10 Design Patterns**
- [x] Đã soạn xong **Clean Code Checklist** cá nhân & cho dự án ĐiThôi
- [x] Đã xác định **3 thói quen Autonomy at Work**
- [ ] Đã ghi lại các câu hỏi mở để trao đổi với mentor/team vào ngày mai

---

## Tài liệu & Mindmap đính kèm
- **Xmind Online:** https://app.xmind.com/share/NlkZxJGX?xid=SCGuF6I9
- **Ảnh Mindmap:**
  - [TTS-Day01-VinGroup.png](./images/TTS-Day01-VinGroup.png)
  - [software-testing-mind-map.png](./images/software-testing-mind-map.png)
