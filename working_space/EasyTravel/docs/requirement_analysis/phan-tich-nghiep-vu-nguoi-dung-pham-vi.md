# Phân Tích Nghiệp Vụ, Người Dùng & Phạm Vi Chức Năng

> **Trạng thái Phase 1:** Complete (1.1–1.5) · Deliverables: [README.md](./README.md) · [BRD.md](./BRD.md) · [SRS.md](./SRS.md) · [use-cases.md](./use-cases.md) · [user-stories.md](./user-stories.md)

## 1. Thông tin chung

| Mục | Nội dung |
| :--- | :--- |
| **Tên dự án** | `Easy Travel` |
| **Phiên bản tài liệu** | v1.0 (Phase 1 Complete) |
| **Người thực hiện** | `Nguyễn Bá Quang Huy / Founder, Developer` |
| **Ngày tạo / Cập nhật** | `2026-12-02 / 2026-12-15` (v1.0) |
| **Mục tiêu tài liệu** | `Tìm hiểu và phát triển Ứng dụng AI hỗ trợ mọi người dễ dàng lập kế hoạch, đồng hành cùng mọi người trên mọi nẻo đường.`|

---

## 2. Phân tích nghiệp vụ (Business Analysis)

### 2.1. Bối cảnh & Vấn đề cần giải quyết

- **Bối cảnh:** `Bài toán đau đầu với mọi người hiện tại, trước mỗi chuyến đi chơi dù ngắn hay dài, đa phần mọi người đều mất khá nhiều thời gian để tìm kiếm địa điểm vui chơi, ăn uống phù hợp với sở thích và tài chính của mình. Ngoài ra, trong chuyến đi chơi sẽ dễ có những kế hoạch phát sinh không lường trước được như thay đổi địa điểm do không thích địa điểm cũ, hết tiền trong ví (do chi tiêu quá tay hoặc có sự cố), thời tiết xấu hoặc gặp phải những sự cố không mong muốn khác. Điều quan trọng là không có ai ở cạnh để có thể trao đổi, tìm kiếm sự giúp đỡ. Khi đi du lịch một mình thì vấn đề này càng trở nên nhạy cảm hơn so với khi đi du lịch cùng bạn bè hoặc người thân vì khi đi cùng bạn bè, người dùng sẽ có nhiều hơn một người để có thể đưa ra quyết định và giải quyết các vấn đề phát sinh. Đồng thời khi tới các địa điểm lịch sử hay danh lam thắng cảnh, người dùng muốn được nghe những bài thuyết minh về địa điểm đó để hiểu thêm về địa điểm du lịch nhưng lại không có ai để hướng dẫn cho mình. Một điểm quan trọng nữa là việc trước khi đi ai cũng sẽ lên mạng tìm kiếm nhưng không phải ai cũng có kinh nghiệm để có thể tìm được những nguồn thông tin đáng tin cậy và phù hợp với nhu cầu của mình. Mọi người thường mất thời gian phải tìm ở các trang web review du lịch, các trang mạng xã hội, các ứng dụng du lịch, ... Việc phải lạc trong biển thông tin khiến cho nhiều khi mọi người không tìm được thông tin ưng ý và dẫn đến nhiều sự tiếc nuối trong trải nghiệm du lịch.`
- **Vấn đề hiện tại (Pain Points):**
  - `Người dùng thường gặp khó khăn khi sắp xếp lịch trình trước mỗi chuyến đi chơi.`
  - `Trong chuyến đi chơi dễ gặp những vấn đề bất ngờ xảy ra dẫn đến cần thay đổi lộ trình nhưng không có ai để nhờ tư vấn.`
  - `Khi tới các địa điểm lịch sử hay danh lam thắng cảnh, người dùng muốn được nghe những bài thuyết minh về địa điểm đó nhưng không có ai để hướng dẫn cho mình.`
  - `Trước khi đi du lịch, mọi người muốn tìm được những địa điểm du lịch phù hợp với sở thích và tài chính của mình nhưng lại không có ai để tư vấn.`
  - `Người dùng khi cần tìm các review địa điểm định đi trên các trang mạng xã hội nhưng bị lạc trong biển thông tin, khó để đưa ra được lựa chọn phù hợp và chất lượng.`

### 2.2. Mục tiêu nghiệp vụ (Business Objectives)

- `Mục tiêu 1 (Lập lịch trình cá nhân hóa & nhanh chóng): Tự động hóa việc tìm kiếm địa điểm ăn uống, vui chơi và sắp xếp lịch trình phù hợp với sở thích, ngân sách của từng người dùng, thay thế việc phải tự tra cứu rời rạc trên nhiều trang review.`
- `Mục tiêu 2 (Đồng hành & xử lý phát sinh theo thời gian thực): Đóng vai trò người bạn đồng hành AI trong suốt chuyến đi (đặc biệt cho người đi một mình), sẵn sàng tư vấn và điều chỉnh lộ trình ngay lập tức khi có sự cố (thời tiết xấu, thiếu ngân sách, đổi ý định...).`  
- `Mục tiêu 3 (Nâng cao trải nghiệm khám phá tại điểm đến): Cung cấp nội dung thuyết minh thông minh (văn bản/âm thanh) về lịch sử, văn hóa tại các danh lam thắng cảnh khi người dùng đến nơi.`
- `Mục tiêu 4 (Chắt lọc thông tin đáng tin cậy): Cung cấp gợi ý có độ tin cậy cao, giúp người dùng tránh bị quá tải bởi "biển thông tin" trên mạng xã hội và hạn chế trải nghiệm kém chất lượng.`
- **Tiêu chí đo lường thành công (Success Metrics / KPIs):**
  - `Tốc độ lập kế hoạch: Thời gian từ lúc người dùng nhập nhu cầu đến khi có lịch trình hoàn chỉnh < 5 phút.`
  - `Tỷ lệ sử dụng lịch trình: ≥ 65% người dùng lưu hoặc xác nhận sử dụng lịch trình do AI gợi ý. Hiệu quả xử lý phát sinh: AI đề xuất được phương án thay thế phù hợp (đúng ngân sách/thời tiết/vị trí) trong < 15 giây, với tỷ lệ người dùng chọn theo phương án mới ≥ 70%.`
  - `Độ chính xác thông tin: Tỷ lệ địa điểm gợi ý bị sai lệch (đã đóng cửa, sai vị trí, vượt xa ngân sách) < 5%.`
  - `Mức độ đồng hành & hài lòng: Người dùng đánh giá mức độ hữu ích của AI (gợi ý + thuyết minh) đạt ≥ 4.0 / 5, và ≥ 30% người dùng tiếp tục mở app tương tác trong lúc đang đi du lịch (không chỉ dùng trước chuyến đi).`

### 2.3. Danh mục nghiệp vụ chính (Business Catalog) — Phase 1.2

*Catalog các nghiệp vụ chatbot* `Easy Travel` *được phép thực hiện. Chi tiết luồng nằm ở mục 2.4; quy tắc ở mục 2.5.*

| Mã | Nghiệp vụ | Mô tả | Ánh xạ quy trình / quy tắc / chức năng |
| :--- | :--- | :--- | :--- |
| `BV-01` | Thu thập nhu cầu chuyến đi | Hỏi/gom ngữ cảnh tối thiểu: điểm đến, thời lượng, ngân sách, hình thức đi (solo/nhóm); bổ sung sở thích nếu cần. | QT1 · `BR-01` · `F-02` |
| `BV-02` | Hỏi đáp địa điểm | Trả lời thông tin địa điểm du lịch từ Knowledge Base / API đã xác thực; gắn nhãn tham khảo khi chưa xác minh. | QT1–3 · `BR-06` · `F-12` |
| `BV-03` | Tìm kiếm & đề xuất địa điểm | Tìm/gợi ý địa điểm theo khu vực, loại hình, sở thích và ngân sách người dùng. | QT1, QT2 · `F-06`, `F-15` |
| `BV-04` | Lập lịch trình | Xây dựng 1–3 phương án lịch trình theo ngày/khung giờ, kiểm tra khả thi thời gian & trạng thái địa điểm. | QT1 · `BR-03` · `F-06`, `F-07`, `F-09`, `F-10` |
| `BV-05` | Tư vấn chi phí | Ước tính chi phí chuyến đi; cảnh báo khi vượt ngân sách (sai số ≤ 10%); ưu tiên phương án tiết kiệm khi hết tiền. | QT1, QT2 · `BR-02` · `F-08` |
| `BV-06` | Gợi ý video short tham khảo | Đề xuất 3–5 video short mới/liên quan (YouTube Shorts ưu tiên; TikTok, Facebook Reels khi khả dụng) theo điểm nổi bật; deep-link nền tảng gốc. | QT1 · `BR-09` · `F-28`, `F-29` |
| `BV-07` | Tra cứu thời tiết | Lấy thông tin thời tiết qua API để hỗ trợ lập lịch và xử lý phát sinh. | QT2 · `BR-05` · `F-17` |
| `BV-08` | Tra cứu khoảng cách / thời gian di chuyển | Ước tính khoảng cách và ETA giữa các điểm theo phương tiện giả định/người dùng. | QT1, QT2 · `BR-03` · `F-07` |
| `BV-09` | Đồng hành & xử lý phát sinh | Tiếp nhận sự cố (mưa, hết tiền, đổi ý…); đề xuất 1–3 phương án thay thế; chỉ cập nhật lịch sau khi người dùng xác nhận. | QT2 · `BR-04`, `BR-05` · `F-13`–`F-18` |
| `BV-10` | Thuyết minh tại điểm đến | Cung cấp thuyết minh văn bản/audio ngắn về lịch sử–văn hóa và hỏi đáp sâu tại chỗ. | QT3 · `BR-07`, `BR-08` · `F-20`–`F-23` |
| `BV-11` | Theo dõi chuyến đi & tóm tắt | Theo dõi tiến độ lịch trình đang chạy; tóm tắt sau chuyến; thu thập đánh giá / báo sai lệch. | QT2 · `F-13`, `F-19`, `F-24`, `F-25` |

### 2.4. Quy trình nghiệp vụ chính (Core Business Workflows)

*Mô tả luồng nghiệp vụ cốt lõi từ lúc bắt đầu đến khi hoàn tất (ví dụ: Tiếp nhận yêu cầu → Gợi ý/Lập kế hoạch → Xác nhận/Đặt dịch vụ → Theo dõi/Hỗ trợ).*
*Ngươi dùng nhập mong muốn đi chơi -> LLM thu thập context ngữ cảnh từ người dùng, thực hiện phân tích theo dữ liệu sẵn có để tạo các phương án lịch trình -> xác nhận lịch trình chốt của người dùng và chạy lịch trình -> Theo dõi và hỗ trợ người dùng bất cứ khi nào họ cần trong chuyến đi chơi -> Kết thúc khi người dùng đã hoàn thành chuyến đi*

1. **Quy trình 1: Tiếp nhận nhu cầu & Lập lịch trình du lịch (Trước chuyến đi)**
   - **Tác nhân kích hoạt:** Người dùng mở ứng dụng và nhập mong muốn đi du lịch (điểm đến dự kiến, thời gian, ngân sách, sở thích hoặc câu hỏi tự nhiên).
   - **Các bước chính:**
   1. AI Agent tiếp nhận yêu cầu và chủ động hỏi thêm ngữ cảnh còn thiếu (số người đi, đi một mình hay nhóm, gu ăn uống/khám phá, phương tiện di chuyển, mức chi tiêu tối đa).
   2. Hệ thống phân tích ngữ cảnh kết hợp với dữ liệu địa điểm, đánh giá đáng tin cậy và ước tính chi phí để tạo 1–3 phương án lịch trình phù hợp.
   3. Kèm mỗi phương án / địa điểm nổi bật, hệ thống gợi ý một danh sách ngắn video short mới nhất (YouTube Shorts, TikTok, Facebook Reels) để người dùng xem trước thực tế điểm đến — không thay thế lịch trình chính thức.
   4. Người dùng xem, trao đổi với AI để tinh chỉnh (thêm/bớt địa điểm, đổi khung giờ) cho đến khi hài lòng.
   5. Người dùng xác nhận chốt lịch trình chính thức và kích hoạt trạng thái theo dõi chuyến đi.

      Đầu ra mong đợi:** Một bản lịch trình chi tiết theo từng ngày/khung giờ kèm dự trù ngân sách và gợi ý video tham khảo theo điểm; được lưu và sẵn sàng vận hành.
2. **Quy trình 2: Đồng hành, Theo dõi & Xử lý phát sinh (Trong chuyến đi)**
   - **Tác nhân kích hoạt:** Chuyến đi bắt đầu, hoặc người dùng gửi thông báo phát sinh sự cố (trời mưa, hết tiền/vượt ngân sách, không thích địa điểm hiện tại, mệt cần nghỉ, sự cố bất ngờ) / hệ thống nhắc lịch theo thời gian thực.
   - **Các bước chính:**
   1. Hệ thống theo dõi tiến độ lịch trình đã chốt và tiếp nhận yêu cầu hỗ trợ đột xuất từ người dùng (kèm ngữ cảnh hiện tại: vị trí, thời gian, ngân sách còn lại, thời tiết).
   2. AI Agent phân tích tình huống phát sinh và đề xuất ngay các phương án thay thế khả thi (địa điểm gần đó phù hợp thời tiết/ngân sách, hoặc điều chỉnh lại các chặng sau).
   3. Người dùng chọn phương án thay thế và hệ thống tự động cập nhật lại lịch trình còn lại.
   4. Lặp lại quá trình hỗ trợ cho đến khi người dùng hoàn thành toàn bộ lịch trình và kết thúc chuyến đi.

      Đầu ra mong đợi:** Lịch trình được điều chỉnh linh hoạt theo thực tế, sự cố được giải quyết kịp thời và chuyến đi kết thúc trọn vẹn (có thể kèm tóm tắt/đánh giá chuyến đi).
3. **Quy trình 3: Thuyết minh thông minh tại điểm tham quan (Tại điểm đến)**
   - **Tác nhân kích hoạt:** Người dùng check-in / đến gần danh lam thắng cảnh hoặc di tích lịch sử, hoặc chủ động bấm yêu cầu nghe thuyết minh về một địa điểm.
   - **Các bước chính:**
   1. Hệ thống xác định địa điểm hiện tại của người dùng (qua vị trí hoặc người dùng chọn thủ công).
   2. AI tổng hợp và trình bày nội dung thuyết minh về lịch sử, văn hóa, câu chuyện thú vị của địa điểm (dạng văn bản ngắn gọn hoặc giọng nói/audio).
   3. Người dùng có thể hỏi đáp thêm với AI về những chi tiết tò mò ngay tại chỗ.

      Đầu ra mong đợi:** Người dùng nắm được thông tin lịch sử/văn hóa chính xác, sinh động mà không cần hướng dẫn viên đi cùng.

### 2.5. Quy tắc nghiệp vụ (Business Rules)

| Mã | Tên quy tắc | Mô tả chi tiết | Ghi chú |
| :--- | :--- | :--- | :--- |
| `BR-01` | **Ngữ cảnh tối thiểu khi lập lịch trình** | Trước khi sinh phương án lịch trình, AI phải thu thập đủ 4 thông tin tối thiểu: *điểm đến, thời gian/thời lượng, ngân sách dự kiến, và hình thức đi (một mình/nhóm)*. Nếu người dùng trả lời thiếu, AI chỉ hỏi gộp tối đa 1–2 lượt; phần còn lại (như phương tiện, gu ăn uống) dùng mặc định hợp lý và nêu rõ giả định trong kết quả. | Bảo vệ KPI lập kế hoạch `< 5 phút`. |
| `BR-02` | **Tuân thủ ngân sách & Ngưỡng cảnh báo** | Tổng chi phí ước tính của lịch trình đề xuất không được vượt quá ngân sách người dùng đặt ra (cho phép sai số tối đa `≤ 10%` và phải cảnh báo rõ). Khi người dùng báo *hết tiền / vượt ngân sách* trong chuyến đi, hệ thống phải ưu tiên gợi ý các điểm miễn phí, chi phí thấp hoặc cắt giảm các chặng tốn phí còn lại. | Áp dụng cho Quy trình 1 & 2. |
| `BR-03` | **Tính khả thi về thời gian & trạng thái hoạt động** | Hệ thống không được xếp địa điểm đang đóng cửa (theo khung giờ dự kiến hoặc đóng cửa vĩnh viễn) vào lịch trình, và phải đảm bảo thời gian di chuyển giữa 2 điểm liên tiếp hợp lý theo phương tiện của người dùng. | Bảo vệ KPI sai lệch địa điểm `< 5%`. |
| `BR-04` | **Xác nhận trước khi sửa lịch trình đang chạy** | Trong Quy trình 2 (đang đi du lịch), AI **không tự ý ghi đè** lịch trình đã chốt. AI phải đưa ra 1–3 phương án thay thế kèm tác động về chi phí/thời gian; chỉ khi người dùng chọn xác nhận thì hệ thống mới cập nhật lại lịch trình và ngân sách còn lại. | Tránh mất kiểm soát kế hoạch của người dùng. |
| `BR-05` | **Ưu tiên thời tiết & an toàn khi xử lý phát sinh** | Khi có cảnh báo thời tiết xấu (mưa lớn, bão, nắng gắt), AI tự động loại bỏ/thay thế các điểm ngoài trời bằng điểm trong nhà gần vị trí hiện tại. Với các sự cố khẩn cấp (y tế, an ninh, tai nạn), AI ưu tiên cung cấp thông tin liên hệ hỗ trợ/khuyến cáo an toàn trước, không tự ý tư vấn chuyên môn y tế/pháp lý. | Áp dụng cho Quy trình 2. |
| `BR-06` | **Kiểm chứng thông tin & Minh bạch độ tin cậy** | Các thông tin về giá vé, giờ mở cửa, địa chỉ và sự kiện lịch sử trong thuyết minh phải ưu tiên lấy từ Knowledge Base hoặc API/công cụ đã xác thực. Nếu dữ liệu thời gian thực chưa xác minh được, AI bắt buộc phải gắn nhãn *"mang tính tham khảo / cần kiểm tra lại tại chỗ"*, tuyệt đối không tự suy đoán. | Chống hallucination của LLM. |
| `BR-07` | **Định dạng & Độ dài thuyết minh tại điểm đến** | Nội dung thuyết minh mặc định ở Quy trình 3 phải cô đọng (khoảng `150–300 từ` hoặc `1–2 phút` nghe audio), tập trung vào điểm nhấn lịch sử/văn hóa thú vị; thông tin chuyên sâu chỉ cung cấp khi người dùng chủ động hỏi đáp tiếp. | Tránh gây ngợp thông tin khi người dùng đang di chuyển. |
| `BR-08` | **Đồng thuận vị trí & Cơ chế thay thế (Fallback)** | Việc đọc vị trí GPS tự động để gợi ý địa điểm gần hoặc kích hoạt thuyết minh chỉ thực hiện khi người dùng cấp quyền. Nếu người dùng từ chối hoặc GPS yếu, hệ thống phải cho phép chọn/nhập vị trí hiện tại thủ công mà không làm gián đoạn luồng. | Đảm bảo quyền riêng tư và trải nghiệm ổn định. |
| `BR-09` | **Gợi ý video short có chọn lọc (không phải social feed)** | Khi trình bày phương án lịch trình, hệ thống có thể kèm tối đa `3–5` video short **mới / liên quan** cho mỗi địa điểm nổi bật (ưu tiên YouTube Shorts; TikTok / Facebook Reels khi nguồn API/ToS cho phép). Video chỉ là *tham khảo trải nghiệm*; không dùng nội dung video để suy ra giá vé, giờ mở cửa hay quyết định chốt lịch trình. Mỗi mục phải có: nền tảng, tiêu đề/mô tả ngắn, thời điểm đăng (nếu có), link mở trên nền tảng gốc; gắn nhãn *"nội dung MXH — mang tính tham khảo"*. Không nhúng feed vô hạn, không tự host lại video. Nếu API lỗi hoặc không có kết quả, ẩn khối gợi ý và không chặn luồng lập lịch. | Giải quyết pain “biển thông tin” bằng danh sách ngắn, có kiểm soát; tuân thủ ToS nền tảng. |

### 2.6. Giả định & Ràng buộc (Assumptions & Constraints)

- **Giả định (Assumptions):**
  - **Kết nối & Thiết bị:** Người dùng sử dụng điện thoại thông minh có kết nối Internet (4G/5G/Wi-Fi) trong suốt chuyến đi để tương tác thời gian thực với AI và nghe thuyết minh.
  - **Tính trung thực của đầu vào:** Người dùng cung cấp tương đối chính xác mức ngân sách còn lại, sở thích cá nhân và tình huống phát sinh (thông qua chọn thủ công hoặc mô tả chat) để AI điều chỉnh lộ trình đúng thực tế.
  - **Độ phủ dữ liệu tại khu vực mục tiêu:** Các nguồn dữ liệu bản đồ, thời tiết và thông tin địa điểm (API bên thứ 3 + Knowledge Base tự xây dựng) có độ phủ đủ tin cậy tại các khu vực du lịch trọng điểm mà sản phẩm hỗ trợ.
  - **Nguồn video short:** Có thể truy vấn metadata/link video công khai mới nhất theo từ khóa địa điểm qua API chính thức (hoặc lớp tìm kiếm được phép); người dùng xem video trên nền tảng gốc (YouTube / TikTok / Facebook).
  - **Kỳ vọng vai trò sản phẩm:** Người dùng hiểu `Easy Travel` là trợ lý AI tư vấn, điều phối lịch trình và thuyết minh tham khảo; ứng dụng không đóng vai trò sàn đặt vé/thanh toán hay hướng dẫn viên chịu trách nhiệm pháp lý tại hiện trường. Video MXH chỉ bổ sung cảm nhận thực tế, không thay thế dữ liệu đã kiểm chứng.
- **Ràng buộc (Constraints):**
  - **Chi phí vận hành (LLM, Audio & API):** Ở giai đoạn MVP/dự án cá nhân, ngân sách dành cho API LLM, Embedding, Text-to-Speech (TTS), API bản đồ/địa điểm và API tìm video (YouTube Data API, v.v.) có giới hạn. Hệ thống cần tối ưu prompt, cache các dữ liệu địa điểm/bài thuyết minh/kết quả video theo địa điểm phổ biến và giới hạn số lần gọi công cụ (tool calling) dư thừa.
  - **ToS & API mạng xã hội:** TikTok / Facebook Reels thường hạn chế hơn YouTube về tìm kiếm/public API. Phase 1 ưu tiên YouTube Shorts; TikTok/Facebook chỉ bật khi có cách tích hợp hợp lệ (API chính thức / partner), tuyệt đối không scrape trái ToS.
  - **Độ trễ phản hồi (Latency):** Phải đáp ứng KPI xử lý phát sinh `< 15 giây` (trong khi Agent có thể phải gọi đồng thời API vị trí + thời tiết + RAG + LLM). Điều này ràng buộc kiến trúc phải thiết kế luồng gọi tool song song/tối giản và hỗ trợ streaming phản hồi.
  - **Phạm vi địa lý & Ngôn ngữ (Giai đoạn đầu):** MVP tập trung vào ngôn ngữ tiếng Việt và ưu tiên dữ liệu chất lượng cao tại một số địa phương/thành phố du lịch thí điểm tại Việt Nam trước khi mở rộng quy mô, nhằm giữ tỷ lệ sai lệch thông tin `< 5%`.
  - **Độ tươi của dữ liệu bên thứ 3 (Data Freshness):** Giờ mở cửa đột xuất (nghỉ lễ, sửa chữa), tình trạng quán đông hay giá cả biến động có thể thay đổi nhanh hơn chu kỳ cập nhật của API hoặc Knowledge Base; hệ thống bị phụ thuộc vào mức độ cập nhật của nguồn dữ liệu tích hợp.
  - **Nhân lực & Thời gian phát triển:** Dự án được phát triển bởi 1 Founder/Developer, do đó phạm vi và kiến trúc kỹ thuật cần ưu tiên sự tinh gọn, tận dụng các dịch vụ/framework sẵn có và loại bỏ các tính năng nặng về vận hành thủ công hoặc tích hợp thanh toán phức tạp ở Phase 1.
  - **Pháp lý & Bảo mật dữ liệu:** Phải tuân thủ bảo vệ thông tin cá nhân (vị trí GPS, lịch sử di chuyển, thông tin chi tiêu) và miễn trừ trách nhiệm pháp lý/tài chính đối với các sự cố ngoài thực tế tại điểm du lịch.

---

## 3. Phân tích người dùng (User Analysis)

### 3.1. Nhóm người dùng mục tiêu (User Personas / Roles)

| Mã | Nhóm người dùng | Vai trò / Đặc điểm chính | Mục tiêu & Nhu cầu | Vấn đề đang gặp (Pain Points) | Mức độ ưu tiên |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `U-01` | **Du khách đi một mình (Solo traveler)** | 18–35 tuổi, thành thị; thường đi cuối tuần hoặc nghỉ ngắn 1–4 ngày trong nước. Thành thạo smartphone/chat AI, quen đặt dịch vụ online. Quyết định nhanh nhưng thiếu người bàn bạc khi có sự cố. Ngân sách cá nhân rõ ràng, nhạy cảm với chi tiêu phát sinh. | Cần AI đồng hành 24/7: lập lịch trình cá nhân hóa theo sở thích & ngân sách trong vài phút; xử lý phát sinh (mưa, hết tiền, đổi ý) ngay tại chỗ; thuyết minh ngắn khi tới di tích/danh lam để không cảm thấy “đi một mình”. | Tốn nhiều thời gian lục review/MXH trước chuyến đi; khi đang đi không có ai tư vấn thay thế lộ trình; lo lắng an toàn & quyết định sai; thiếu hướng dẫn viên tại điểm lịch sử. | `Primary` |
| `U-02` | **Nhóm bạn / cặp đôi đi chơi ngắn ngày** | 20–40 tuổi; đi 2–6 người (bạn bè, cặp đôi, gia đình nhỏ). Một người thường đóng vai “người lập kế hoạch” cho cả nhóm. Ngân sách chung hoặc chia theo đầu người; gu ăn uống/vui chơi đa dạng nên dễ xung đột lịch trình. Rành công nghệ ở mức trung bình–cao. | Cần nhanh có 1–3 phương án lịch trình cân bằng gu & ngân sách nhóm; dễ tinh chỉnh (đổi quán, thêm điểm “check-in”); trong chuyến đi vẫn điều chỉnh khi cả nhóm đổi ý hoặc thời tiết xấu mà không phải họp lại từ đầu. | Người lập kế hoạch mất hàng giờ tổng hợp ý kiến; thông tin review mâu thuẫn; lịch trình dễ vỡ khi nhóm mệt/đổi ý; khó theo dõi ngân sách còn lại theo thời gian thực. | `Primary` |
| `U-03` | **Người yêu thích khám phá văn hóa / lịch sử** | 25–50 tuổi; ưu tiên trải nghiệm chiều sâu tại di tích, bảo tàng, phố cổ hơn “đi cho đủ điểm”. Có thể đi một mình hoặc theo tour tự túc. Mong muốn nghe/đọc thuyết minh sinh động thay vì thuê hướng dẫn viên. | Cần thuyết minh cô đọng (150–300 từ / 1–2 phút audio) đúng địa điểm đang đứng; hỏi đáp thêm chi tiết lịch sử/văn hóa tại chỗ; lịch trình vẫn gắn với ngân sách và thời gian thực tế. | Không có hướng dẫn viên đồng hành; audio guide sẵn có thường chung chung hoặc không khớp ngữ cảnh; ngại đọc bài dài trên điện thoại khi đang di chuyển. | `Secondary` |
| `U-04` | **Founder / Vận hành nội dung (nội bộ)** | Người phát triển & vận hành MVP (1 Founder/Developer). Không phải end-user trả tiền; phụ trách theo dõi chất lượng gợi ý, độ phủ Knowledge Base và phản hồi người dùng giai đoạn thí điểm. | Cần nắm được chuyến đi/feedback thô để cải thiện prompt, dữ liệu địa điểm và bài thuyết minh; ưu tiên công cụ tối giản, không cần bảng điều khiển phức tạp ở Phase 1. | Thiếu thời gian vận hành thủ công; dữ liệu địa điểm/giờ mở cửa dễ lệch; khó đo KPI nếu không có cách thu thập phản hồi đơn giản từ người dùng. | `Secondary` (nội bộ) |

### 3.2. Hành trình người dùng chính (Key User Journeys)

*Tóm tắt trải nghiệm mong muốn cho từng nhóm người dùng chính. Ánh xạ với danh mục* `BV-`* *(mục 2.3) và Quy trình 1–3 (mục 2.4).*

- **Hành trình của** `U-01` **(Solo traveler) — hành trình xương sống của MVP:**
  - **Trước khi dùng hệ thống:** Muốn đi chơi ngắn ngày nhưng ngại mất cả buổi tối lục Google/TikTok/Facebook. Mở `Easy Travel`, mô tả nhu cầu bằng ngôn ngữ tự nhiên (ví dụ: “Cuối tuần này đi Đà Lạt 2 ngày, ngân sách 3 triệu, đi một mình, thích cafe view và không quá đông”).
  - **Trong khi dùng hệ thống:**
    1. AI hỏi gộp tối đa 1–2 lượt để đủ ngữ cảnh tối thiểu (điểm đến, thời lượng, ngân sách, hình thức đi — BR-01), rồi sinh 1–3 phương án lịch trình kèm dự trù chi phí.
    2. Solo traveler xem gợi ý **video short mới** kèm các điểm nổi bật (YouTube/TikTok/Facebook) để cảm nhận thực tế → chat tinh chỉnh (đổi quán, bỏ điểm xa, ưu tiên an toàn/gần chỗ nghỉ) → **chốt lịch trình** và kích hoạt theo dõi chuyến đi.
    3. Trong chuyến đi: nhận nhắc khung giờ; khi mưa / không thích điểm hiện tại / sắp hết tiền → báo AI → nhận 1–3 phương án thay thế trong `< 15 giây` → xác nhận thì lịch trình còn lại được cập nhật (BR-04, BR-05).
    4. Tại di tích/danh lam: check-in hoặc chọn địa điểm → nghe/đọc thuyết minh ngắn → hỏi thêm nếu tò mò (Quy trình 3).
  - **Sau khi dùng hệ thống:** Kết thúc chuyến đi; xem tóm tắt ngắn (đã đi đâu, chi phí ước tính vs ngân sách); đánh giá mức hữu ích của AI (≥ 4.0/5 theo KPI); có xu hướng mở lại app cho chuyến sau vì đã tin AI đồng hành khi đi một mình.
- **Hành trình của** `U-02` **(Nhóm bạn / cặp đôi):**
  - **Trước khi dùng hệ thống:** Một người trong nhóm chịu trách nhiệm lên lịch; các thành viên gửi link review rối rắm trên chat nhóm. Người lập kế hoạch mở `Easy Travel`, nêu rõ số người, ngân sách chung/theo đầu người và các ràng buộc (“có trẻ nhỏ”, “không ăn cay”, “muốn có 1 buổi tối chill”).
  - **Trong khi dùng hệ thống:**
    1. AI tạo phương án cân bằng gu nhóm + ngân sách; người lập kế hoạch chia sẻ/mô tả lại cho nhóm (MVP: tối thiểu copy/xuất lịch trình dạng văn bản rõ ràng).
    2. Chat tinh chỉnh theo phản hồi nhóm → chốt lịch trình chính thức.
    3. Trong chuyến đi: khi cả nhóm mệt, quán đông, hoặc thời tiết xấu, người dùng báo tình huống → AI đề xuất điểm thay gần vị trí hiện tại / cắt chặng tốn phí → nhóm xác nhận một phương án.
  - **Sau khi dùng hệ thống:** Nhóm hoàn thành chuyến với ít tranh cãi về “đi đâu tiếp”; người lập kế hoạch tiết kiệm thời gian chuẩn bị và sẵn sàng dùng lại cho lần đi kế tiếp.
- **Hành trình của** `U-03` **(Khám phá văn hóa / lịch sử) — nhấn mạnh Quy trình 3:**
  - **Trước khi dùng hệ thống:** Đã có điểm đến mang tính di sản (phố cổ, bảo tàng, đền/chùa, thắng cảnh lịch sử); muốn hiểu câu chuyện nơi mình đứng mà không thuê hướng dẫn viên.
  - **Trong khi dùng hệ thống:** Có thể lập lịch trình nhẹ quanh các điểm văn hóa (Quy trình 1) hoặc chỉ dùng chế độ thuyết minh tại chỗ: cấp quyền GPS hoặc chọn thủ công (BR-08) → nhận thuyết minh 1–2 phút → hỏi đáp sâu hơn khi cần (BR-07). Nếu trời mưa hoặc đóng cửa đột xuất, vẫn nhờ AI đổi điểm trong nhà gần đó.
  - **Sau khi dùng hệ thống:** Cảm thấy chuyến đi “có chiều sâu” hơn; nhớ được vài điểm nhấn lịch sử/văn hóa; đánh giá cao độ tin cậy và độ ngắn gọn của nội dung thuyết minh.
- **Hành trình của** `U-04` **(Vận hành nội bộ) — tối giản Phase 1:**
  - **Trước khi dùng hệ thống:** Chuẩn bị Knowledge Base địa điểm thí điểm và cấu hình nguồn dữ liệu (bản đồ, thời tiết, LLM).
  - **Trong khi dùng hệ thống:** Theo dõi phản hồi/đánh giá sau chuyến đi và các trường hợp sai lệch địa điểm (đóng cửa, sai giá) để ưu tiên sửa dữ liệu hoặc prompt; không yêu cầu console quản trị đầy đủ ở MVP.
  - **Sau khi dùng hệ thống:** Cải thiện độ chính xác gợi ý hướng tới KPI sai lệch `< 5%` và độ phủ khu vực thí điểm trước khi mở rộng địa lý.

---

## 4. Phạm vi chức năng (Functional Scope)

> **Phạm vi Phase 1 (MVP):** Tiếng Việt; ưu tiên vài thành phố/điểm du lịch thí điểm tại Việt Nam; vai trò trợ lý AI tư vấn–điều phối–thuyết minh (không phải sàn đặt chỗ/thanh toán).

### 4.0. Phân nhóm chức năng hệ thống (Phase 1.3)

*Ánh xạ theo khung process (User / Conversation / AI Agent / Feedback) và bổ sung nhóm đặc thù* `Easy Travel`*. Chi tiết MoSCoW từng mã* `F-`* *nằm ở mục 4.1.*

#### A. User Management

| Chức năng hệ thống | Mô tả MVP | Ánh xạ `F-*` | Ưu tiên MVP |
| :--- | :--- | :--- | :--- |
| Guest session | Cho phép dùng không bắt buộc tài khoản; gắn phiên tạm. | `F-05` | `Could-have` (guest mặc định được hỗ trợ kỹ thuật) |
| Đăng ký / Đăng nhập | Định danh nhẹ (email/OAuth) để đồng bộ lịch sử giữa thiết bị. | `F-05` | `Could-have` |
| Quản lý thông tin & sở thích | Lưu gu ăn uống / khám phá / mức chi tiêu cơ bản. | `F-04` | `Could-have` |
| Phân quyền | End-user vs Founder vận hành; **không** xây RBAC đầy đủ. | `F-26` (ops) | Tối giản — console RBAC = Out-of-scope |

#### B. Conversation Management

| Chức năng hệ thống | Mô tả MVP | Ánh xạ `F-*` | Ưu tiên MVP |
| :--- | :--- | :--- | :--- |
| Tạo cuộc hội thoại | Mở phiên chat mới với AI Agent. | `F-01` | `Must-have` |
| Gửi câu hỏi / nhận phản hồi | Chat 2 chiều, hỗ trợ streaming câu trả lời. | `F-01` | `Must-have` |
| Lưu lịch sử hội thoại | Lưu/xem lại hội thoại & lịch trình đã chốt. | `F-03` | `Should-have` |
| Tiếp tục cuộc hội thoại cũ | Mở lại phiên để tinh chỉnh hoặc chạy chuyến đi. | `F-03` | `Should-have` |
| Xóa cuộc hội thoại | Cho phép người dùng xóa phiên/lịch sử (khi đã có lưu trữ). | `F-03` (mở rộng) | `Could-have` |
| Thu thập ngữ cảnh chuyến đi | AI hỏi gộp 1–2 lượt để đủ ngữ cảnh tối thiểu. | `F-02` | `Must-have` |

#### C. AI Agent

| Chức năng hệ thống | Mô tả MVP | Ánh xạ `F-*` / `BV-*` | Ưu tiên MVP |
| :--- | :--- | :--- | :--- |
| Phân tích Intent | Nhận diện: lập lịch, hỏi đáp, xử lý phát sinh, thuyết minh, xem video… | `F-01`, `BV-*` | `Must-have` |
| Trích xuất thông tin (slot filling) | Lấy điểm đến, thời lượng, ngân sách, solo/nhóm, vị trí, loại sự cố… | `F-02`, `F-14` | `Must-have` |
| Truy xuất Knowledge Base (RAG) | Địa điểm, thuyết minh, giờ/giá đã kiểm chứng. | `F-06`, `F-21`, `F-12` | `Must-have` |
| Gọi Tools | Bản đồ/địa điểm, khoảng cách/ETA, thời tiết, tìm video short, TTS (nếu bật). | `F-07`, `F-17`, `F-28`, `F-23` | `Must-have` (TTS = Should) |
| Quản lý Memory | Ngữ cảnh ngắn hạn trong phiên; nhớ lịch trình đã chốt khi đang đi. | `F-01`, `F-10`, `F-13` | `Must-have` |
| Tổng hợp câu trả lời | Sinh lịch trình, phương án thay thế, thuyết minh; gắn nhãn độ tin cậy. | `F-06`, `F-15`, `F-21`, `F-12` | `Must-have` |
| Tuân thủ business rules khi suy luận | Ngân sách, không tự ghi đè lịch, an toàn/thời tiết, video chỉ tham khảo. | `BR-02`–`BR-09` | `Must-have` |

**Tools Agent được phép gọi (MVP — sơ bộ cho Phase 2 thiết kế chi tiết):**

| Tool (logic) | Mục đích | Nghiệp vụ |
| :--- | :--- | :--- |
| `search_places` | Tìm địa điểm theo khu vực / loại hình / gu | `BV-03` |
| `get_place_details` | Giờ mở cửa, địa chỉ, ước tính chi phí | `BV-02`, `BV-05` |
| `estimate_travel_time` | Khoảng cách / ETA giữa các điểm | `BV-08` |
| `get_weather` | Thời tiết hiện tại / dự báo ngắn | `BV-07` |
| `search_short_videos` | Video short mới theo từ khóa địa điểm (YT ưu tiên) | `BV-06` |
| `retrieve_narration` | Lấy/sinh thuyết minh đã kiểm chứng từ KB | `BV-10` |
| `text_to_speech` | Đọc thuyết minh (optional) | `BV-10` |
| `update_itinerary` | Cập nhật lịch trình **chỉ sau** xác nhận người dùng | `BV-04`, `BV-09` |

#### D. Feedback Management

| Chức năng hệ thống | Mô tả MVP | Ánh xạ `F-*` | Ưu tiên MVP |
| :--- | :--- | :--- | :--- |
| Đánh giá câu trả lời / chuyến đi | Rating 1–5 + ghi chú ngắn. | `F-24`, `F-19` | `Should-have` |
| Báo cáo thông tin sai | Gắn cờ đóng cửa / sai giá / sai vị trí. | `F-25` | `Should-have` |
| Thu thập phản hồi cải thiện AI | Phục vụ KPI hài lòng và chỉnh prompt/KB (`U-04`). | `F-24`, `F-25`, `F-27` | `Should-have` |

#### E. Trip & Itinerary Management *(đặc thù Easy Travel)*

| Chức năng hệ thống | Mô tả MVP | Ánh xạ `F-*` | Ưu tiên MVP |
| :--- | :--- | :--- | :--- |
| Sinh & tinh chỉnh lịch trình | 1–3 phương án; chat chỉnh sửa; kiểm tra khả thi & ngân sách. | `F-06`–`F-09` | `Must-have` |
| Gợi ý video short theo điểm | 3–5 video tham khảo; deep-link; không chặn lập lịch nếu API lỗi. | `F-28`, `F-29` | `Should-have` / `Could-have` |
| Chốt & theo dõi chuyến đi | Kích hoạt trạng thái đang chạy; tiến độ; xử lý phát sinh có xác nhận. | `F-10`, `F-13`–`F-17` | `Must-have` |
| Vị trí có đồng thuận | GPS opt-in + chọn vị trí thủ công. | `F-18` | `Must-have` |
| Xuất lịch trình văn bản | Copy/share cho nhóm. | `F-11` | `Should-have` |
| Tóm tắt kết thúc chuyến | Điểm đã đi, chi phí vs ngân sách. | `F-19` | `Should-have` |

#### F. On-site Narration *(đặc thù Easy Travel)*

| Chức năng hệ thống | Mô tả MVP | Ánh xạ `F-*` | Ưu tiên MVP |
| :--- | :--- | :--- | :--- |
| Xác định điểm thuyết minh | GPS hoặc chọn thủ công. | `F-20` | `Must-have` |
| Thuyết minh văn bản ngắn | 150–300 từ / điểm nhấn lịch sử–văn hóa. | `F-21` | `Must-have` |
| Hỏi đáp tại chỗ | Q&A sâu trong ngữ cảnh địa điểm. | `F-22` | `Must-have` |
| Thuyết minh audio (TTS) | ~1–2 phút; cache bài phổ biến. | `F-23` | `Should-have` |

#### G. Lightweight Operations *(đặc thù Easy Travel —* `U-04`*)*

| Chức năng hệ thống | Mô tả MVP | Ánh xạ `F-*` | Ưu tiên MVP |
| :--- | :--- | :--- | :--- |
| Quản lý Knowledge Base tối giản | Import/cập nhật địa điểm & thuyết minh khu thí điểm. | `F-26` | `Must-have` |
| Quan sát Agent cơ bản | Log tool-calling, latency, cờ hallucination (vd. LangSmith). | `F-27` | `Should-have` |

### 4.1. Trong phạm vi (In-Scope)

> **Gợi ý mức độ ưu tiên (MoSCoW):** `Must-have` (Bắt buộc), `Should-have` (Nên có), `Could-have` (Có thì tốt).

#### Nhóm chức năng A: Hội thoại, phiên làm việc & hồ sơ sở thích

| Mã | Tên chức năng | Mô tả ngắn | Đối tượng sử dụng | Ưu tiên |
| :--- | :--- | :--- | :--- | :--- |
| `F-01` | Chat hội thoại với AI Agent | Tiếp nhận yêu cầu ngôn ngữ tự nhiên; duy trì ngữ cảnh hội thoại trong phiên (memory ngắn hạn). | `U-01`, `U-02`, `U-03` | `Must-have` |
| `F-02` | Thu thập ngữ cảnh tối thiểu | AI hỏi gộp tối đa 1–2 lượt để đủ điểm đến, thời lượng, ngân sách, hình thức đi (BR-01); nêu rõ giả định nếu dùng mặc định. | `U-01`, `U-02` | `Must-have` |
| `F-03` | Lưu / xem lại lịch sử hội thoại & lịch trình đã chốt | Người dùng mở lại phiên hoặc bản lịch trình đã lưu để tiếp tục tinh chỉnh hoặc chạy chuyến đi. | `U-01`, `U-02` | `Should-have` |
| `F-04` | Hồ sơ sở thích cơ bản | Lưu gu ăn uống / khám phá / mức chi tiêu để lần sau gợi ý nhanh hơn (có thể bỏ qua ở lần đầu). | `U-01`, `U-02` | `Could-have` |
| `F-05` | Đăng nhập / định danh nhẹ | MVP có thể dùng guest session + tùy chọn đăng nhập (email/OAuth) để đồng bộ lịch sử giữa thiết bị. | `U-01`, `U-02` | `Could-have` |

#### Nhóm chức năng B: AI Gợi ý & Lập lịch trình (Quy trình 1)

| Mã | Tên chức năng | Mô tả ngắn | Đối tượng sử dụng | Ưu tiên |
| :--- | :--- | :--- | :--- | :--- |
| `F-06` | Sinh 1–3 phương án lịch trình | Kết hợp ngữ cảnh người dùng + Knowledge Base / API địa điểm để tạo lịch theo ngày/khung giờ kèm dự trù chi phí. | `U-01`, `U-02`, `U-03` | `Must-have` |
| `F-07` | Kiểm tra khả thi thời gian & trạng thái địa điểm | Loại điểm đóng cửa; ước tính thời gian di chuyển hợp lý theo phương tiện giả định/người dùng (BR-03). | `U-01`, `U-02` | `Must-have` |
| `F-08` | Tuân thủ & cảnh báo ngân sách | Tổng chi phí ước tính ≤ ngân sách (sai số tối đa 10% kèm cảnh báo) (BR-02). | `U-01`, `U-02` | `Must-have` |
| `F-09` | Tinh chỉnh lịch trình qua chat | Thêm/bớt địa điểm, đổi khung giờ, ưu tiên an toàn/gần chỗ nghỉ cho đến khi người dùng hài lòng. | `U-01`, `U-02` | `Must-have` |
| `F-10` | Chốt lịch trình & kích hoạt theo dõi chuyến đi | Xác nhận bản chính thức, lưu trạng thái “đang chạy”, sẵn sàng cho Quy trình 2. | `U-01`, `U-02` | `Must-have` |
| `F-11` | Xuất / sao chép lịch trình dạng văn bản | Cho phép chia sẻ nhanh cho nhóm (MVP thay thế collaborative editing). | `U-02` | `Should-have` |
| `F-12` | Gắn nhãn độ tin cậy thông tin | Minh bạch nguồn / đánh dấu “tham khảo — cần kiểm tra tại chỗ” khi dữ liệu chưa xác minh (BR-06). | `U-01`, `U-02`, `U-03` | `Must-have` |
| `F-28` | Gợi ý video short mới theo địa điểm trong lịch trình | Sau khi sinh/tinh chỉnh phương án, kèm 3–5 video short mới nhất/liên quan (YouTube Shorts ưu tiên; TikTok, Facebook Reels khi khả dụng) cho điểm nổi bật: thumbnail/tiêu đề, nền tảng, thời gian đăng, deep-link mở app/web gốc. Người dùng xem để cảm nhận thực tế trước khi chốt; không tự host video; lỗi API không chặn lập lịch (BR-09). | `U-01`, `U-02`, `U-03` | `Should-have` |
| `F-29` | Làm mới / đổi bộ video gợi ý | Cho phép “xem video khác” hoặc lọc theo nền tảng (YouTube / TikTok / Facebook) trên một địa điểm đã có trong lịch trình. | `U-01`, `U-02` | `Could-have` |

#### Nhóm chức năng C: Đồng hành & xử lý phát sinh (Quy trình 2)

| Mã | Tên chức năng | Mô tả ngắn | Đối tượng sử dụng | Ưu tiên |
| :--- | :--- | :--- | :--- | :--- |
| `F-13` | Theo dõi tiến độ lịch trình đang chạy | Hiển thị chặng hiện tại / sắp tới; hỗ trợ nhắc khung giờ cơ bản. | `U-01`, `U-02` | `Must-have` |
| `F-14` | Báo cáo sự cố / đổi ý theo ngữ cảnh | Người dùng mô tả hoặc chọn tình huống (mưa, hết tiền, không thích điểm, mệt…) kèm vị trí/thời gian/ngân sách còn lại. | `U-01`, `U-02` | `Must-have` |
| `F-15` | Đề xuất 1–3 phương án thay thế nhanh | Sinh phương án khả thi (gần vị trí, đúng thời tiết/ngân sách) trong mục tiêu `< 15 giây`; kèm tác động chi phí/thời gian. | `U-01`, `U-02` | `Must-have` |
| `F-16` | Xác nhận trước khi ghi đè lịch trình | Chỉ cập nhật lịch trình còn lại sau khi người dùng chọn phương án (BR-04). | `U-01`, `U-02` | `Must-have` |
| `F-17` | Ưu tiên thời tiết & an toàn | Thay điểm ngoài trời khi thời tiết xấu; với sự cố khẩn cấp ưu tiên thông tin liên hệ hỗ trợ, không tư vấn y tế/pháp lý (BR-05). | `U-01`, `U-02` | `Must-have` |
| `F-18` | Vị trí GPS có đồng thuận + fallback thủ công | Chỉ đọc GPS khi được cấp quyền; nếu từ chối/yếu tín hiệu thì cho chọn/nhập vị trí thủ công (BR-08). | `U-01`, `U-02`, `U-03` | `Must-have` |
| `F-19` | Tóm tắt kết thúc chuyến đi | Tóm tắt điểm đã đi, chi phí ước tính vs ngân sách; thu thập đánh giá hữu ích (sao / feedback ngắn). | `U-01`, `U-02` | `Should-have` |

#### Nhóm chức năng D: Thuyết minh thông minh tại điểm đến (Quy trình 3)

| Mã | Tên chức năng | Mô tả ngắn | Đối tượng sử dụng | Ưu tiên |
| :--- | :--- | :--- | :--- | :--- |
| `F-20` | Xác định địa điểm thuyết minh | Tự động theo vị trí (khi có quyền) hoặc người dùng chọn/nhập thủ công. | `U-01`, `U-03` | `Must-have` |
| `F-21` | Thuyết minh văn bản ngắn | Nội dung ~150–300 từ, tập trung điểm nhấn lịch sử/văn hóa (BR-07); ưu tiên Knowledge Base đã kiểm chứng (BR-06). | `U-01`, `U-03` | `Must-have` |
| `F-22` | Hỏi đáp sâu tại chỗ | Người dùng hỏi thêm chi tiết; AI trả lời trong ngữ cảnh địa điểm hiện tại. | `U-01`, `U-03` | `Must-have` |
| `F-23` | Thuyết minh audio (TTS) | Đọc nội dung thuyết minh ~1–2 phút; cache bài phổ biến để giảm chi phí. | `U-01`, `U-03` | `Should-have` |

#### Nhóm chức năng E: Phản hồi người dùng & vận hành tối giản

| Mã | Tên chức năng | Mô tả ngắn | Đối tượng sử dụng | Ưu tiên |
| :--- | :--- | :--- | :--- | :--- |
| `F-24` | Thu thập đánh giá sau tương tác / sau chuyến | Rating ≥ 1–5 và ghi chú ngắn phục vụ KPI hài lòng ≥ 4.0/5. | `U-01`, `U-02`, `U-03`, `U-04` | `Should-have` |
| `F-25` | Báo cáo sai lệch địa điểm | Người dùng gắn cờ “đã đóng cửa / sai giá / sai vị trí” để ưu tiên sửa dữ liệu. | `U-01`, `U-04` | `Should-have` |
| `F-26` | Quản lý Knowledge Base thủ công tối giản | Founder cập nhật/import dữ liệu địa điểm & bài thuyết minh khu vực thí điểm (không cần admin console đầy đủ). | `U-04` | `Must-have` |
| `F-27` | Quan sát log Agent cơ bản | Theo dõi lỗi tool-calling, latency, hallucination flags phục vụ cải thiện prompt (có thể dùng công cụ sẵn có như LangSmith). | `U-04` | `Should-have` |

### 4.2. Ngoài phạm vi (Out-of-Scope)

*Liệt kê rõ những tính năng/nghiệp vụ KHÔNG làm trong giai đoạn hiện tại để tránh phình phạm vi (scope creep).*

| Hạng mục | Lý do loại trừ | Dự kiến giai đoạn sau |
| :--- | :--- | :--- |
| Thanh toán / cổng ngân hàng / ví điện tử | MVP chỉ tư vấn & điều phối; tránh phức tạp pháp lý–kế toán và chi phí vận hành. | `Phase 2+` |
| Đặt vé máy bay, khách sạn, tour, nhà hàng (sàn OTA) | Ngoài vai trò sản phẩm đã chốt; phụ thuộc đối tác & hoa hồng. | `Phase 2+` (deep-link / affiliate nếu cần) |
| Collaborative editing lịch trình realtime cho nhóm | MVP dùng xuất/sao chép văn bản (`F-11`); realtime tốn effort infra. | `Phase 2` |
| Đa ngôn ngữ (EN/… ) & đa quốc gia | Ràng buộc MVP: tiếng Việt + vài địa phương thí điểm VN để giữ sai lệch `< 5%`. | `Phase 2+` |
| Offline mode / dùng không Internet | Giả định có kết nối 4G/5G/Wi-Fi; sync offline phức tạp với Agent/tool. | `Phase 3` |
| Console quản trị đầy đủ (RBAC, CMS, analytics dashboard) | 1 Founder; ưu tiên KB thủ công + observability sẵn có. | `Phase 2` |
| Tư vấn y tế / pháp lý / cứu hộ chuyên sâu | BR-05: chỉ ưu tiên thông tin liên hệ hỗ trợ & khuyến cáo an toàn chung. | Không thuộc sản phẩm |
| Social feed vô hạn / cộng đồng review UGC tự sinh trong app | Tránh “biển thông tin”; MVP chỉ gợi ý **danh sách ngắn** video short có chọn lọc (`F-28`), deep-link ra nền tảng gốc — không xây mạng xã hội riêng. | `Phase 3` (nếu kiểm duyệt được) |
| Scrape / tải lại / phát lại video TikTok–Facebook–YouTube trái ToS | Rủi ro pháp lý & khóa API; chỉ dùng API/partner hợp lệ + link gốc. | Không thuộc sản phẩm |
| Dùng nội dung video MXH làm nguồn sự thật cho giá/giờ mở cửa | BR-06 / BR-09: sự thật vận hành lấy từ KB/API xác thực; video chỉ tham khảo trải nghiệm. | Giữ nguyên nguyên tắc |
| Theo dõi GPS liên tục nền / chia sẻ live location với người thân | Rủi ro riêng tư & pin; MVP chỉ dùng vị trí theo sự kiện khi được cấp quyền. | Cân nhắc `Phase 2` với opt-in rõ |
| Ứng dụng native store (iOS/Android) bắt buộc ở Phase 1 | Ưu tiên Web/Responsive hoặc PWA để ship nhanh. | `Phase 2` (wrapper / native) |

### 4.3. Yêu cầu phi chức năng (Non-Functional Requirements) — Phase 1.4
*Bám khung process 1.4; bổ sung Integration & Platforms vì đặc thù Agent + mobile travel.*

| Mã | Yêu cầu | Mô tả / tiêu chí MVP `Easy Travel` |
| :--- | :--- | :--- |
| `NFR-01` | **Performance** | Lập lịch trình hoàn chỉnh từ lúc đủ ngữ cảnh: trải nghiệm `< 5 phút`. Xử lý phát sinh: phản hồi hữu ích `< 15 giây`, hỗ trợ streaming. Thuyết minh văn bản (cache hit): ưu tiên `< 5 giây`; TTS có thể bất đồng bộ sau text. Gọi tool song song khi có thể (thời tiết + địa điểm + video). |
| `NFR-02` | **Scalability** | Phase 1 tối ưu cho tải thí điểm thấp–trung bình (cá nhân/nhóm nhỏ). Thiết kế stateless API + session/memory tách biệt để sau này scale ngang. Vector DB / cache có thể nâng cấp độc lập khi mở rộng địa phương. Không tối ưu multi-region ngay. |
| `NFR-03` | **Availability** | Mục tiêu uptime dịch vụ core (chat + lập lịch) ≥ `99%` trong giờ sử dụng thông thường ở giai đoạn thí điểm. Khi LLM/API bên thứ 3 lỗi: degrad gracefully (thông báo rõ, dùng cache/KB nếu có, không crash phiên). Video short (`F-28`) và TTS là best-effort — lỗi không làm gián đoạn luồng chính. |
| `NFR-04` | **Security & Privacy** | HTTPS bắt buộc. GPS / lịch sử di chuyển / ngân sách: thu thập tối thiểu, có đồng thuận, fallback thủ công (BR-08). Tách dữ liệu guest vs tài khoản (`F-05`). Không lưu thừa dữ liệu nhạy cảm; hỗ trợ xóa/xuất khi đã có tài khoản. Nội dung gợi ý/thuyết minh/video MXH mang tính tham khảo; có disclaimer. Tuân thủ nguyên tắc bảo vệ dữ liệu cá nhân tại Việt Nam. |
| `NFR-05` | **Accuracy** | Tỷ lệ địa điểm gợi ý sai lệch (đóng cửa, sai vị trí, vượt xa ngân sách) `< 5%` trong khu vực thí điểm. Ưu tiên KB/API đã xác thực cho giá/giờ/địa chỉ/sự kiện lịch sử (BR-06). Video MXH **không** dùng làm nguồn sự thật vận hành (BR-09). Gắn nhãn “tham khảo / cần kiểm tra tại chỗ” khi chưa xác minh. |
| `NFR-06` | **Reliability** | Xử lý lỗi tool/API ổn định: timeout, retry có giới hạn, fallback. `update_itinerary` chỉ chạy sau xác nhận người dùng (BR-04). Không tự suy đoán số liệu quan trọng. Log đủ để `U-04` truy vết lỗi Agent (`F-27`). |
| `NFR-07` | **Cost Optimization** | Kiểm soát chi phí LLM, embedding, TTS, Maps, YouTube Data API. Cache địa điểm / thuyết minh / kết quả video theo `(địa điểm, nền tảng)`. Giới hạn số lần tool-calling dư thừa mỗi lượt; prompt gọn; ưu tiên model/tier phù hợp tiếng Việt. |
| `NFR-08` | **Maintainability** | Kiến trúc tinh gọn, 1 Founder vận hành được: tách rõ Frontend / Backend / Agent / Tools / KB. Prompt & tool schema version được. Cập nhật KB thủ công đơn giản (`F-26`). Observability sẵn có (vd. LangSmith) thay vì tự xây dashboard lớn. |
| `NFR-09` | **Integration** *(bổ sung)* | LLM + Agent (tool calling, memory); RAG/Vector DB; API bản đồ/địa điểm + thời tiết; YouTube Data API cho short video (TikTok/Facebook chỉ khi API/partner hợp lệ); TTS optional; **không** thanh toán/OTA; **không** scrape MXH. |
| `NFR-10` | **Platforms** *(bổ sung)* | Web responsive mobile-first (có thể PWA); ngôn ngữ UI & hội thoại: **tiếng Việt**; ưu tiên smartphone khi đang đi. Native store app = Phase sau. |

---

## 5. Câu hỏi mở & Điểm cần làm rõ (Open Questions)

> Các mục dưới **không chặn đóng Phase 1**; cần ưu tiên chốt khi bắt đầu Phase 2 (design/chọn provider).

| STT | Câu hỏi / Vấn đề cần chốt | Người phụ trách | Trạng thái |
| :--- | :--- | :--- | :--- |
| 1 | Thành phố / khu vực thí điểm Phase 1 cụ thể là những đâu (ví dụ: Đà Lạt, Đà Nẵng, Hà Nội, Hội An…)? Độ phủ KB tối thiểu bao nhiêu điểm/địa phương? | Nguyễn Bá Quang Huy | `Closed` (2026-12-21): **Hà Nội**. Độ phủ KB tối thiểu: chưa chốt — quyết định trong feature `F-26` |
| 2 | MVP có bắt buộc đăng nhập từ đầu hay cho phép guest session trước, đăng nhập sau (`F-05`)? | Nguyễn Bá Quang Huy | `Open` |
| 3 | Nguồn dữ liệu địa điểm chính thức nào sẽ dùng (Google Places, OpenStreetMap, tự crawl/curate, kết hợp)? Ngân sách API/tháng dự kiến? | Nguyễn Bá Quang Huy | `Closed` (2026-12-21): **Goong Maps** (chính) + OpenStreetMap Nominatim/OSRM (dự phòng) — xem [map-integration.md](../map-integration.md). Ngân sách: tận dụng gói miễn phí |
| 4 | LLM & embedding provider ưu tiên cho MVP (OpenAI / Gemini / Claude / local) — cân bằng chi phí, độ trễ, chất lượng tiếng Việt? | Nguyễn Bá Quang Huy | `Closed` (2026-12-21): **Google Gemini** (Gemini API) cho cả LLM và embedding; model cụ thể chốt trong feature `F-01` / `KB-RAG` |
| 5 | TTS thuyết minh (`F-23`) có thuộc MVP release đầu hay để ngay sau khi text narration ổn định? | Nguyễn Bá Quang Huy | `Open` |
| 6 | Nhắc lịch theo thời gian thực (`F-13`) dùng push notification hay chỉ in-app khi người dùng mở app? | Nguyễn Bá Quang Huy | `Open` |
| 7 | Định dạng xuất lịch trình cho nhóm (`F-11`): plain text, Markdown, ảnh, hay link xem-only? | Nguyễn Bá Quang Huy | `Open` |
| 8 | Cách đo KPI “≥ 30% người dùng mở app trong lúc đang đi”: sự kiện analytics nào là đủ (mở phiên theo dõi, báo sự cố, nghe thuyết minh)? | Nguyễn Bá Quang Huy | `Open` |
| 9 | Chính sách lưu trữ & xóa dữ liệu vị trí / lịch sử chat: giữ bao lâu với guest vs user đã đăng nhập? | Nguyễn Bá Quang Huy | `Open` |
| 10 | Ranh giới “sự cố khẩn cấp”: danh sách số đường dây nóng / cơ sở y tế lấy từ nguồn nào và cập nhật ra sao? | Nguyễn Bá Quang Huy | `Open` |
| 11 | `F-28` Phase 1 chỉ YouTube Shorts trước, hay bắt buộc đủ 3 nền tảng (YouTube + TikTok + Facebook Reels) ngay từ đầu? | Nguyễn Bá Quang Huy | `Open` |
| 12 | Tiêu chí xếp video “mới & đáng xem”: sort theo ngày đăng trong N ngày gần nhất, kết hợp độ liên quan từ khóa, có lọc theo lượt xem/tương tác tối thiểu không? | Nguyễn Bá Quang Huy | `Open` |
| 13 | Hiển thị video: chỉ deep-link + thumbnail metadata, hay nhúng player in-app (YouTube iframe) — cân bằng UX vs ToS/quota? | Nguyễn Bá Quang Huy | `Open` |
