# Phương pháp Top-Down và Bottom-Up khi dùng Mindmap (Xmind)

## 1. Phương pháp Top-Down dùng Mindmap

### Top-Down là gì?
**Phương pháp Top-Down** (từ trên xuống) bắt đầu từ **bức tranh tổng thể** (mục tiêu chính, vấn đề cốt lõi hoặc hệ thống lớn) rồi chia nhỏ dần từng bước thành các thành phần cụ thể hơn, cho đến khi chạm tới các đầu việc thực thi hoặc chi tiết nhỏ nhất.

Trong mindmap, điều này có nghĩa là phát triển **từ tâm tỏa ra ngoài**:
`Chủ đề trung tâm (Central Topic)` → `Nhánh chính (Main Branches)` → `Nhánh con (Sub-topics)` → `Nút lá (Chi tiết / Hành động)`

### Hướng dẫn từng bước (trong Xmind)
1. **Xác định Chủ đề trung tâm (Central Topic):**
   - Viết mục tiêu, vấn đề hoặc đối tượng chính vào nút ở giữa (ví dụ: *"Xây dựng ứng dụng quản lý công việc"* hoặc *"Nghiên cứu Notion"*).
2. **Xác định các Nhánh chính (Cấp 1 — Các trụ cột):**
   - Nhấn `Tab` từ tâm để tạo 3–6 nhóm lớn ở mức tổng quát.
   - Áp dụng **nguyên lý MECE** (*Mutually Exclusive, Collectively Exhaustive* — Không trùng lặp, Không bỏ sót): các nhánh không chồng chéo nhau và khi gộp lại sẽ bao quát toàn bộ vấn đề.
   - *Ví dụ các trụ cột:* `Người dùng & Vấn đề`, `Tính năng cốt lõi`, `Công nghệ`, `Mô hình kinh doanh`.
3. **Phân rã từng nhánh (Cấp 2+ — Các nhánh con):**
   - Chọn một nhánh chính rồi nhấn `Tab` để thêm nhánh con, nhấn `Enter` để thêm nhánh ngang hàng.
   - Tiếp tục chia nhỏ từng nhánh cho đến khi mỗi nút cuối đủ rõ ràng để hiểu hoặc thực hiện ngay.
4. **Tinh chỉnh & Kiểm tra:**
   - Kiểm tra xem có nhánh nào quá nặng (cần tách bớt) hoặc bị thiếu khía cạnh quan trọng nào không.
   - Dùng **Markers / Tags / Callouts** trong Xmind để đánh dấu độ ưu tiên, rủi ro hoặc câu hỏi mở.

### Ví dụ (Cấu trúc Mindmap Top-Down)
```text
[Trung tâm] Tính năng Thanh toán (Checkout) TMĐT
 ├── 1. Luồng UI/UX
 │    ├── Xem lại giỏ hàng
 │    ├── Biểu mẫu địa chỉ giao hàng
 │    └── Chọn phương thức thanh toán
 ├── 2. Backend & API
 │    ├── Kiểm tra tồn kho
 │    ├── Tính phí vận chuyển & thuế
 │    └── Xử lý Webhook thanh toán
 └── 3. Ngoại lệ & Bảo mật (Edge Cases)
      ├── Xử lý khi hết hàng
      ├── Timeout / thử lại thanh toán
      └── Kiểm tra tính hợp lệ dữ liệu đầu vào
```

---

## 2. Phương pháp Bottom-Up dùng Mindmap

### Bottom-Up là gì?
**Phương pháp Bottom-Up** (từ dưới lên) bắt đầu từ **các chi tiết thô, quan sát thực tế, ý tưởng rời rạc hoặc những mảnh ghép có sẵn**, sau đó gom nhóm chúng lại để tìm ra quy luật, chủ đề chung và dần hình thành cấu trúc tổng thể.

Trong mindmap, điều này có nghĩa là đi **từ các lá gom vào trong**:
`Ý tưởng / Dữ liệu thô (Floating Topics)` → `Gom nhóm các mục liên quan` → `Đặt tên nhóm cha` → `Kết nối về Chủ đề trung tâm`

### Hướng dẫn từng bước (trong Xmind)
1. **Brainstorm / Đổ hết dữ liệu ra trước:**
   - Chưa cần lo lắng về cấu trúc. Nhấp đúp vào vùng trống trong Xmind để tạo các **Floating Topics** (chủ đề trôi nổi) hoặc liệt kê tất cả dưới một nút tạm.
   - Ghi lại mọi chi tiết, lỗi (bug), ý tưởng, phản hồi người dùng hoặc yêu cầu bạn nghĩ ra.
2. **Gom nhóm & Phân cụm các mục liên quan:**
   - Kéo các Floating Topics giống nhau lại gần nhau.
   - Tìm các điểm chung (ví dụ: các ghi chú về giao diện gom một chỗ, các ghi chú về API gom một chỗ).
3. **Tạo nút cha (Khái quát hóa):**
   - Với mỗi cụm, tạo một chủ đề cha để tóm tắt điểm chung của các mục bên trong.
   - Kéo các mục đã gom vào dưới nút cha mới tạo.
4. **Kết nối vào Trung tâm & Sắp xếp lại:**
   - Gắn các nút cha vào Chủ đề trung tâm.
   - Sắp xếp lại thứ tự nhánh, loại bỏ mục trùng lặp và bổ sung những chỗ còn thiếu.

### Ví dụ (Quy trình Mindmap Bottom-Up)
```text
Bước 1 (Ghi ra tất cả ý rời rạc):
  "Thêm Dark mode", "Sửa lỗi crash khi đăng nhập", "Truy vấn tìm kiếm chậm",
  "Màu nút bấm bị lệch", "Thêm Redis cache", "Email đặt lại mật khẩu"

Bước 2 (Gom nhóm & Khái quát hóa):
  ├── Cải thiện UI/UX   → "Thêm Dark mode", "Màu nút bấm bị lệch"
  ├── Xác thực & Lỗi   → "Sửa lỗi crash khi đăng nhập", "Email đặt lại mật khẩu"
  └── Hiệu năng        → "Truy vấn tìm kiếm chậm", "Thêm Redis cache"
```

---

## 3. So sánh: Top-Down và Bottom-Up

| Tiêu chí | Phương pháp Top-Down | Phương pháp Bottom-Up |
| :--- | :--- | :--- |
| **Điểm xuất phát** | Bức tranh lớn, mục tiêu hoặc khung tổng quát | Các sự kiện, ý tưởng, đầu việc hoặc dữ liệu cụ thể |
| **Hướng tư duy** | Tổng quát → Cụ thể (Từ tâm → Ra ngoài) | Cụ thể → Tổng quát (Từ lá → Vào trong) |
| **Phong cách tư duy** | Phân tích, có cấu trúc, suy diễn | Khám phá, sáng tạo, quy nạp |
| **Phù hợp nhất khi** | Mục tiêu/lĩnh vực đã rõ; lập kế hoạch dự án, thiết kế kiến trúc, thuyết trình hoặc phân tích sản phẩm | Khám phá lĩnh vực mới, brainstorm, phân tích phản hồi người dùng hoặc sắp xếp lại ghi chú lộn xộn |
| **Thao tác trong Xmind** | `Central` → `Tab` (nhánh con) → `Enter` (nhánh ngang) | `Floating Topics` → Kéo & gom nhóm → Gắn vào `Central` |

---

## 4. Ưu điểm và Nhược điểm

### Phương pháp Top-Down
**Ưu điểm:**
- **Rõ ràng & Đồng thuận cao:** Mọi người lập tức thấy được bức tranh tổng thể và cách các phần liên kết với nhau.
- **Lên cấu trúc nhanh:** Rất hiệu quả để tổ chức suy nghĩ nhanh chóng khi bạn đã nắm được lĩnh vực hoặc có sẵn framework.
- **Giảm lan man (Scope Creep):** Giữ sự tập trung vào mục tiêu chính, tránh sa đà vào tiểu tiết quá sớm.
- **Dễ truyền đạt:** Tạo ra mindmap gọn gàng, logic, rất lý tưởng để trình bày hoặc viết tài liệu.

**Nhược điểm:**
- **Dễ bỏ sót trường hợp ngoại lệ (Edge Cases):** Tập trung sớm vào tầng trừu tượng cao có thể bỏ qua những chi tiết phức tạp hoặc giới hạn kỹ thuật thực tế.
- **Giả định ban đầu dễ bị cứng nhắc:** Nếu các nhánh cấp 1 ban đầu chia sai, toàn bộ cây mindmap có thể phải sắp xếp lại.
- **Khó bắt đầu khi chưa hiểu rõ vấn đề:** Rất khó đi từ trên xuống nếu bạn chưa có đủ kiến thức về bài toán đó.

---

### Phương pháp Bottom-Up
**Ưu điểm:**
- **Tuyệt vời cho Khám phá & Sáng tạo:** Khuyến khích brainstorm tự do mà không bị gò bó hay lọc bỏ ý tưởng quá sớm.
- **Bám sát thực tế:** Được xây dựng từ dữ liệu thật, quan sát thực tế, nỗi đau của người dùng hoặc code/hệ thống hiện có.
- **Phát hiện quy luật ẩn:** Việc gom nhóm dữ liệu thô thường giúp lộ ra những chủ đề mà tư duy Top-Down khó đoán trước được.
- **Dễ bắt đầu:** Bạn có thể bắt tay vào làm ngay lập tức ngay cả khi đang thấy rối hoặc chưa hình dung được cấu trúc.

**Nhược điểm:**
- **Giai đoạn đầu dễ lộn xộn:** Khi có quá nhiều ý rời rạc chưa được sắp xếp, rất dễ bị choáng ngợp.
- **Dễ mất cái nhìn tổng thể:** Có thể mất nhiều thời gian vào các chi tiết nhỏ trước khi nhận ra đâu mới là thứ thực sự quan trọng.
- **Khó sắp xếp độ ưu tiên:** Khi chưa có mục tiêu cấp cao rõ ràng, mọi mảnh thông tin ban đầu trông đều quan trọng như nhau.

---

## 5. Mẹo thực tế: Kết hợp cả hai (Phương pháp Hybrid)
Trong công việc kỹ thuật và phát triển sản phẩm thực tế, quy trình hiệu quả nhất là kết hợp **cả hai**:
1. **Bắt đầu bằng Top-Down** để phác thảo nhanh bộ khung (3–5 nhánh chính) giúp định hướng rõ ràng.
2. **Chuyển sang Bottom-Up** (brainstorm bằng các Floating Topics) khi cần đào sâu chi tiết, tìm edge case hoặc khám phá mảng kiến thức mới.
3. **Kết thúc bằng Top-Down** bằng cách sắp xếp lại các phát hiện vừa tìm được vào các nhánh MECE gọn gàng trên mindmap.

---

## 6. Liên hệ thực tế: Áp dụng cho dự án **ĐiThôi**

Trong dự án **ĐiThôi** (`working_space/DiThoi`), quy trình **Hybrid (Top-Down → Bottom-Up → Top-Down)** được áp dụng trực tiếp theo từng giai đoạn thiết kế và phát triển:

### Giai đoạn 1: Top-Down đã làm (Từ Nghiệp vụ đến Kiến trúc)
Dự án đã đi chuẩn theo hướng Top-Down qua 3 tầng:
1. **Tầng Nghiệp vụ:** `BRD.md` → `SRS.md` → `use-cases.md` / `user-stories.md` (xác định bài toán, người dùng mục tiêu, các nhóm chức năng).
2. **Tầng Kiến trúc tổng thể (`architecture.md`):** Chọn mô hình **Modular Monolith** (Vue SPA ↔ `.NET API` ↔ `Python AI Agent Process` + PostgreSQL / Vector DB).
3. **Tầng Module Boundaries:** Chia rõ 5 module nội bộ trong `.NET` (`Users`, `Trips / Itinerary`, `Conversations`, `KB / Places`, `Feedback`) và bộ Tool của Python Agent (`search_places`, `get_weather`, `retrieve_narration`, v.v.).

### Giai đoạn 2: Điểm chuyển sang Bottom-Up (Thiết kế chi tiết & Rà soát Edge Cases)
**Thời điểm chuyển:** Ngay sau khi xong `architecture.md`, **trước khi chốt DB schema, API contract và code hàng loạt**.

**Lý do:** ĐiThôi phụ thuộc vào **AI Agent (LLM + RAG + Tool Calling)** và **External APIs (Maps, Weather, YouTube, TTS)** — những thành phần có độ bất định cao. Cần đi Bottom-Up theo **4 lớp kiểm tra** để không bỏ sót:

1. **Rà Data & State Lifecycle (từ dữ liệu thật đi lên):**
Chọn từng Use Case và tự hỏi: Dữ liệu đi từ đâu, biến đổi ra sao, kẹt ở đâu?
   - *Module `Trips`:* Lịch trình có các trạng thái nào (`Draft` → `Proposed` → `Confirmed` → `In-Progress` → `Completed`)? Khi user sửa lịch trình sau khi đã chốt (`BR-04`), lưu đè hay lưu version mới?
   - *Module `Users`:* Khi user dùng **Guest session** rồi mới đăng nhập nhẹ, dữ liệu `Conversations` và `Trips` cũ có được gộp (merge) sang tài khoản mới không?
   - *Contract `.NET ↔ Python`:* Định dạng JSON chính xác khi Agent trả về *itinerary proposal* gồm những field nào để `.NET` validate và lưu được?

2. **Rà Failure Modes & Edge Cases (khi hệ thống gặp sự cố):**
   - *External API lỗi / hết quota (`NFR-03`, `NFR-07`):* Maps, Weather, YouTube hoặc TTS timeout thì Agent fallback thế nào để không chết cả luồng chat?
   - *LLM / Agent bất định:* Giới hạn `max_iterations` và timeout khi Agent gọi tool; xử lý lưu tin nhắn nếu stream SSE bị ngắt giữa chừng.
   - *RAG / KB rỗng:* Nếu Vector DB chưa có thuyết minh cho địa điểm user hỏi (`retrieve_narration` không có kết quả), Agent trả lời theo hướng nào?

3. **Kiểm chứng bằng 1 "Vertical Slice" (Luồng xuyên suốt đầu tiên):**
   - Thay vì code hết cả 5 module theo kiểu Top-Down, chọn **1 luồng cốt lõi nhất** để chạy thông từ đầu đến cuối:
     > `User gửi chat (Guest)` → `Vue SPA` → `.NET API (Conversations)` → `Python Agent` gọi 1 tool (`search_places`) → `Stream câu trả lời về UI & lưu DB`.
   - Quá trình làm Vertical Slice giúp phát hiện sớm các vấn đề thực tế (SSE streaming qua 2 backend, auth token, CORS, Docker/port nội bộ, độ trễ LLM).

### Giai đoạn 3: Gom ngược lại Top-Down (Giữ kỷ luật Modular Monolith)
Sau khi đã liệt kê toàn bộ chi tiết và edge cases bằng Bottom-Up (có thể ghi dưới dạng *Floating Topics* trong Xmind):
- Phân loại và gắn từng chi tiết **ngược lại đúng vào 5 module** của `.NET` hoặc vào `Python Agent`.
- Luôn kiểm tra quy tắc boundary: *Chi tiết này thuộc quyền sở hữu dữ liệu của module nào? Có làm module này truy cập thẳng vào bảng DB của module khác không?* — đảm bảo hệ thống vừa đầy đủ chi tiết thực tế, vừa giữ được kiến trúc sạch.

---

## 7. Nguyên lý MECE (Mutually Exclusive, Collectively Exhaustive)

### 7.1. Định nghĩa
**MECE** là nguyên lý vàng giúp chia nhỏ một vấn đề thành các phần rõ ràng, mạch lạc, gồm 2 vế bắt buộc phải đi cùng nhau:
1. **ME — Mutually Exclusive (Không trùng lặp / Loại trừ lẫn nhau):**
   - Các nhánh hoặc nhóm tách biệt hoàn toàn với nhau. Một yếu tố/đầu việc chỉ thuộc về **duy nhất 1 nhánh**, không bị nằm ở cả 2 nơi.
   - *Nếu vi phạm ME:* Code bị trùng lặp trách nhiệm, hai người/hai module làm dẫm chân lên nhau.
2. **CE — Collectively Exhaustive (Không bỏ sót / Bao quát toàn bộ):**
   - Khi gộp tất cả các nhánh lại, chúng phải **phủ kín 100%** phạm vi của vấn đề gốc.
   - *Nếu vi phạm CE:* Sót nghiệp vụ, sót edge case, đến lúc chạy thật mới phát hiện thiếu tính năng hoặc thiếu xử lý lỗi.

> **Hình dung nhanh:** Một chiếc bánh pizza cắt thành các miếng rõ ràng, không miếng nào chồng lên miếng nào (**ME**), và ghép các miếng lại phải thành đúng cái bánh nguyên vẹn không thiếu miếng nào (**CE**).

---

### 7.2. Một số ví dụ minh họa

#### Ví dụ 1: Phân loại người dùng (Đời thường / Sản phẩm)
- **Sai MECE:** Chia thành `Sinh viên`, `Người trẻ (18–25)`, `Người đi làm`.
  - *Vi phạm ME:* Một sinh viên 20 tuổi vừa thuộc nhóm "Sinh viên" vừa thuộc nhóm "Người trẻ".
  - *Vi phạm CE:* Bỏ sót người trên 60 tuổi hoặc học sinh dưới 18 tuổi.
- **Đúng MECE:** Chia theo nhóm tuổi (`< 18`, `18–25`, `26–40`, `> 40`) **hoặc** chia theo trạng thái tài khoản (`Guest chưa đăng nhập`, `User miễn phí`, `User trả phí`).

#### Ví dụ 2: Phân tích nguyên nhân API chậm (Kỹ thuật)
- **Đúng MECE:** Chia theo chặng đi của request:
  1. `Client / Network` (mạng chậm, payload quá lớn)
  2. `Backend API` (logic xử lý, serialization)
  3. `Database / Cache` (thiếu index, N+1 query)
  4. `External Services` (gọi API bên thứ 3 bị chậm)
  - *Tại sao chuẩn MECE?* Bốn chặng này nối tiếp nhau không trùng lặp (**ME**) và bao quát trọn vẹn vòng đời một request (**CE**).

---

### 7.3. Phối hợp MECE với Top-Down và Bottom-Up trong dự án thực tế

Trong thực tế làm dự án, **MECE là "thước đo chất lượng"** cho cả hai phương pháp:

| Khi phối hợp với | Vai trò của MECE | Cách thực hiện thực tế |
| :--- | :--- | :--- |
| **Top-Down + MECE** | **Bộ lọc ngay lúc chia nhánh** | Mỗi khi từ 1 nút cha rẽ ra các nhánh con, tự hỏi ngay:<br>1. *Các nhánh này có dẫm chân lên nhau không?* (Check **ME**)<br>2. *Cộng tất cả lại đã đủ hết chưa, còn trường hợp nào lọt ra ngoài không?* (Check **CE**) |
| **Bottom-Up + MECE** | **Bộ chuẩn hóa sau khi gom dữ liệu** | Lúc mới brainstorm (`Floating Topics`), **không ép phải MECE** để tránh kìm hãm ý tưởng. Sau khi gom thành cụm và đặt tên nút cha, dùng MECE để:<br>1. Loại bỏ/gộp các ý trùng lặp (**ME**)<br>2. Nhìn xem có khoảng trống nào chưa có ý tưởng nào phủ tới để bổ sung (**CE**) |

---

### 7.4. Liên hệ thực tế với dự án **ĐiThôi**

#### 1. MECE + Top-Down ở tầng Kiến trúc (`architecture.md`)
Cách chia **5 module** trong `.NET Modular Monolith` của ĐiThôi là một ví dụ điển hình của **MECE**:
- **Đảm bảo ME (Không trùng lặp trách nhiệm):**
  - `Users`: chỉ giữ danh tính, guest session, sở thích.
  - `Conversations`: chỉ giữ phiên chat và transcript.
  - `Trips / Itinerary`: chỉ giữ phương án và trạng thái lịch trình.
  - `KB / Places`: chỉ giữ dữ liệu địa điểm, thuyết minh chuẩn và metadata.
  - `Feedback`: chỉ giữ rating và báo cáo sai lệch.
  - → Nhờ quy tắc *"Module không gọi thẳng bảng DB của module khác"*, không có chuyện cả `Conversations` và `Trips` cùng tự ý sửa trạng thái lịch trình.
- **Đảm bảo CE (Không bỏ sót nghiệp vụ):**
  - 5 module này kết hợp với `Python AI Agent` đã map phủ hết các nhóm chức năng từ `F-01` đến `F-27` trong `SRS.md`. Nếu phát sinh tính năng mới (ví dụ: *chia sẻ lịch trình công khai*), bạn phải kiểm tra xem nó nằm gọn vào `Trips` hay cần bổ sung, tránh bỏ lơ hoặc nhét nhầm sang `Conversations`.

#### 2. MECE + Bottom-Up khi rà soát Edge Cases & Xử lý lỗi
Khi chuyển sang Bottom-Up để rà soát các tình huống lỗi của luồng chat AI trên ĐiThôi, bạn sẽ có một danh sách rời rạc các lỗi: *LLM trả sai JSON, Maps API hết quota, YouTube không tìm thấy video, mạng user rớt khi đang stream, câu hỏi ngoài phạm vi du lịch, Vector DB chưa có dữ liệu địa điểm...*

Áp dụng **MECE** để gom nhóm lại thành 3 nhánh xử lý lỗi không trùng lặp và không bỏ sót:
1. **Lỗi đầu vào & Phạm vi (Input / Guardrails):** Câu hỏi rỗng, spam, nội dung ngoài phạm vi du lịch.
2. **Lỗi nội bộ & AI Orchestration (Internal / Agent):** LLM hallucinate, trả sai JSON schema, lặp tool quá `max_iterations`, đứt stream giữa `.NET` và `Vue`.
3. **Lỗi phụ thuộc ngoài (External Dependencies):** Maps / Weather / YouTube / TTS API bị timeout, hết quota hoặc Vector DB trả kết quả rỗng.

→ Nhờ phân loại MECE như vậy, khi thiết kế code xử lý lỗi (`Error Handling` / `Fallback`), bạn biết chính xác **tầng nào chịu trách nhiệm bắt loại lỗi nào** (`Vue`, `.NET`, hay `Python Agent`) và đảm bảo không có tình huống lỗi nào bị rơi vào khoảng trống.

---

## 8. Bài thực hành Mindmap cá nhân

![Software Testing Learning Mind Map](../images/software-testing-mind-map.png)
