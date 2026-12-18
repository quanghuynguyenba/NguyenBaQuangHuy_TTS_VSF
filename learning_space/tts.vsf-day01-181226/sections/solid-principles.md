# Lộ trình & Ghi chú chi tiết: SOLID Principles

> **Mục tiêu:** Biết nhận diện code thiết kế chưa tốt, hiểu nguyên nhân và refactor thành code dễ mở rộng, bảo trì, kiểm thử — mà không rơi vào *over-engineering*.

---

## Tổng quan 5 nguyên tắc SOLID

| Chữ cái | Tên đầy đủ | Ý nghĩa cốt lõi |
| :--- | :--- | :--- |
| **S** | **Single Responsibility Principle** (Nguyên lý đơn nhiệm) | Một class chỉ nên có **một lý do** để thay đổi. |
| **O** | **Open/Closed Principle** (Nguyên lý đóng/mở) | Mở để **mở rộng**, đóng với việc **sửa đổi** code đang chạy ổn định. |
| **L** | **Liskov Substitution Principle** (Nguyên lý thay thế Liskov) | Class con phải **thay thế được** class cha mà không làm sai lệch hành vi/contract. |
| **I** | **Interface Segregation Principle** (Nguyên lý phân tách interface) | Không ép class phải implement những method mà nó **không sử dụng**. |
| **D** | **Dependency Inversion Principle** (Nguyên lý đảo ngược phụ thuộc) | Module cấp cao và cấp thấp đều phụ thuộc vào **abstraction** (interface), không phụ thuộc trực tiếp vào implementation cụ thể. |

### Phương pháp học từng nguyên tắc (6 bước)
1. **Concept:** Hiểu định nghĩa và mục đích.
2. **Problem:** Nhận diện vấn đề khi vi phạm nguyên tắc.
3. **Bad Code:** Phân tích ví dụ code C# chưa tốt.
4. **Refactoring:** Viết lại code theo SOLID.
5. **Real-world:** Áp dụng vào dự án `.NET`, `Automation Testing` (và `ĐiThôi`).
6. **Practice:** Thực hành và tự phản biện thiết kế.

### Liên hệ với Automation Testing (Ví dụ xuyên suốt)

| Nguyên tắc | Ứng dụng trong Automation Testing Framework |
| :--- | :--- |
| **SRP** | Tách riêng Test Data, Page Object / Action Logic, và Assertions |
| **OCP** | Mở rộng thêm Browser/Driver mới (Chrome, Firefox, Edge) mà không sửa test logic |
| **LSP** | Các Browser Driver (`ChromeDriver`, `FirefoxDriver`) thay thế nhau mượt mà qua `IWebDriver` |
| **ISP** | Tách interface riêng cho UI Testing, API Testing, Database Testing |
| **DIP** | Test Case phụ thuộc vào abstraction (`IApiClient`, `IBrowser`) thay vì khởi tạo cứng (`new`) |

> **Lưu ý quan trọng:** Đừng học SOLID theo kiểu học thuộc 5 định nghĩa. Khi nhìn một đoạn code, hãy tự hỏi:
> 1. Code này đang có vấn đề thiết kế gì?
> 2. Nguyên tắc SOLID nào đang bị vi phạm?
> 3. Vì sao đây là vấn đề?
> 4. Có nhất thiết phải refactor ngay không?
> 5. Refactor thế nào để không tạo ra *over-engineering*?

---

## Chi tiết 5 nguyên tắc theo thứ tự học đề xuất

### 1. SRP – Single Responsibility Principle (Nguyên lý đơn nhiệm)

#### Lý thuyết
- **Định nghĩa:** Một class (hoặc module/hàm) chỉ nên đảm nhận **một trách nhiệm duy nhất** và chỉ có **một lý do để thay đổi**.
- **Nhận diện "God Class" (vấn đề khi vi phạm):**
  - Class phình to hàng nghìn dòng, vừa xử lý nghiệp vụ, vừa validate dữ liệu, vừa gọi database, vừa gửi email/log.
  - Khi thay đổi format email hoặc đổi cách lưu DB, ta phải sửa vào chính file chứa logic nghiệp vụ → dễ phát sinh bug dây chuyền, khó viết Unit Test.

#### Ví dụ C#

**Bad Code (Vi phạm SRP — God Class):**
```csharp
public class OrderService
{
    public void CreateOrder(Order order)
    {
        // 1. Validate dữ liệu
        if (order.Items.Count == 0) throw new Exception("Empty order");

        // 2. Lưu xuống Database
        using var db = new SqlConnection("...");
        db.Execute("INSERT INTO Orders ...");

        // 3. Gửi email thông báo
        var smtp = new SmtpClient("smtp.example.com");
        smtp.Send("admin@shop.com", order.CustomerEmail, "Order Confirmed", "...");
    }
}
```

**Refactored (Tuân thủ SRP):**
```csharp
public class OrderService
{
    private readonly IOrderValidator _validator;
    private readonly IOrderRepository _repository;
    private readonly IEmailService _emailService;

    public OrderService(IOrderValidator validator, IOrderRepository repository, IEmailService emailService)
    {
        _validator = validator;
        _repository = repository;
        _emailService = emailService;
    }

    public void CreateOrder(Order order)
    {
        _validator.Validate(order);
        _repository.Save(order);
        _emailService.SendOrderConfirmation(order);
    }
}
```
- **Thực tế (`.NET` / `ĐiThôi`):** Trong module `Trips` của ĐiThôi, tách riêng `TripService` (điều phối), `ItineraryValidator` (kiểm tra quy tắc `BR-04`), và `TripRepository` (PostgreSQL).

---

### 2. OCP – Open/Closed Principle (Nguyên lý đóng/mở)

#### Lý thuyết
- **Định nghĩa:** *Software entities should be open for extension, but closed for modification.*
  - **Open for extension:** Dễ dàng thêm hành vi/tính năng mới.
  - **Closed for modification:** Không phải sửa đi sửa lại code cũ đang chạy ổn định (tránh regression bug).
- **Vấn đề khi vi phạm:** Dùng các chuỗi `if / else if` hoặc `switch` dài để kiểm tra loại đối tượng. Mỗi lần thêm một loại mới, lại phải mở file cũ ra sửa.

#### Ví dụ C#

**Bad Code (Vi phạm OCP — phải sửa `DiscountCalculator` mỗi khi thêm loại khách hàng):**
```csharp
public class DiscountCalculator
{
    public decimal Calculate(string customerType, decimal total)
    {
        if (customerType == "Regular") return total * 0.05m;
        if (customerType == "VIP") return total * 0.20m;
        // Muốn thêm "SuperVIP" -> phải mở file này ra sửa!
        return 0;
    }
}
```

**Refactored (Tuân thủ OCP bằng Abstraction / Polymorphism):**
```csharp
public interface IDiscountStrategy
{
    decimal Apply(decimal total);
}

public class RegularDiscount : IDiscountStrategy
{
    public decimal Apply(decimal total) => total * 0.05m;
}

public class VipDiscount : IDiscountStrategy
{
    public decimal Apply(decimal total) => total * 0.20m;
}

// Khi cần thêm SuperVIP -> chỉ cần tạo class mới, KHÔNG sửa DiscountCalculator!
public class DiscountCalculator
{
    public decimal Calculate(IDiscountStrategy strategy, decimal total)
    {
        return strategy.Apply(total);
    }
}
```
- **Thực tế (`Automation Testing`):** Khi muốn hỗ trợ thêm trình duyệt `Edge` hay `WebKit`, chỉ cần thêm class implement `IBrowserFactory` mà không cần sửa bộ test runner cũ.

---

### 3. LSP – Liskov Substitution Principle (Nguyên lý thay thế Liskov)

#### Lý thuyết
- **Định nghĩa:** Nếu `S` là lớp con của `T`, thì các đối tượng kiểu `T` trong chương trình có thể được **thay thế bằng đối tượng kiểu `S`** mà không làm hỏng tính đúng đắn hay hành vi mong đợi (contract) của chương trình.
- **Hiểu sâu về Inheritance & Contract:**
  - Kế thừa không chỉ là *"giống nhau về mặt khái niệm ngoài đời"* (ví dụ: Chim cánh cụt là một loài Chim, Hình vuông là Hình chữ nhật), mà phải **đúng về mặt hành vi (behavioral subtyping)**.
  - **Dấu hiệu vi phạm LSP:** Class con override method của class cha rồi ném ra `NotImplementedException` / `NotSupportedException`, hoặc làm yếu/sai lệch kết quả trả về so với cam kết của class cha.

#### Ví dụ C#

**Bad Code (Vi phạm LSP — `ReadOnlyFile` kế thừa `FileStorage` nhưng không hỗ trợ `Write`):**
```csharp
public class FileStorage
{
    public virtual string Read(string path) => "data";
    public virtual void Write(string path, string content) { /* ghi file */ }
}

public class ReadOnlyStorage : FileStorage
{
    public override void Write(string path, string content)
    {
        // Phá vỡ contract của FileStorage! Code gọi FileStorage.Write() sẽ bị crash
        throw new NotSupportedException("Cannot write to read-only storage!");
    }
}
```

**Refactored (Tuân thủ LSP — tách đúng contract thay vì ép kế thừa):**
```csharp
public interface IReadableStorage
{
    string Read(string path);
}

public interface IWritableStorage : IReadableStorage
{
    void Write(string path, string content);
}

public class ReadOnlyStorage : IReadableStorage
{
    public string Read(string path) => "data";
}

public class LocalFileStorage : IWritableStorage
{
    public string Read(string path) => "data";
    public void Write(string path, string content) { /* ghi file */ }
}
```
- **Thực tế:** Bất kỳ hàm nào chỉ cần đọc dữ liệu sẽ nhận `IReadableStorage` — truyền `ReadOnlyStorage` hay `LocalFileStorage` vào đều hoạt động an toàn 100%, không bao giờ bị crash bất ngờ.

---

### 4. ISP – Interface Segregation Principle (Nguyên lý phân tách interface)

#### Lý thuyết
- **Định nghĩa:** *Clients should not be forced to depend upon interfaces that they do not use.*
- **Vấn đề khi vi phạm ("Fat Interface"):** Tạo một interface khổng lồ chứa 10–20 method. Các class implement nó buộc phải viết những method rỗng hoặc `throw new NotImplementedException()` cho những tính năng chúng không có.
- **Giải pháp:** Chia interface lớn thành nhiều **interface nhỏ, đúng mục đích (role-based interfaces)**.

#### Ví dụ C#

**Bad Code (Vi phạm ISP — Fat Interface cho Testing):**
```csharp
public interface ITestHelper
{
    void ClickElement(string selector);   // Dùng cho UI Test
    void SendGetRequest(string url);      // Dùng cho API Test
    void ExecuteSql(string query);        // Dùng cho DB Test
}

// Class chuyên test API lại bị ép implement ClickElement và ExecuteSql!
public class ApiTestHelper : ITestHelper
{
    public void SendGetRequest(string url) { /* call API */ }
    public void ClickElement(string selector) => throw new NotImplementedException();
    public void ExecuteSql(string query) => throw new NotImplementedException();
}
```

**Refactored (Tuân thủ ISP — tách nhỏ interface):**
```csharp
public interface IUiTestHelper { void ClickElement(string selector); }
public interface IApiTestHelper { void SendGetRequest(string url); }
public interface IDbTestHelper { void ExecuteSql(string query); }

public class ApiTestHelper : IApiTestHelper
{
    public void SendGetRequest(string url) { /* call API */ }
}
```
- **Thực tế (`ĐiThôi`):** Trong `.NET Modular Monolith`, nếu module `Trips` chỉ cần đọc thông tin user từ module `Users`, chỉ expose `IUserReader` thay vì bắt `Trips` phụ thuộc vào cả `IUserManagement` (gồm tạo/xóa user, đổi mật khẩu...).

---

### 5. DIP – Dependency Inversion Principle (Nguyên lý đảo ngược phụ thuộc)

#### Lý thuyết
- **Định nghĩa:**
  1. Module cấp cao (chứa logic nghiệp vụ) **không nên phụ thuộc trực tiếp** vào module cấp thấp (chi tiết kỹ thuật như SQL, SMTP, HTTP). Cả hai nên phụ thuộc vào **Abstraction** (interface).
  2. Abstraction không nên phụ thuộc vào chi tiết; chi tiết phải phụ thuộc vào Abstraction.
- **Phân biệt 3 khái niệm hay nhầm:**
  - **DIP:** Nguyên lý thiết kế (phụ thuộc vào `interface`).
  - **IoC (Inversion of Control):** Cơ chế đảo ngược quyền kiểm soát việc tạo object (giao cho Framework/Container lo thay vì tự `new`).
  - **DI (Dependency Injection):** Kỹ thuật truyền dependency từ bên ngoài vào (thường qua Constructor) để hiện thực hóa DIP.

#### Ví dụ C# & Áp dụng DI trong `.NET`

**Bad Code (Vi phạm DIP — High-level `NotificationService` tự `new` Low-level `SmtpEmailSender`):**
```csharp
public class SmtpEmailSender
{
    public void Send(string message) { /* gửi qua SMTP */ }
}

public class NotificationService
{
    // Phụ thuộc cứng vào SmtpEmailSender -> Không thể mock để Unit Test, khó đổi sang SendGrid
    private readonly SmtpEmailSender _sender = new SmtpEmailSender();

    public void Notify(string message) => _sender.Send(message);
}
```

**Refactored (Tuân thủ DIP + Constructor Injection trong `.NET`):**
```csharp
// 1. Abstraction
public interface IMessageSender
{
    void Send(string message);
}

// 2. Low-level implementation phụ thuộc vào Abstraction
public class SmtpEmailSender : IMessageSender
{
    public void Send(string message) { /* gửi qua SMTP */ }
}

// 3. High-level module phụ thuộc vào Abstraction
public class NotificationService
{
    private readonly IMessageSender _sender;

    public NotificationService(IMessageSender sender) // Constructor Injection
    {
        _sender = sender;
    }

    public void Notify(string message) => _sender.Send(message);
}
```

**Đăng ký trong `.NET DI Container` (`Program.cs`):**
```csharp
builder.Services.AddScoped<IMessageSender, SmtpEmailSender>();
builder.Services.AddScoped<NotificationService>();
```
- **Lợi ích thực tế:**
  - Khi cần đổi từ `SmtpEmailSender` sang `SendGridSender`, chỉ đổi đúng 1 dòng cấu hình trong `Program.cs`.
  - Khi viết Unit Test cho `NotificationService`, chỉ cần truyền vào một `Mock<IMessageSender>` — test chạy trong vài mili-giây mà không gửi email thật.
  - **Trong `ĐiThôi`:** `.NET API` gọi Python Agent thông qua interface `IAgentGateway` → khi test module `Conversations` hay `Trips`, ta dễ dàng mock `IAgentGateway` mà không cần bật Python process hay tốn token LLM.

---

## Cheat Sheet: Dấu hiệu nhận biết nhanh

| Nếu thấy dấu hiệu này trong code... | Có thể đang vi phạm |
| :--- | :--- |
| Class dài hàng nghìn dòng, vừa xử lý nghiệp vụ vừa gọi DB/Email | **SRP** |
| Chuỗi `if / else if` hoặc `switch` theo `type` mọc dài mỗi lần thêm tính năng | **OCP** |
| Class con override rồi `throw new NotImplementedException()` | **LSP** |
| Interface quá to, class implement phải để trống nhiều method | **ISP** |
| Dùng từ khóa `new SqlRepository()` / `new HttpClient()` trực tiếp trong Service nghiệp vụ | **DIP** |

---

## Ứng dụng thực tế với dự án **ĐiThôi**

Dựa trên kiến trúc **Modular Monolith (.NET) + Python AI Agent** trong [architecture.md](../../working_space/DiThoi/docs/architecture.md), 5 nguyên tắc SOLID được áp dụng trực tiếp để giữ ranh giới module sạch và dễ mở rộng về sau:

### Bảng tổng hợp nhanh cho ĐiThôi

| Nguyên tắc | Ứng dụng cụ thể trong **ĐiThôi** | Lợi ích trực tiếp |
| :--- | :--- | :--- |
| **SRP** | Tách 5 module `.NET` (`Users`, `Trips`, `Conversations`, `KB`, `Feedback`) và tách `Orchestration` khỏi `Tools` bên Python | Sửa logic lịch trình không làm hỏng chat; test tool không cần gọi LLM |
| **OCP** | Thêm External Provider mới (Google Maps → Goong Maps, hoặc TTS provider mới) qua `interface` / `Protocol` | Đổi/thêm nhà cung cấp API mà không sửa code luồng chính của Agent/API |
| **LSP** | Mọi `IPlaceSearchProvider` hoặc `ITtsProvider` đều trả về cùng một contract chuẩn hóa (hoặc fallback rỗng an toàn, không crash đột ngột) | Thay thế provider thật bằng mock/fallback khi hết quota (`NFR-03`) mà hệ thống vẫn chạy ổn |
| **ISP** | Module `Users` chỉ expose `IUserPreferenceReader` cho `Trips` / `Conversations`, không expose toàn bộ `IUserAuthService` | Giảm phụ thuộc chéo giữa các module trong Modular Monolith |
| **DIP** | `.NET API` gọi Python Agent qua `IAgentGateway` (injected qua DI); `Trips` phụ thuộc `ITripRepository` | Unit test `.NET` không cần bật Python/DB; sau này tách module thành microservice dễ dàng |

---

### Ví dụ áp dụng trực tiếp trong ĐiThôi

#### 1. `SRP` + `ISP` giữa các module `.NET` (`Trips` ↔ `Users`)
Thay vì để `TripService` chọc thẳng vào bảng `Users` hoặc phụ thuộc vào một `IUserService` khổng lồ (chứa cả đăng ký, đăng nhập, đổi mật khẩu):
```csharp
// ISP: Chỉ tách đúng phần Trips cần đọc từ Users
public interface IUserPreferenceReader
{
    Task<UserPreferencesDto?> GetPreferencesAsync(Guid userId, CancellationToken ct);
}

// SRP: TripService chỉ lo điều phối nghiệp vụ lịch trình
public class TripService
{
    private readonly IUserPreferenceReader _userPrefs;
    private readonly IItineraryValidator _validator;
    private readonly ITripRepository _tripRepo;

    public TripService(
        IUserPreferenceReader userPrefs,
        IItineraryValidator validator,
        ITripRepository tripRepo)
    {
        _userPrefs = userPrefs;
        _validator = validator;
        _tripRepo = tripRepo;
    }
}
```

#### 2. `OCP` + `LSP` + `DIP` cho giao tiếp `.NET ↔ Python AI Agent` & External APIs
- **DIP:** Module `Conversations` không `new HttpClient()` gọi cứng URL Python ở khắp nơi, mà nhận `IAgentGateway` qua Constructor Injection.
  ```csharp
  public interface IAgentGateway
  {
      IAsyncEnumerable<AgentStreamChunk> StreamChatAsync(AgentChatRequest request, CancellationToken ct);
  }
  ```
- **OCP & LSP:** Khi nâng cấp từ bản gọi HTTP đồng bộ sang gRPC hoặc Queue (hoặc dùng `MockAgentGateway` khi chạy Unit Test / chế độ degrade `NFR-03`), bạn chỉ cần viết class mới implement `IAgentGateway` và đổi đăng ký trong `Program.cs` — toàn bộ `ConversationService` giữ nguyên không cần sửa, và `MockAgentGateway` thay thế hoàn toàn `HttpAgentGateway` mà không phá vỡ contract.
- **Bên phía Python AI Agent:** Áp dụng tương tự với các tool (`search_places`, `get_weather`, `text_to_speech`): định nghĩa interface/abstract class (`PlaceProvider`), để khi thêm nguồn dữ liệu mới (ví dụ thêm dữ liệu curate từ `KB / Places` kết hợp `Maps API`) không phải sửa lại logic orchestration của LangGraph.

---

## Mindmap tổng hợp: SOLID Principles

### 1. Sơ đồ trực quan (Mermaid)

```mermaid
flowchart LR
    ROOT["SOLID Principles (Thiết kế code dễ bảo trì & mở rộng)"]

    ROOT --> S["S - Single Responsibility"]
    ROOT --> O["O - Open/Closed"]
    ROOT --> L["L - Liskov Substitution"]
    ROOT --> I["I - Interface Segregation"]
    ROOT --> D["D - Dependency Inversion"]

    S --> S1["1 class = 1 trách nhiệm"]
    S --> S2["Tránh God Class"]
    S --> S3["ĐiThôi: Tách Validator / Service / Repo"]

    O --> O1["Mở rộng mới, không sửa code cũ"]
    O --> O2["Tránh if/else & switch dài"]
    O --> O3["ĐiThôi: Thêm Provider qua Interface"]

    L --> L1["Class con thay thế được class cha"]
    L --> L2["Không ném NotSupportedException"]
    L --> L3["ĐiThôi: MockProvider giữ đúng Contract"]

    I --> I1["Tách interface nhỏ, đúng vai trò"]
    I --> I2["Tránh Fat Interface"]
    I --> I3["ĐiThôi: IUserPreferenceReader thay vì cả IUserService"]

    D --> D1["Phụ thuộc Abstraction, không phụ thuộc new()"]
    D --> D2["Dùng Constructor Injection + DI Container"]
    D --> D3["ĐiThôi: .NET gọi Python qua IAgentGateway"]
```

### 2. Cấu trúc cây Top-Down (Dùng để dựng nhanh trong Xmind)

```text
[Central Topic] SOLID Principles
 ├── 1. S — Single Responsibility (SRP)
 │    ├── Nguyên tắc: 1 class = 1 lý do để thay đổi
 │    ├── Dấu hiệu vi phạm: God Class (ôm nghiệp vụ + DB + Email)
 │    ├── Giải pháp: Tách Validator, Service, Repository
 │    └── Thực tế (AutoTest & ĐiThôi): Tách Test Data/Logic/Assert; tách 5 module .NET
 │
 ├── 2. O — Open/Closed (OCP)
 │    ├── Nguyên tắc: Open for extension, Closed for modification
 │    ├── Dấu hiệu vi phạm: Chuỗi if/else hoặc switch mọc dài theo type
 │    ├── Giải pháp: Dùng Interface + Polymorphism (Strategy)
 │    └── Thực tế (AutoTest & ĐiThôi): Thêm Browser mới; thêm Maps/TTS Provider mới
 │
 ├── 3. L — Liskov Substitution (LSP)
 │    ├── Nguyên tắc: Class con thay thế class cha không làm hỏng hành vi
 │    ├── Dấu hiệu vi phạm: Override rồi throw NotImplementedException / NotSupportedException
 │    ├── Giải pháp: Thiết kế đúng Contract (tách IReadable / IWritable)
 │    └── Thực tế (AutoTest & ĐiThôi): Đổi Browser Driver; MockAgentGateway thay HttpAgentGateway
 │
 ├── 4. I — Interface Segregation (ISP)
 │    ├── Nguyên tắc: Không ép class implement method không dùng
 │    ├── Dấu hiệu vi phạm: Fat Interface chứa 10–20 method hỗn tạp
 │    ├── Giải pháp: Chia thành các Role-based Interfaces nhỏ gọn
 │    └── Thực tế (AutoTest & ĐiThôi): Tách UI/API/DB Test Helper; Trips chỉ đọc IUserPreferenceReader
 │
 └── 5. D — Dependency Inversion (DIP)
      ├── Nguyên tắc: Module cấp cao & thấp cùng phụ thuộc Abstraction
      ├── Dấu hiệu vi phạm: Dùng `new SqlRepo()` cứng bên trong Service
      ├── Giải pháp: Constructor Injection + .NET DI Container (AddScoped/AddSingleton)
      └── Thực tế (AutoTest & ĐiThôi): Test Case dùng IApiClient; .NET gọi Python qua IAgentGateway
```
