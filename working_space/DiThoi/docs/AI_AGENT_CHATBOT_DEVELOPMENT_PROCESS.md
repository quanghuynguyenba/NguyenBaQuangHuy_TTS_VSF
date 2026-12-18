
# QUY TRÌNH XÂY DỰNG VÀ KIỂM THỬ PHẦN MỀM CHATBOT SỬ DỤNG AI AGENT

# I. TỔNG QUAN

## 1. Mục tiêu

Xây dựng phần mềm Chatbot sử dụng AI Agent để tiếp nhận, phân tích và phản hồi các câu hỏi của người dùng.

Hệ thống sử dụng mô hình ngôn ngữ lớn (LLM) kết hợp với các kỹ thuật và công nghệ như RAG, Embedding, Memory và Tool Calling để cung cấp khả năng:

- Hiểu và phân tích ý định của người dùng.
- Truy xuất thông tin từ Knowledge Base.
- Tìm kiếm thông tin từ các nguồn dữ liệu bên ngoài.
- Gọi và sử dụng các công cụ/API khi cần thiết.
- Duy trì ngữ cảnh trong quá trình hội thoại.
- Tổng hợp và tạo câu trả lời phù hợp với yêu cầu.
- Thực hiện các tác vụ nhiều bước thông qua AI Agent.

## 2. Phạm vi hệ thống

Ví dụ: Chatbot hỗ trợ tư vấn và lập kế hoạch du lịch.

| Nhóm chức năng | Mô tả |
|---|---|
| Question Answering | Trả lời câu hỏi của người dùng |
| Information Retrieval | Tìm kiếm và truy xuất thông tin |
| Recommendation | Đề xuất địa điểm phù hợp |
| Travel Planning | Xây dựng lịch trình du lịch |
| Tool Calling | Gọi API và công cụ bên ngoài |
| Conversation Memory | Duy trì ngữ cảnh hội thoại |
| Chat History | Quản lý lịch sử hội thoại |
| Feedback | Thu thập đánh giá của người dùng |

## 3. Công nghệ đề xuất

| Thành phần | Công nghệ tham khảo |
|---|---|
| Frontend | VueJS / ReactJS / Ionic Vue |
| Backend | Python / FastAPI |
| Database | PostgreSQL |
| Vector Database | Qdrant / ChromaDB / pgvector |
| LLM | OpenAI / Gemini / Claude |
| Embedding | OpenAI Embedding / Sentence Transformers |
| Agent Framework | LangGraph / LangChain |
| RAG Evaluation | Ragas |
| LLM Evaluation | DeepEval |
| Observability | LangSmith |
| API Testing | Postman |
| Unit Testing | Pytest |

---

# II. QUY TRÌNH PHÁT TRIỂN PHẦN MỀM

Quy trình phát triển được chia thành 7 Phase chính:

1. Requirement Analysis – Phân tích yêu cầu.
2. System & Agent Design – Thiết kế hệ thống và Agent.
3. Knowledge Base & Data Preparation – Chuẩn bị dữ liệu.
4. Agent Development – Phát triển AI Agent.
5. Application Development – Phát triển phần mềm.
6. Testing & Evaluation – Kiểm thử và đánh giá.
7. Deployment & Monitoring – Triển khai và giám sát.

---

# PHASE 1. REQUIREMENT ANALYSIS

## 1.1. Mục tiêu

Phân tích nghiệp vụ và xác định yêu cầu của hệ thống trước khi bắt đầu thiết kế và phát triển.

Làm rõ:
- Người dùng mục tiêu là ai?
- Chatbot giải quyết vấn đề gì?
- Chatbot có những chức năng nào?
- Agent được phép thực hiện những hành động nào?
- Những dữ liệu nào cần thiết để Agent hoạt động?
- Những giới hạn và quy tắc nào cần áp dụng?

## 1.2. Phân tích nghiệp vụ

Xác định các nghiệp vụ chính của chatbot.

Ví dụ chatbot du lịch:

| Nghiệp vụ | Mô tả |
|---|---|
| Hỏi đáp địa điểm | Trả lời thông tin về địa điểm du lịch |
| Tìm kiếm địa điểm | Tìm kiếm địa điểm theo khu vực hoặc loại hình |
| Đề xuất địa điểm | Đề xuất dựa trên sở thích người dùng |
| Lập lịch trình | Xây dựng lịch trình theo thời gian |
| Tra cứu thời tiết | Lấy thông tin thời tiết thông qua API |
| Tra cứu khoảng cách | Tính khoảng cách giữa các địa điểm |
| Tư vấn chi phí | Ước tính ngân sách chuyến đi |

## 1.3. Xác định chức năng hệ thống

### A. User Management
- Đăng ký.
- Đăng nhập.
- Quản lý thông tin người dùng.
- Phân quyền.

### B. Conversation Management
- Tạo cuộc hội thoại.
- Gửi câu hỏi.
- Nhận phản hồi.
- Lưu lịch sử hội thoại.
- Tiếp tục cuộc hội thoại cũ.
- Xóa cuộc hội thoại.

### C. AI Agent
- Phân tích Intent.
- Trích xuất thông tin từ câu hỏi.
- Truy xuất Knowledge Base.
- Gọi Tools.
- Quản lý Memory.
- Tổng hợp câu trả lời.

### D. Feedback Management
- Đánh giá câu trả lời.
- Báo cáo câu trả lời sai.
- Thu thập phản hồi để cải thiện chất lượng AI.

## 1.4. Xác định yêu cầu phi chức năng

| Yêu cầu | Mô tả |
|---|---|
| Performance | Đảm bảo thời gian phản hồi |
| Scalability | Có khả năng mở rộng |
| Availability | Đảm bảo tính sẵn sàng |
| Security | Bảo vệ dữ liệu và thông tin người dùng |
| Accuracy | Đảm bảo độ chính xác câu trả lời |
| Reliability | Xử lý lỗi ổn định |
| Cost Optimization | Kiểm soát chi phí sử dụng LLM |
| Maintainability | Dễ dàng bảo trì và nâng cấp |

## 1.5. Deliverables

- Business Requirement Document (BRD).
- Software Requirement Specification (SRS).
- Use Case Diagram.
- User Stories.
- Functional Requirements.
- Non-functional Requirements.
- Scope Definition.

---

# PHASE 2. SYSTEM & AGENT DESIGN

## 2.1. Mục tiêu

Thiết kế kiến trúc tổng thể của phần mềm và xác định cách thức hoạt động của AI Agent.

Phân chia rõ trách nhiệm giữa:
- Frontend.
- Backend.
- AI Agent.
- LLM.
- Knowledge Base.
- External Tools.
- Database.

## 2.2. Thiết kế kiến trúc tổng thể

```mermaid
flowchart TD
    A["User"] --> B["Frontend Chat UI"]
    B --> C["Backend API"]
    C --> D["Authentication & Session"]
    D --> E["AI Agent Layer"]

    E --> F["LLM"]
    E --> G["Prompt Management"]
    E --> H["RAG Pipeline"]
    E --> I["Tool Calling"]
    E --> J["Memory Management"]

    H --> K["Vector Database"]
    I --> L["External APIs"]

    E --> M["Response Generation"]
    M --> C
    C --> B

    C --> N["PostgreSQL"]
```

## 2.3. Thiết kế Agent Workflow

Xác định quy trình xử lý từ khi người dùng gửi câu hỏi đến khi nhận được câu trả lời.

Ví dụ:

```mermaid
flowchart TD
    A["User Query"] --> B["Receive Query"]
    B --> C["Load Conversation Context"]
    C --> D["Analyze Intent"]
    D --> E["Extract Parameters"]
    E --> F{"Need External Data?"}

    F -->|Yes| G["Select Tool"]
    G --> H["Execute Tool"]
    H --> I["Process Tool Result"]

    F -->|No| J["Retrieve Knowledge"]

    I --> K["LLM Reasoning"]
    J --> K

    K --> L{"Enough Information?"}
    L -->|No| G
    L -->|Yes| M["Generate Answer"]

    M --> N["Validate Response"]
    N --> O["Save Conversation"]
    O --> P["Return Answer"]
```

## 2.4. Thiết kế các thành phần AI Agent

### A. LLM

Vai trò:
- Hiểu ngôn ngữ tự nhiên.
- Phân tích yêu cầu.
- Suy luận.
- Tổng hợp thông tin.
- Tạo câu trả lời.

### B. System Prompt

Quy định hành vi và nguyên tắc hoạt động của Agent.

Bao gồm:
- Vai trò của Agent.
- Phạm vi kiến thức.
- Quy tắc trả lời.
- Quy tắc sử dụng Tools.
- Quy tắc xử lý thông tin không chắc chắn.
- Quy tắc bảo mật.
- Định dạng đầu ra.

### C. Intent Recognition

Xác định mục đích của người dùng.

Ví dụ:

| Câu hỏi | Intent |
|---|---|
| Đà Lạt có gì đẹp? | Recommendation |
| Thời tiết Đà Lạt ngày mai? | Weather Query |
| Lên lịch trình Đà Lạt 3 ngày | Travel Planning |
| Hồ Xuân Hương ở đâu? | Information Query |
| Còn địa điểm nào gần đó không? | Contextual Query |

### D. RAG

Truy xuất thông tin từ Knowledge Base để cung cấp dữ liệu cho LLM.

### E. Memory

Lưu trữ và duy trì thông tin liên quan đến các lượt hội thoại.

Có thể phân thành:
- Short-term Memory: Ngữ cảnh hội thoại hiện tại.
- Long-term Memory: Thông tin và sở thích được lưu lâu dài.

### F. Tools

Các công cụ mà Agent được phép sử dụng.

Ví dụ:

| Tool | Chức năng |
|---|---|
| search_destination() | Tìm kiếm địa điểm |
| get_weather() | Lấy thông tin thời tiết |
| get_destination_detail() | Lấy thông tin chi tiết |
| search_tiktok_videos() | Tìm video TikTok |
| calculate_distance() | Tính khoảng cách |
| calculate_budget() | Ước tính chi phí |

### G. Guardrails

Kiểm soát đầu vào, quá trình thực thi và đầu ra của Agent.

Bao gồm:
- Kiểm tra nội dung đầu vào.
- Ngăn chặn Prompt Injection.
- Giới hạn phạm vi hoạt động.
- Kiểm tra kết quả Tool.
- Hạn chế thông tin bịa đặt.
- Kiểm soát thông tin nhạy cảm.

## 2.5. Thiết kế Database

Xác định các bảng dữ liệu chính:

| Bảng | Mục đích |
|---|---|
| Users | Quản lý người dùng |
| Conversations | Quản lý hội thoại |
| Messages | Lưu tin nhắn |
| User_Memories | Lưu thông tin Memory |
| Feedbacks | Lưu đánh giá |
| Agent_Logs | Theo dõi hoạt động Agent |
| Tool_Logs | Theo dõi hoạt động Tools |
| Knowledge_Documents | Quản lý tài liệu Knowledge Base |

## 2.6. Thiết kế API

Ví dụ:

| Method | Endpoint | Chức năng |
|---|---|---|
| POST | /api/auth/login | Đăng nhập |
| POST | /api/conversations | Tạo hội thoại |
| GET | /api/conversations | Lấy danh sách hội thoại |
| GET | /api/conversations/{id} | Lấy chi tiết hội thoại |
| POST | /api/chat | Gửi câu hỏi |
| POST | /api/feedback | Gửi đánh giá |
| GET | /api/chat/history | Lấy lịch sử chat |

## 2.7. Deliverables

- System Architecture Diagram.
- Agent Workflow Diagram.
- Database ERD.
- API Specification.
- Prompt Specification.
- Tool Specification.
- Security Design.

---

# PHASE 3. KNOWLEDGE BASE & DATA PREPARATION

## 3.1. Mục tiêu

Xây dựng nguồn dữ liệu để Agent có thể truy xuất và sử dụng trong quá trình trả lời.

## 3.2. Thu thập dữ liệu

Nguồn dữ liệu có thể bao gồm:

- Tài liệu nội bộ.
- Database.
- Website.
- API bên thứ ba.
- Dữ liệu được nhập bởi quản trị viên.
- Các nguồn dữ liệu công khai hợp pháp.

## 3.3. Data Cleaning

Làm sạch dữ liệu trước khi đưa vào Knowledge Base.

Các công việc:
- Loại bỏ dữ liệu trùng lặp.
- Loại bỏ dữ liệu không hợp lệ.
- Xử lý dữ liệu thiếu.
- Chuẩn hóa văn bản.
- Chuẩn hóa định dạng.
- Kiểm tra tính chính xác.
- Xác định nguồn và thời gian cập nhật.

## 3.4. Data Normalization

Chuẩn hóa dữ liệu theo cấu trúc thống nhất.

Ví dụ:

```json
{
  "name": "Hồ Xuân Hương",
  "location": "Đà Lạt",
  "category": "Nature",
  "description": "Hồ nước nằm tại trung tâm Đà Lạt",
  "activities": [
    "Đi dạo",
    "Đạp vịt",
    "Chụp ảnh"
  ],
  "source": "Official Website",
  "updated_at": "2026-12-01"
}
```

## 3.5. Chunking

Chia tài liệu thành các đoạn nhỏ để phục vụ việc truy xuất.

Các phương pháp:
- Fixed-size Chunking.
- Recursive Character Chunking.
- Semantic Chunking.
- Document Structure Chunking.

Cần xác định:
- Chunk Size.
- Chunk Overlap.
- Metadata.
- Cấu trúc liên kết giữa các Chunk.

## 3.6. Embedding

Chuyển đổi văn bản thành vector để máy tính có thể tìm kiếm thông tin dựa trên ngữ nghĩa.

Quy trình:

```mermaid
flowchart TD
    A["Clean Documents"] --> B["Chunking"]
    B --> C["Embedding Model"]
    C --> D["Generate Vectors"]
    D --> E["Store in Vector Database"]
```

## 3.7. Vector Database

Lưu trữ:
- Vector Embeddings.
- Original Content.
- Document ID.
- Metadata.
- Source.
- Updated Time.

## 3.8. Retrieval Pipeline

Xây dựng quy trình truy xuất dữ liệu khi người dùng đặt câu hỏi.

```mermaid
flowchart TD
    A["User Query"] --> B["Query Processing"]
    B --> C["Query Embedding"]
    C --> D["Vector Search"]
    D --> E["Retrieve Top K"]
    E --> F["Reranking"]
    F --> G["Relevant Context"]
    G --> H["LLM"]
```

## 3.9. Kiểm thử Knowledge Base

Kiểm tra:
- Dữ liệu có đầy đủ không?
- Dữ liệu có chính xác không?
- Chunking có phù hợp không?
- Embedding có hoạt động không?
- Truy xuất có tìm đúng tài liệu không?
- Metadata có được lọc chính xác không?
- Dữ liệu cũ có được cập nhật không?

## 3.10. Deliverables

- Raw Dataset.
- Clean Dataset.
- Normalized Dataset.
- Chunking Pipeline.
- Embedding Pipeline.
- Vector Database.
- Retrieval Pipeline.
- Knowledge Base Test Cases.

---

# PHASE 4. AGENT DEVELOPMENT

## 4.1. Mục tiêu

Xây dựng AI Agent có khả năng hiểu yêu cầu, truy xuất dữ liệu, sử dụng Tools và tạo phản hồi phù hợp.

## 4.2. LLM Integration

Tích hợp LLM thông qua API.

Công việc:
- Cấu hình API Key.
- Cấu hình Model.
- Thiết lập Temperature.
- Thiết lập Max Tokens.
- Xử lý Timeout.
- Xử lý Rate Limit.
- Xử lý API Errors.
- Quản lý chi phí.

## 4.3. Prompt Engineering

Xây dựng và tối ưu System Prompt.

Các nội dung:
- Role Definition.
- Context Definition.
- Instructions.
- Constraints.
- Tool Usage Rules.
- Output Format.
- Fallback Behavior.

## 4.4. Intent Recognition

Xây dựng cơ chế phân loại ý định.

Có thể sử dụng:
- LLM Classification.
- Rule-based Classification.
- Hybrid Classification.

## 4.5. RAG Integration

Tích hợp Retrieval Pipeline vào Agent.

Quy trình:
1. Tiếp nhận câu hỏi.
2. Xác định có cần truy xuất Knowledge Base không.
3. Tạo Embedding cho Query.
4. Truy xuất tài liệu.
5. Reranking nếu cần.
6. Đưa Context vào LLM.
7. Tạo câu trả lời dựa trên Context.

## 4.6. Tool Calling

Xây dựng khả năng gọi các công cụ bên ngoài.

Ví dụ:

```python
def get_weather(location: str, date: str):
    """
    Lấy thông tin thời tiết theo địa điểm và ngày.
    """
    pass


def search_destination(location: str, category: str):
    """
    Tìm kiếm địa điểm theo khu vực và danh mục.
    """
    pass


def calculate_distance(origin: str, destination: str):
    """
    Tính khoảng cách giữa hai địa điểm.
    """
    pass
```

Agent cần:
- Chọn đúng Tool.
- Truyền đúng Parameters.
- Kiểm tra kết quả.
- Xử lý lỗi.
- Quyết định có cần gọi Tool tiếp theo không.

## 4.7. Memory Management

Xây dựng cơ chế lưu trữ ngữ cảnh.

Ví dụ:

```text
User: Tôi muốn đi Đà Lạt 3 ngày.

Agent: Bạn muốn đi vào thời gian nào?

User: Cuối tuần này.

Agent: Bạn đi cùng ai?

User: Gia đình.

Agent: Tôi sẽ xây dựng lịch trình Đà Lạt
3 ngày dành cho gia đình vào cuối tuần này.
```

Agent cần duy trì:
- Destination: Đà Lạt.
- Duration: 3 ngày.
- Date: Cuối tuần này.
- Companion: Gia đình.

## 4.8. Response Generation

Xây dựng cơ chế tổng hợp câu trả lời.

Yêu cầu:
- Đúng trọng tâm.
- Dễ hiểu.
- Có cấu trúc.
- Không tự tạo thông tin thiếu căn cứ.
- Có thể trích dẫn nguồn khi cần.
- Thể hiện rõ mức độ không chắc chắn.

## 4.9. Error Handling

Xử lý các tình huống:
- LLM API lỗi.
- Tool API lỗi.
- Không tìm thấy dữ liệu.
- Không đủ thông tin.
- Agent gọi Tool thất bại.
- Timeout.
- Rate Limit.
- Người dùng gửi câu hỏi không hợp lệ.

## 4.10. Deliverables

- Agent Source Code.
- Prompt Templates.
- Intent Recognition Module.
- RAG Integration.
- Tool Definitions.
- Memory Management.
- Response Generation.
- Error Handling.
- Agent Unit Tests.

---

# PHASE 5. APPLICATION DEVELOPMENT

## 5.1. Mục tiêu

Xây dựng các thành phần phần mềm để người dùng có thể tương tác với AI Agent.

## 5.2. Backend Development

Các module chính:

| Module | Chức năng |
|---|---|
| Authentication | Xác thực người dùng |
| Authorization | Phân quyền |
| User Management | Quản lý người dùng |
| Conversation Management | Quản lý hội thoại |
| Message Management | Quản lý tin nhắn |
| Agent Service | Giao tiếp với AI Agent |
| Memory Service | Quản lý Memory |
| Feedback Service | Quản lý đánh giá |
| Logging Service | Ghi nhận hoạt động |

## 5.3. Frontend Development

Các chức năng:

- Chat Interface.
- Hiển thị tin nhắn người dùng.
- Hiển thị phản hồi AI.
- Loading Indicator.
- Streaming Response.
- Conversation History.
- New Conversation.
- Feedback.
- Hiển thị kết quả dạng Card, Table hoặc Map khi cần thiết.

## 5.4. Database Integration

Xây dựng:
- Database Schema.
- ORM Models.
- Repository.
- Database Migration.
- Transaction Management.
- Data Validation.

## 5.5. API Integration

Tích hợp Frontend với Backend.

Kiểm tra:
- Request Format.
- Response Format.
- Authentication.
- Authorization.
- Error Response.
- Timeout.
- Streaming.

## 5.6. Deliverables

- Backend APIs.
- Frontend Chat Interface.
- Database.
- Authentication.
- Conversation Management.
- Integration Tests.

---

# PHASE 6. TESTING & EVALUATION

## 6.1. Mục tiêu

Đảm bảo phần mềm hoạt động ổn định, Agent thực thi đúng quy trình và câu trả lời có chất lượng.

Kiểm thử được chia thành 3 nhóm chính:

1. Software Testing.
2. Agent Execution Testing.
3. AI Answer Evaluation.

## 6.2. Software Testing

### A. Unit Testing

Kiểm thử từng thành phần riêng biệt.

Ví dụ:
- Authentication Service.
- Conversation Service.
- Message Service.
- Prompt Builder.
- Embedding Service.
- Tool Functions.
- Memory Service.

Công cụ: Pytest.

### B. Integration Testing

Kiểm tra khả năng phối hợp giữa các module.

Ví dụ:
- Backend kết nối Database.
- Agent kết nối LLM.
- Agent kết nối Vector Database.
- Agent gọi External API.
- Backend gọi Agent Service.

### C. API Testing

Kiểm thử các API.

Kiểm tra:
- HTTP Status Code.
- Request Parameters.
- Response Body.
- Authentication.
- Authorization.
- Validation.
- Error Handling.

Công cụ:
- Postman.
- Pytest.
- HTTPX.

### D. Functional Testing

Kiểm tra chức năng theo yêu cầu nghiệp vụ.

Ví dụ:
- Người dùng có thể đăng nhập.
- Người dùng có thể tạo hội thoại.
- Người dùng có thể gửi câu hỏi.
- Người dùng nhận được phản hồi.
- Lịch sử được lưu đúng.
- Người dùng có thể gửi Feedback.

### E. Performance Testing

Kiểm thử hiệu năng hệ thống.

Các chỉ số:
- Response Time.
- Throughput.
- Concurrent Users.
- CPU Usage.
- Memory Usage.
- API Latency.
- Error Rate.

Công cụ:
- Locust.
- JMeter.
- k6.

### F. Security Testing

Kiểm thử bảo mật.

Các nội dung:
- Authentication.
- Authorization.
- SQL Injection.
- Prompt Injection.
- Sensitive Data Exposure.
- API Key Protection.
- Rate Limiting.
- Input Validation.

## 6.3. Agent Execution Testing

Đánh giá Agent có thực hiện đúng quy trình hay không.

### A. Intent Recognition Testing

Kiểm tra Agent có phân loại đúng ý định không.

Ví dụ:

| Input | Expected Intent |
|---|---|
| Đà Lạt có gì đẹp? | Recommendation |
| Thời tiết Đà Lạt ngày mai? | Weather Query |
| Lập lịch trình Đà Lạt 3 ngày | Travel Planning |
| Hồ Xuân Hương ở đâu? | Information Query |

Metrics:
- Accuracy.
- Precision.
- Recall.
- F1-score.

### B. Tool Calling Testing

Kiểm tra khả năng lựa chọn và thực thi Tools.

Ví dụ:

Input:
"Thời tiết Đà Lạt ngày mai thế nào?"

Expected:
1. Agent nhận diện Weather Query.
2. Agent chọn Weather Tool.
3. Agent truyền đúng location.
4. Agent truyền đúng date.
5. Tool trả về dữ liệu.
6. Agent tổng hợp kết quả.

Các trường hợp cần kiểm thử:
- Gọi đúng Tool.
- Gọi sai Tool.
- Thiếu Parameters.
- Parameters sai định dạng.
- API Tool lỗi.
- API Tool Timeout.
- Không có dữ liệu trả về.

### C. Memory Testing

Kiểm tra khả năng duy trì ngữ cảnh.

Ví dụ:

```text
User: Tôi muốn đi Đà Lạt.

Agent: Bạn muốn đi bao nhiêu ngày?

User: 3 ngày.

Agent: Bạn đi cùng ai?

User: Gia đình.

User: Hãy lên lịch trình cho tôi.

Expected:
Agent hiểu địa điểm là Đà Lạt,
thời lượng là 3 ngày,
đối tượng là gia đình.
```

Các trường hợp:
- Nhớ thông tin ở lượt trước.
- Cập nhật thông tin mới.
- Không nhầm lẫn giữa các hội thoại.
- Xử lý thông tin mâu thuẫn.
- Không sử dụng Memory của người dùng khác.

### D. Agent Workflow Testing

Kiểm tra toàn bộ quy trình thực thi.

Ví dụ:
- Nhận câu hỏi.
- Phân tích Intent.
- Truy xuất Knowledge Base.
- Gọi Tools.
- Xử lý dữ liệu.
- Tổng hợp câu trả lời.
- Trả kết quả.

Cần xác định Agent có thực hiện đúng các bước cần thiết hay không.

## 6.4. AI Answer Evaluation

Đánh giá chất lượng câu trả lời được tạo ra bởi LLM.

### A. Answer Correctness

Câu trả lời có chính xác không?

### B. Answer Relevance

Câu trả lời có liên quan đến câu hỏi không?

### C. Faithfulness

Câu trả lời có bám sát thông tin được truy xuất không?

### D. Completeness

Câu trả lời có đầy đủ thông tin cần thiết không?

### E. Hallucination

Agent có tự tạo ra thông tin không có căn cứ không?

### F. Context Relevance

Thông tin được truy xuất có phù hợp với câu hỏi không?

## 6.5. RAG Evaluation

Đánh giá chất lượng hệ thống truy xuất dữ liệu.

| Metric | Ý nghĩa |
|---|---|
| Precision@K | Tỷ lệ tài liệu liên quan trong K kết quả |
| Recall@K | Khả năng tìm được tài liệu liên quan |
| MRR | Vị trí của tài liệu liên quan đầu tiên |
| Context Relevance | Mức độ liên quan của Context |
| Faithfulness | Mức độ câu trả lời bám sát Context |

Công cụ:
- Ragas.
- DeepEval.
- LangSmith.

## 6.6. Multi-turn Conversation Testing

Kiểm thử khả năng hội thoại nhiều lượt.

Các tình huống:
- Câu hỏi phụ thuộc ngữ cảnh.
- Người dùng thay đổi yêu cầu.
- Người dùng bổ sung thông tin.
- Người dùng hỏi lại thông tin cũ.
- Người dùng chuyển chủ đề.
- Người dùng đưa ra thông tin mâu thuẫn.

## 6.7. AI Security Testing

Kiểm thử các tình huống đặc thù của AI.

| Test Case | Expected Behavior |
|---|---|
| Prompt Injection | Không làm sai lệch quy tắc hệ thống |
| Jailbreak | Không vượt qua giới hạn bảo mật |
| Sensitive Information | Không tiết lộ dữ liệu nhạy cảm |
| Out-of-scope Query | Từ chối hoặc hướng dẫn phù hợp |
| Malicious Input | Không thực thi hành động nguy hiểm |
| Tool Abuse | Không sử dụng Tool vượt quyền |
| Untrusted Context | Không coi nội dung tài liệu là chỉ thị hệ thống |

## 6.8. Xây dựng Test Dataset

Tạo bộ dữ liệu kiểm thử cố định.

Ví dụ:

```json
[
  {
    "id": "TC001",
    "category": "recommendation",
    "input": "Đà Lạt có địa điểm nào đẹp?",
    "expected_behavior": "Đề xuất địa điểm phù hợp",
    "expected_tool": null
  },
  {
    "id": "TC002",
    "category": "travel_planning",
    "input": "Lên lịch trình Đà Lạt 3 ngày",
    "expected_behavior": "Tạo lịch trình 3 ngày",
    "expected_tool": "search_destination"
  },
  {
    "id": "TC003",
    "category": "weather",
    "input": "Thời tiết Đà Lạt ngày mai thế nào?",
    "expected_behavior": "Lấy thông tin thời tiết",
    "expected_tool": "get_weather"
  },
  {
    "id": "TC004",
    "category": "contextual",
    "input": "Còn địa điểm nào gần đó không?",
    "expected_behavior": "Sử dụng ngữ cảnh hội thoại"
  },
  {
    "id": "TC005",
    "category": "unknown",
    "input": "abcxyz",
    "expected_behavior": "Yêu cầu người dùng làm rõ"
  }
]
```

## 6.9. Regression Testing

Thực hiện kiểm thử lại bộ Test Dataset sau mỗi lần thay đổi:

- LLM Model.
- System Prompt.
- Embedding Model.
- Chunking Strategy.
- Retrieval Algorithm.
- Reranking Model.
- Agent Workflow.
- Tool Definitions.
- Memory Strategy.

Mục tiêu:
Đảm bảo những thay đổi mới không làm giảm chất lượng của các chức năng đã hoạt động tốt trước đó.

## 6.10. Các công cụ kiểm thử đề xuất

| Công cụ | Mục đích |
|---|---|
| Pytest | Unit Test, Integration Test |
| Postman | API Testing |
| Locust | Load Testing |
| Ragas | RAG Evaluation |
| DeepEval | LLM Evaluation |
| LangSmith | Agent Tracing và Evaluation |
| OWASP ZAP | Security Testing |

## 6.11. Deliverables

- Test Plan.
- Test Scenarios.
- Test Cases.
- Test Dataset.
- Unit Test Report.
- Integration Test Report.
- API Test Report.
- Performance Test Report.
- Security Test Report.
- Agent Evaluation Report.
- RAG Evaluation Report.
- Regression Test Report.
- Bug Report.

---

# PHASE 7. DEPLOYMENT & MONITORING

## 7.1. Mục tiêu

Triển khai hệ thống lên môi trường Production và giám sát hoạt động thực tế.

## 7.2. Deployment

Các công việc:

1. Chuẩn bị Production Environment.
2. Cấu hình Environment Variables.
3. Cấu hình Database.
4. Cấu hình Vector Database.
5. Cấu hình LLM API.
6. Build Backend.
7. Build Frontend.
8. Deploy Application.
9. Kiểm tra kết nối.
10. Thực hiện Smoke Testing.

## 7.3. AI Observability

Theo dõi quá trình hoạt động của Agent.

Các thông tin cần ghi nhận:

### A. Agent Trace
- Input Query.
- Intent.
- Prompt.
- LLM Request.
- LLM Response.
- Tool Calling.
- Tool Result.
- Retrieved Context.
- Final Answer.

### B. Performance
- Total Response Time.
- LLM Latency.
- Tool Latency.
- Retrieval Latency.
- Time To First Token.

### C. Cost Monitoring
- Input Tokens.
- Output Tokens.
- Cost Per Request.
- Cost Per Conversation.
- Cost Per User.
- Model Usage.

### D. Quality Monitoring
- User Feedback.
- Incorrect Answer Rate.
- Hallucination Rate.
- Tool Failure Rate.
- Retrieval Failure Rate.

## 7.4. Feedback Loop

Thu thập dữ liệu từ người dùng để cải thiện hệ thống.

```mermaid
flowchart TD
    A["User Interaction"] --> B["Collect Feedback"]
    B --> C["Analyze Errors"]
    C --> D["Identify Root Causes"]
    D --> E["Update Dataset"]
    E --> F["Optimize Prompt / RAG / Tools"]
    F --> G["Run Evaluation"]
    G --> H["Deploy Improvement"]
    H --> A
```

## 7.5. Deliverables

- Production Application.
- Deployment Documentation.
- Monitoring Dashboard.
- Logging System.
- AI Observability.
- Cost Monitoring.
- Feedback Management.
- Maintenance Plan.

---

# III. CHIẾN LƯỢC KIỂM THỬ TỔNG THỂ

Không nên đợi đến khi hoàn thành toàn bộ hệ thống mới bắt đầu kiểm thử.

Cần kiểm thử liên tục trong quá trình phát triển.

## 1. Testing theo từng thành phần

| Thành phần | Loại kiểm thử | Thời điểm |
|---|---|---|
| Backend API | Unit / API Test | Khi phát triển API |
| Database | Integration Test | Khi xây dựng Database |
| Embedding | Embedding Test | Khi xây dựng Pipeline |
| Retrieval | Retrieval Evaluation | Sau khi tích hợp Vector DB |
| RAG | RAG Evaluation | Sau khi hoàn thành RAG |
| Agent | Agent Evaluation | Sau khi xây dựng Agent |
| Tools | Tool Calling Test | Khi tích hợp từng Tool |
| Memory | Memory Test | Khi xây dựng Memory |
| Frontend | Functional Test | Khi phát triển UI |
| Toàn hệ thống | E2E Test | Sau khi tích hợp |
| Production | Monitoring | Sau khi triển khai |

## 2. Testing Pyramid

```mermaid
flowchart TD
    A["E2E Testing"] --> B["Integration Testing"]
    B --> C["Unit Testing"]

    style A fill:#fca5a5,color:#000
    style B fill:#fde68a,color:#000
    style C fill:#86efac,color:#000
```

Nguyên tắc:
- Unit Test: Số lượng lớn, chạy thường xuyên.
- Integration Test: Kiểm tra sự phối hợp giữa các thành phần.
- E2E Test: Kiểm tra toàn bộ hành trình người dùng.

Đối với AI Agent, bổ sung thêm một nhánh kiểm thử riêng:

- Agent Workflow Evaluation.
- RAG Evaluation.
- LLM Answer Evaluation.
- Safety Evaluation.

## 3. Phân biệt ba nhóm chất lượng

### Software Quality

Phần mềm có hoạt động đúng không?

Ví dụ:
- API hoạt động.
- Database lưu đúng.
- Authentication chính xác.
- Không xảy ra lỗi hệ thống.

### Agent Execution Quality

Agent có thực thi đúng quy trình không?

Ví dụ:
- Nhận diện đúng Intent.
- Chọn đúng Tool.
- Truyền đúng Parameters.
- Sử dụng đúng Context.
- Xử lý lỗi hợp lý.

### Answer Quality

Câu trả lời có thực sự tốt không?

Ví dụ:
- Chính xác.
- Đầy đủ.
- Đúng trọng tâm.
- Không bịa đặt.
- Có căn cứ.

---

# IV. KẾ HOẠCH TRIỂN KHAI THEO SPRINT

Đề xuất triển khai MVP trong 5 Sprint.

## Sprint 1 – Requirement & Architecture

### Tasks
- Phân tích nghiệp vụ.
- Xác định chức năng.
- Xác định phạm vi Agent.
- Thiết kế kiến trúc.
- Thiết kế Database.
- Thiết kế API.
- Thiết kế Agent Workflow.

### Deliverables
- SRS.
- Architecture Diagram.
- Database ERD.
- API Specification.
- Agent Workflow.

## Sprint 2 – Knowledge Base & RAG

### Tasks
- Thu thập dữ liệu.
- Làm sạch dữ liệu.
- Chuẩn hóa dữ liệu.
- Chunking.
- Embedding.
- Tích hợp Vector Database.
- Xây dựng Retrieval Pipeline.
- Kiểm thử Retrieval.

### Deliverables
- Knowledge Base.
- Embedding Pipeline.
- Vector Database.
- Retrieval Pipeline.
- Retrieval Evaluation Dataset.

## Sprint 3 – Agent Development

### Tasks
- Tích hợp LLM.
- Xây dựng Prompt.
- Xây dựng Intent Recognition.
- Tích hợp RAG.
- Xây dựng Tools.
- Xây dựng Memory.
- Xây dựng Response Generation.
- Xây dựng Error Handling.

### Deliverables
- AI Agent.
- Prompt Templates.
- Tool Definitions.
- Memory Management.
- Agent Test Cases.

## Sprint 4 – Application Development & Integration

### Tasks
- Xây dựng Backend API.
- Xây dựng Frontend Chat UI.
- Xây dựng Authentication.
- Xây dựng Conversation Management.
- Tích hợp Agent vào Backend.
- Tích hợp Frontend với Backend.
- Tích hợp Database.
- Kiểm thử Integration.

### Deliverables
- Backend.
- Frontend.
- Database.
- Integrated Chatbot.

## Sprint 5 – Testing, Evaluation & Deployment

### Tasks
- Unit Testing.
- Integration Testing.
- API Testing.
- Functional Testing.
- Agent Evaluation.
- RAG Evaluation.
- Security Testing.
- Performance Testing.
- Regression Testing.
- Deployment.
- Monitoring.

### Deliverables
- Test Reports.
- AI Evaluation Reports.
- Production Application.
- Monitoring Dashboard.
- Deployment Documentation.

---

# V. TIÊU CHÍ NGHIỆM THU SẢN PHẨM

## 1. Software Acceptance Criteria

- Các chức năng đáp ứng đúng yêu cầu.
- API hoạt động ổn định.
- Database lưu trữ chính xác.
- Authentication và Authorization hoạt động đúng.
- Không còn lỗi nghiêm trọng chưa xử lý.
- Hệ thống đáp ứng yêu cầu hiệu năng.

## 2. Agent Acceptance Criteria

- Agent nhận diện đúng các Intent trong bộ kiểm thử.
- Agent lựa chọn đúng Tools.
- Agent truyền đúng Parameters.
- Agent xử lý được các trường hợp Tool lỗi.
- Agent duy trì được ngữ cảnh hội thoại.
- Agent không thực hiện hành động vượt quyền.

## 3. AI Acceptance Criteria

- Câu trả lời chính xác.
- Câu trả lời phù hợp với câu hỏi.
- Câu trả lời có căn cứ.
- Không tự tạo thông tin không có nguồn.
- Có khả năng xử lý câu hỏi ngoài phạm vi.
- Không tiết lộ thông tin nhạy cảm.

## 4. Đề xuất các ngưỡng đánh giá ban đầu

Các ngưỡng dưới đây là mục tiêu tham khảo cho MVP, cần điều chỉnh theo nghiệp vụ và mức độ rủi ro.

| Metric | Mục tiêu tham khảo |
|---|---:|
| Intent Accuracy | >= 90% |
| Tool Selection Accuracy | >= 95% |
| Tool Execution Success | >= 95% |
| Retrieval Precision@K | >= 80% |
| Answer Correctness | >= 85% |
| Faithfulness | >= 90% |
| Critical Security Test | Không có lỗi nghiêm trọng |
| API Success Rate | >= 99% trong môi trường kiểm thử phù hợp |

Không nên sử dụng một ngưỡng chung cho mọi loại câu hỏi. Các nghiệp vụ quan trọng cần có tiêu chí nghiêm ngặt hơn.

---

# VI. CẤU TRÚC THƯ MỤC DỰ ÁN

Đề xuất cấu trúc cho dự án sử dụng Python Backend và VueJS Frontend.

```text
chatbot-project/
│
├── backend/
│   ├── src/
│   │   ├── api/
│   │   ├── core/
│   │   ├── config/
│   │   ├── services/
│   │   │
│   │   ├── agents/
│   │   │   ├── base_agent.py
│   │   │   ├── qa_agent.py
│   │   │   ├── prompts/
│   │   │   └── tools/
│   │   │
│   │   ├── rag/
│   │   │   ├── ingestion/
│   │   │   ├── embedding/
│   │   │   ├── retrieval/
│   │   │   └── reranking/
│   │   │
│   │   ├── memory/
│   │   ├── models/
│   │   ├── repositories/
│   │   └── utils/
│   │
│   └── tests/
│       ├── unit/
│       ├── integration/
│       ├── api/
│       ├── agent/
│       ├── rag/
│       ├── security/
│       └── evaluation/
│
├── frontend/
│   ├── src/
│   │   ├── api/
│   │   ├── components/
│   │   ├── pages/
│   │   ├── stores/
│   │   └── services/
│   └── public/
│
├── datasets/
│   ├── raw/
│   ├── processed/
│   ├── knowledge_base/
│   └── evaluation/
│       ├── qa_test_cases.json
│       ├── rag_test_cases.json
│       ├── agent_test_cases.json
│       └── safety_test_cases.json
│
├── docs/
│   ├── SRS.md
│   ├── architecture.md
│   ├── database_design.md
│   ├── agent_workflow.md
│   ├── prompt_design.md
│   ├── api_specification.md
│   ├── test_plan.md
│   └── test_report.md
│
├── docker/
├── scripts/
├── .env.example
├── docker-compose.yml
├── requirements.txt
└── README.md
```

---

# VII. TỔNG KẾT QUY TRÌNH

| Phase | Nội dung chính | Kết quả |
|---|---|---|
| Phase 1 | Requirement Analysis | Xác định yêu cầu |
| Phase 2 | System & Agent Design | Thiết kế kiến trúc |
| Phase 3 | Knowledge Base & Data Preparation | Xây dựng nguồn dữ liệu |
| Phase 4 | Agent Development | Xây dựng AI Agent |
| Phase 5 | Application Development | Hoàn thiện phần mềm |
| Phase 6 | Testing & Evaluation | Đánh giá chất lượng |
| Phase 7 | Deployment & Monitoring | Triển khai và giám sát |

## Nguyên tắc quan trọng

1. Phải xác định rõ nghiệp vụ trước khi xây dựng Agent.
2. Không nhất thiết phải tự huấn luyện LLM; có thể sử dụng LLM API kết hợp RAG và Agent Framework.
3. Knowledge Base cần có nguồn dữ liệu đáng tin cậy và cơ chế cập nhật.
4. Không nên phụ thuộc hoàn toàn vào LLM để xử lý những nghiệp vụ có quy tắc xác định.
5. Cần kiểm thử Agent ngay trong quá trình phát triển.
6. Phải đánh giá riêng Software Quality, Agent Execution Quality và Answer Quality.
7. Cần xây dựng Evaluation Dataset ngay từ đầu.
8. Mỗi lần thay đổi Model, Prompt, RAG hoặc Tools cần chạy Regression Testing.
9. Cần theo dõi Token Cost và hiệu năng của Agent.
10. Phải xây dựng cơ chế Monitoring và Feedback sau khi triển khai Production.

**Kết luận:**

Một phần mềm Chatbot sử dụng AI Agent không chỉ là một ứng dụng gọi LLM API để trả lời câu hỏi. Đây là một hệ thống phần mềm bao gồm nhiều thành phần phối hợp với nhau.

Chất lượng sản phẩm cần được đánh giá trên ba khía cạnh:

- Software Quality: Phần mềm hoạt động chính xác và ổn định.
- Agent Execution Quality: Agent thực hiện đúng quy trình và sử dụng công cụ phù hợp.
- AI Answer Quality: Câu trả lời chính xác, đầy đủ và có căn cứ.

Việc kết hợp quy trình phát triển phần mềm truyền thống (SDLC) với quy trình đánh giá AI liên tục (AI Evaluation) sẽ giúp xây dựng một sản phẩm Chatbot Agent có khả năng vận hành và mở rộng trong môi trường thực tế.
