# 10 Design Patterns Thiết Yếu & Ứng Dụng Thực Tế

> **Nguyên tắc vàng:** Design Patterns **không phải** danh sách kỹ thuật bắt buộc phải nhồi nhét vào code. Nếu code đơn giản, rõ ràng và dễ bảo trì mà không cần Pattern thì **không nên** cố đưa Pattern vào (tránh *over-engineering*).

---

## 1. Tổng quan 3 nhóm Design Patterns

| Nhóm | Mục đích chính | Các Pattern trọng tâm |
| :--- | :--- | :--- |
| **Creational** (Khởi tạo) | Giải quyết bài toán **tạo object** sao cho giảm phụ thuộc cứng (`new`) và tăng tính linh hoạt. | `Singleton`, `Factory Method`, `Builder` |
| **Structural** (Cấu trúc) | Giải quyết bài toán **tổ chức, kết nối và mở rộng** các class/object với nhau. | `Adapter`, `Decorator`, `Facade` |
| **Behavioral** (Hành vi) | Giải quyết bài toán **giao tiếp, phân chia trách nhiệm và điều phối hành vi** giữa các object. | `Strategy`, `Observer`, `Command`, `State` |

---

## 2. Chi tiết 10 Patterns

### Nhóm 1 — Creational Patterns (Khởi tạo)

#### 1. Singleton
- **Lý thuyết:** Đảm bảo một class chỉ có **duy nhất một instance** trong suốt vòng đời ứng dụng và cung cấp một điểm truy cập toàn cục (global access point) tới instance đó.
  - *Hình dung đơn giản:* Giống như cả văn phòng dùng chung **1 chiếc máy in duy nhất** thay vì mỗi người tự mua 1 máy riêng (`new Printer()`).
  - *Duy nhất một instance:* Class khóa `private constructor` để bên ngoài không tự `new` được; lần gọi đầu tiên mới tạo object, các lần sau luôn trả về **chính object cũ đó** trong RAM.
  - *Global access point:* Mọi nơi trong project đều có thể gọi qua cùng một cửa để lấy đúng object đó dùng chung.
  ```csharp
  public class AppConfig
  {
      private static AppConfig? _instance;
      private AppConfig() { } // Khóa lại, bên ngoài không thể gọi new AppConfig()

      public static AppConfig GetInstance()
      {
          if (_instance == null)
              _instance = new AppConfig(); // Chỉ tạo đúng 1 lần đầu tiên
          return _instance;                // Các lần sau trả về đúng object này
      }
  }
  // AppConfig.GetInstance() == AppConfig.GetInstance() -> TRUE (cùng 1 object)
  ```
  > *Lưu ý `.NET`:* Không cần tự viết `GetInstance()` thủ công, chỉ cần đăng ký `builder.Services.AddSingleton<AppConfig>();` trong DI Container.
- **Khi nào nên ứng dụng:**
  - Cần chia sẻ tài nguyên dùng chung, không đổi theo từng user và tốn kém khi khởi tạo: Connection Pool, Configuration Manager, Logger, Cache client.
- **Khi nào KHÔNG nên ứng dụng:**
  - Khi cần lưu **trạng thái thay đổi theo từng user/request** (ví dụ: nếu lưu lịch trình của User A vào Singleton, User B mở app lên cũng sẽ thấy lịch trình của User A!).
  - Khi làm code khó viết Unit Test (do global state khó mock).
- **Ứng dụng vào ĐiThôi:**
  - Dùng DI Singleton cho `VectorDBClient`, `RedisCacheClient`, hoặc `AppConfig` (cấu hình API keys, model settings). **Tuyệt đối không** dùng Singleton để lưu `ConversationContext` hay `TripState` của từng người dùng.

---

#### 2. Factory Method
- **Lý thuyết:** Đóng gói logic khởi tạo object vào một hàm/class riêng (Factory), để lớp con hoặc factory quyết định trả về implementation cụ thể nào dựa trên đầu vào, giúp code gọi không phụ thuộc vào class cụ thể (gắn chặt với **OCP** và **DIP**).
  - *Hình dung đơn giản:* Giống như **quầy lễ tân bệnh viện** — bạn chỉ cần nói *"tôi đau răng"* hoặc *"tôi đau mắt"*, quầy sẽ tự điều đúng bác sĩ tương ứng ra khám, bạn không cần tự đi tìm từng khoa.
  - *Cơ chế cốt lõi:* Code nghiệp vụ chỉ gọi `Factory.Create("chrome")` và nhận về interface `IBrowser`, không bao giờ phải viết rải rác `new ChromeDriver()` hay `new FirefoxDriver()` ở nhiều nơi.
  ```csharp
  public interface IPlaceProvider { Task<string> SearchAsync(string query); }

  public class PlaceProviderFactory
  {
      public static IPlaceProvider Create(string providerName) => providerName switch
      {
          "google" => new GoogleMapsProvider(),
          "goong"  => new GoongMapsProvider(),
          _        => throw new ArgumentException("Unknown provider")
      };
  }
  ```
- **Khi nào nên ứng dụng:**
  - Có nhiều biến thể cùng implement một interface (ví dụ: `ChromeDriver`, `FirefoxDriver`, `EdgeDriver`).
  - Việc khởi tạo cần chọn động theo cấu hình (config) hoặc điều kiện runtime.
- **Khi nào KHÔNG nên ứng dụng:**
  - Chỉ có duy nhất 1 implementation và gần như không có kế hoạch mở rộng thêm loại mới trong tương lai gần.
- **Ứng dụng vào ĐiThôi:**
  - Tạo `PlaceSearchProviderFactory` (chọn `GoogleMapsProvider`, `GoongMapsProvider`, hoặc `MockPlaceProvider` khi test/dev) hoặc `TtsProviderFactory` cho Python AI Agent.

---

#### 3. Builder
- **Lý thuyết:** Tách rời quá trình xây dựng một object phức tạp khỏi biểu diễn của nó, cho phép tạo object **từng bước một** (thường dùng method chaining) thay vì một Constructor có 10–15 tham số khó đọc.
  - *Hình dung đơn giản:* Giống như **gọi một tô phở / ly trà sữa tùy chọn** — bạn chọn từng bước: *"size L → ít đường → thêm trân châu → không đá"* rồi cuối cùng mới chốt `Build()` ra ly trà sữa hoàn chỉnh.
  - *Cơ chế cốt lõi:* Mỗi hàm cấu hình trả về chính `this` (Fluent Interface) để nối chuỗi dễ đọc, và hàm `Build()` cuối cùng mới tạo ra object hoàn chỉnh.
  ```csharp
  // Thay vì: new TripQuery("Da Lat", 3, true, false, null, "relaxed", 5000000) -> rất khó đọc!
  var query = new ItineraryQueryBuilder()
      .ForDestination("Đà Lạt")
      .WithDays(3)
      .PreferNature()
      .WithBudget(5_000_000)
      .Build();
  ```
- **Khi nào nên ứng dụng:**
  - Object có nhiều thuộc tính tùy chọn (optional fields), nhiều bước cấu hình hoặc cần kiểm tra hợp lệ trước khi tạo ra kết quả cuối (`Build()`).
  - Ví dụ chung: Tạo `TestConfiguration` với Browser, URL, Timeout, Credentials, Headless mode.
- **Khi nào KHÔNG nên ứng dụng:**
  - Object đơn giản chỉ có 2–4 thuộc tính bắt buộc (chỉ cần constructor hoặc object initializer là đủ).
- **Ứng dụng vào ĐiThôi:**
  - Dùng trong Python AI Agent hoặc `.NET` để dựng **`AgentPromptBuilder` / `ItineraryQueryBuilder`** (kết hợp từng phần tùy chọn: hồ sơ sở thích user, số ngày đi, thời tiết dự báo, danh sách địa điểm từ KB, ràng buộc ngân sách).

---

### Nhóm 2 — Structural Patterns (Cấu trúc)

#### 4. Adapter
- **Lý thuyết:** Chuyển đổi interface của một class/thư viện có sẵn (thường là thư viện bên thứ 3 hoặc hệ thống cũ) sang một interface khác mà hệ thống của bạn đang mong đợi, giúp các thành phần không tương thích làm việc được với nhau (gắn với **SRP** và **OCP**).
  - *Hình dung đơn giản:* Giống như **cục chuyển đổi ổ cắm điện (3 chấu sang 2 chấu)** khi đi du lịch — bạn không cần đập tường sửa ổ điện, chỉ cần gắn cục Adapter ở giữa là dùng được.
  - *Cơ chế cốt lõi:* Lớp `Adapter` implement interface chuẩn của hệ thống mình, nhưng bên trong lại giữ một tham chiếu tới thư viện ngoài và dịch qua lại dữ liệu/hàm gọi.
  ```csharp
  // Interface chuẩn của ĐiThôi
  public interface IWeatherService { WeatherDto GetToday(string city); }

  // Cục Adapter dịch từ OpenWeatherSdk (có sẵn, khác tên hàm/field) sang IWeatherService
  public class OpenWeatherAdapter : IWeatherService
  {
      private readonly OpenWeatherSdk _sdk = new();
      public WeatherDto GetToday(string city)
      {
          var raw = _sdk.FetchCurrentWeatherByCityName(city); // Hàm của thư viện ngoài
          return new WeatherDto(Temp: raw.Main.TempCelsius, Condition: raw.Weather[0].Desc);
      }
  }
  ```
- **Khi nào nên ứng dụng:**
  - Tích hợp nhiều dịch vụ bên ngoài có định dạng dữ liệu trả về khác nhau (ví dụ: Google Maps API vs. Goong API, hoặc các thư viện API Testing khác nhau).
  - Muốn cô lập sự thay đổi của SDK bên thứ 3 khỏi logic nghiệp vụ chính.
- **Khi nào KHÔNG nên ứng dụng:**
  - Khi bạn tự kiểm soát cả 2 đầu code nội bộ — hãy sửa trực tiếp interface cho đồng nhất thay vì đẻ thêm lớp Adapter trung gian.
- **Ứng dụng vào ĐiThôi:**
  - `MapsApiAdapter` / `WeatherApiAdapter` trong Python AI Agent: chuyển đổi JSON thô đặc thù của từng nhà cung cấp bên ngoài thành chuẩn `PlaceDto` / `WeatherInfo` nội bộ mà LangGraph Tools sử dụng.

---

#### 5. Decorator
- **Lý thuyết:** Bọc (wrap) một object gốc bằng một hoặc nhiều lớp vỏ cùng interface để **bổ sung thêm hành vi** trước/sau khi gọi object gốc mà **không cần sửa code class gốc** hay tạo quá nhiều class kế thừa (gắn với **OCP**).
  - *Hình dung đơn giản:* Giống như **mặc thêm áo khoác, đeo thêm khăn choàng** — con người bên trong vẫn giữ nguyên, nhưng có thêm lớp giữ ấm bên ngoài; bạn có thể mặc 1 lớp hoặc chồng nhiều lớp tùy thời tiết.
  - *Cơ chế cốt lõi:* `Decorator` implement đúng interface của object gốc và nhận chính object gốc qua constructor; khi gọi hàm, nó chạy thêm logic phụ (log/cache/retry) rồi mới chuyển tiếp vào object gốc.
  ```csharp
  // Bọc Caching bên ngoài IPlaceService mà không đụng vào GooglePlaceService
  public class CachedPlaceService : IPlaceService
  {
      private readonly IPlaceService _inner;
      private readonly ICache _cache;

      public CachedPlaceService(IPlaceService inner, ICache cache) { _inner = inner; _cache = cache; }

      public async Task<PlaceDto> GetAsync(string id)
      {
          if (_cache.TryGet(id, out PlaceDto cached)) return cached; // Hành vi bổ sung
          var result = await _inner.GetAsync(id);                   // Gọi object gốc
          _cache.Set(id, result);
          return result;
      }
  }
  ```
- **Khi nào nên ứng dụng:**
  - Cần gắn thêm các tính năng cắt ngang (cross-cutting concerns) một cách linh hoạt: Logging, Caching, Retry, Rate Limiting, Đo thời gian chạy, Chụp screenshot khi test lỗi.
- **Khi nào KHÔNG nên ứng dụng:**
  - Khi hành vi bổ sung gắn chết và bắt buộc cho mọi trường hợp (nên viết thẳng hoặc dùng Middleware/Filter của framework nếu có sẵn).
  - Quá nhiều lớp Decorator lồng nhau (4–5 lớp) sẽ rất khó debug.
- **Ứng dụng vào ĐiThôi:**
  - Bọc các tool hoặc `IAgentGateway` bằng **`CachingDecorator`** (cache kết quả Places/Weather để tiết kiệm chi phí theo `NFR-07`) và **`RetryWithFallbackDecorator`** (tự retry khi External API chập chờn hoặc trả fallback khi lỗi theo `NFR-03`).

---

#### 6. Facade
- **Lý thuyết:** Cung cấp một **interface đơn giản, thống nhất** ở tầng cao để che giấu sự phức tạp của hàng loạt subsystem/class con bên dưới (ví dụ: `TestExecutionFacade` lo cả khởi tạo browser, đăng nhập, chạy test, đóng browser).
  - *Hình dung đơn giản:* Giống như **nút "Khởi động xe" (Start Engine)** trên ô tô — bạn chỉ bấm đúng 1 nút, còn bên dưới hệ thống tự kích hoạt ắc quy, bơm xăng, đánh lửa, kiểm tra cảm biến... bạn không cần biết chi tiết.
  - *Cơ chế cốt lõi:* Lớp `Facade` gom nhiều bước gọi phức tạp từ nhiều service khác nhau thành 1–2 method nghiệp vụ gọn gàng cho bên ngoài gọi.
  ```csharp
  public class PlaceKnowledgeFacade
  {
      private readonly IPlaceDb _db;
      private readonly IVectorStore _vector;
      private readonly IMapsApi _maps;

      public async Task<PlaceDetail> GetFullPlaceInfoAsync(string placeId)
      {
          var baseInfo = await _db.GetPlaceAsync(placeId) ?? await _maps.FetchAsync(placeId);
          var narration = await _vector.RetrieveNarrationAsync(placeId);
          return new PlaceDetail(baseInfo, narration);
      }
  }
  ```
- **Khi nào nên ứng dụng:**
  - Client (UI hoặc module khác) chỉ cần gọi 1 thao tác nghiệp vụ, nhưng bên dưới phải phối hợp 3–5 service/bước phức tạp.
  - Dùng làm cổng giao tiếp duy nhất (boundary) cho một module trong Modular Monolith.
- **Khi nào KHÔNG nên ứng dụng:**
  - Khi Facade biến thành một **God Class** ôm luôn cả logic nghiệp vụ chi tiết thay vì chỉ điều phối.
- **Ứng dụng vào ĐiThôi:**
  - Chính là **`KB / Places Facade`** được nhắc đến trong [architecture.md](../../working_space/DiThoi/docs/architecture.md): che giấu việc kết hợp giữa dữ liệu địa điểm tự curate trong PostgreSQL, Vector DB và Places API metadata bên ngoài.
  - Hoặc **`IAgentGateway`** đóng vai trò Facade cho `.NET API` khi giao tiếp với toàn bộ hệ thống LangGraph / RAG / Tools phức tạp bên Python.

---

### Nhóm 3 — Behavioral Patterns (Hành vi)

#### 7. Strategy
- **Lý thuyết:** Định nghĩa một họ các thuật toán/cách xử lý, đóng gói từng thuật toán vào một class riêng cùng chung interface, cho phép **hoán đổi linh hoạt tại runtime** (gắn chặt với **OCP**).
  - *Hình dung đơn giản:* Giống như **Google Maps chọn phương tiện di chuyển** — cùng đi từ A đến B, bạn có thể đổi qua lại giữa chiến lược *"Đi ô tô"*, *"Đi xe máy"*, hay *"Đi bộ"*; cách tính đường đi thay đổi ngay lập tức mà không phải thay đổi ứng dụng.
  - *Cơ chế cốt lõi:* Class chính không tự viết `if/else` cho thuật toán, mà giữ một interface `IStrategy` và ủy quyền việc tính toán cho chiến lược đang được truyền vào.
  ```csharp
  public interface IPlanningStrategy { List<Place> Arrange(List<Place> candidates); }

  public class RelaxedPaceStrategy : IPlanningStrategy { /* chọn ít điểm, nghỉ nhiều */ }
  public class RainyDayStrategy    : IPlanningStrategy { /* ưu tiên bảo tàng, quán cafe trong nhà */ }

  public class ItineraryPlanner
  {
      public List<Place> Build(List<Place> places, IPlanningStrategy strategy)
          => strategy.Arrange(places); // Hoán đổi chiến lược bất kỳ lúc nào!
  }
  ```
- **Khi nào nên ứng dụng:**
  - Có nhiều cách thực hiện cho cùng một mục tiêu (ví dụ: tính phí ship, sắp xếp lịch trình, xác thực bằng UI/API/DB) và cần chọn động dựa theo lựa chọn của người dùng hoặc ngữ cảnh.
- **Khi nào KHÔNG nên ứng dụng:**
  - Chỉ có 1–2 cách xử lý cực kỳ đơn giản, ít thay đổi (một câu `if/else` ngắn sẽ dễ đọc hơn tạo 3 class).
- **Ứng dụng vào ĐiThôi:**
  - **Chiến lược gợi ý / sắp xếp lịch trình (`ItineraryPlanningStrategy`):** Ví dụ `RelaxedPaceStrategy` (đi thong thả, ít điểm), `PackedAdventureStrategy` (nhiều điểm), hoặc `RainyDayFallbackStrategy` (ưu tiên điểm trong nhà khi tool Weather báo mưa).

---

#### 8. Observer
- **Lý thuyết:** Thiết lập cơ chế **Publish – Subscribe** (1-nhiều): khi một object (Subject) thay đổi trạng thái, tất cả các object đã đăng ký theo dõi (Observers) sẽ tự động nhận thông báo để phản ứng độc lập.
  - *Hình dung đơn giản:* Giống như **nút Subscribe (Đăng ký kênh) trên YouTube** — khi chủ kênh đăng video mới (phát sự kiện), tất cả người đã bấm chuông theo dõi tự động nhận thông báo, chủ kênh không cần biết danh sách từng người để gọi điện báo riêng.
  - *Cơ chế cốt lõi:* Tách rời bên phát sự kiện (`Publisher`) khỏi các bên phản ứng (`Subscribers`) để khi thêm một phản ứng mới, code bên phát sự kiện không bị sửa.
  ```csharp
  // Khi Trip được chốt -> phát sự kiện TripConfirmedEvent
  // Handler 1 (Analytics): ghi nhận thống kê
  // Handler 2 (KB): chuẩn bị sẵn dữ liệu thuyết minh offline
  // Handler 3 (Conversations): gắn badge "Đã chốt" vào đoạn chat
  ```
- **Khi nào nên ứng dụng:**
  - Một sự kiện xảy ra cần kích hoạt nhiều hành động phụ độc lập mà không muốn code chính bị dính chặt vào các hành động phụ đó (ví dụ: Test fail → tự ghi log + chụp screenshot + gửi Slack).
- **Khi nào KHÔNG nên ứng dụng:**
  - Khi cần đảm bảo thứ tự thực thi chặt chẽ hoặc cần nhận kết quả trả về ngay lập tức từ các bên xử lý.
  - Dễ gây khó theo dõi luồng chạy (implicit flow) và memory leak nếu quên hủy đăng ký (unsubscribe).
- **Ứng dụng vào ĐiThôi:**
  - Khi user bấm **Chốt lịch trình (`TripConfirmedEvent`)** ở module `Trips`: có thể phát sự kiện để các handler độc lập phản ứng (ghi log analytics, chuẩn bị dữ liệu thuyết minh cho `KB`, hoặc cập nhật trạng thái phiên chat ở `Conversations`). *(Trong `.NET` thường dùng MediatR Domain Events).*

---

#### 9. Command
- **Lý thuyết:** Đóng gói một yêu cầu/hành động thành một **object độc lập** (chứa đủ thông tin cần thiết để thực thi), giúp tách rời người gửi yêu cầu và người thực thi, đồng thời hỗ trợ xếp hàng (queue), log lịch sử, hoặc **Undo/Redo**.
  - *Hình dung đơn giản:* Giống như **tờ giấy order món ăn ở nhà hàng** — khách gọi món, phục vụ ghi thành một tờ phiếu (`Command`) kẹp lên bảng; đầu bếp lấy phiếu nấu mà không cần biết mặt khách, và nếu khách đổi ý chưa nấu thì có thể rút phiếu lại (`Undo`).
  - *Cơ chế cốt lõi:* Mỗi hành động là một class/record chứa dữ liệu cần thiết + phương thức `Execute()` (và tùy chọn `Undo()`).
  ```csharp
  public interface IItineraryCommand
  {
      void Execute(Itinerary itinerary);
      void Undo(Itinerary itinerary);
  }

  public record AddStopCommand(Place Stop, int Position) : IItineraryCommand
  {
      public void Execute(Itinerary itinerary) => itinerary.InsertAt(Position, Stop);
      public void Undo(Itinerary itinerary)    => itinerary.Remove(Stop);
  }
  ```
- **Khi nào nên ứng dụng:**
  - Cần lưu lịch sử thao tác, hỗ trợ Undo/Redo, xếp hàng xử lý bất đồng bộ (background job), hoặc tách rõ từng use case (`CreateUserCommand`, `ConfirmTripCommand`).
- **Khi nào KHÔNG nên ứng dụng:**
  - Các thao tác CRUD đơn giản không cần Undo, không cần queue hay audit log phức tạp.
- **Ứng dụng vào ĐiThôi:**
  - **Cơ chế Agent đề xuất chỉnh sửa lịch trình (`BR-04`):** Agent không tự sửa DB, mà trả về các `ItineraryPatchCommand` (ví dụ: `AddStopCommand`, `ReorderStopCommand`, `RemoveStopCommand`). User xem trước trên UI; khi user xác nhận, module `Trips` thực thi Command đó — thậm chí dễ dàng hỗ trợ **Undo** nếu user muốn hoàn tác bước vừa chỉnh!

---

#### 10. State
- **Lý thuyết:** Cho phép một object thay đổi hành vi khi **trạng thái nội bộ** của nó thay đổi, bằng cách tách logic của từng trạng thái ra thành các class riêng thay vì viết hàng loạt `if/switch (currentState)` (ví dụ: `TestCase` có `Pending`, `Running`, `Passed`, `Failed`).
  - *Hình dung đơn giản:* Giống như **điện thoại ở các chế độ (Bình thường / Im lặng / Máy bay)** — cùng một hành động *"có cuộc gọi đến"*, nhưng ở chế độ Bình thường thì đổ chuông, ở chế độ Im lặng thì chỉ rung, còn ở chế độ Máy bay thì từ chối thẳng.
  - *Cơ chế cốt lõi:* Object giữ một biến `_state` (implement `IState`); khi nhận yêu cầu, nó giao cho `_state` hiện tại xử lý và chuyển sang trạng thái tiếp theo hợp lệ.
  ```csharp
  public interface ITripState
  {
      void Edit(Trip trip, string newStop);
      void Confirm(Trip trip);
  }
  // DraftState: Edit() cho sửa tự do, Confirm() chuyển sang ConfirmedState
  // ConfirmedState: Edit() yêu cầu xác nhận BR-04 trước khi sửa!
  // CompletedState: Edit() báo lỗi "Chuyến đi đã kết thúc, không thể sửa"
  ```
- **Khi nào nên ứng dụng:**
  - Một đối tượng có vòng đời nhiều trạng thái rõ ràng, mỗi trạng thái có quy tắc chuyển tiếp và hành vi hoàn toàn khác nhau.
- **Khi nào KHÔNG nên ứng dụng:**
  - Đối tượng chỉ có 2–3 trạng thái đơn giản (`Active / Inactive`) và logic theo trạng thái rất ít.
- **Ứng dụng vào ĐiThôi:**
  - **Vòng đời của một chuyến đi (`Trip`):** `Draft` (đang hỏi gợi ý) → `Proposed` (Agent đã lên phương án) → `Confirmed` (đã chốt) → `InProgress` (đang đi & nghe thuyết minh) → `Completed` / `Archived`. Ở mỗi trạng thái, hành vi cho phép rất khác nhau (`Draft` cho sửa tự do, `Confirmed` bắt buộc xác nhận `BR-04` khi thay đổi, `Completed` chỉ cho xem & gửi Feedback).

---

## 3. Phân biệt các cặp Pattern dễ nhầm lẫn

| Cặp so sánh | Điểm khác biệt cốt lõi |
| :--- | :--- |
| **Factory Method vs. Builder** | **Factory:** Chọn tạo *loại object nào* trong một bước. <br>**Builder:** Xây dựng *một object phức tạp* qua nhiều bước cấu hình. |
| **Adapter vs. Facade** | **Adapter:** *Chuyển đổi* interface A sang interface B để tương thích. <br>**Facade:** *Đơn giản hóa* một cụm nhiều class/hệ thống thành 1 cổng gọi gọn nhẹ. |
| **Strategy vs. State** | **Strategy:** Client chủ động *chọn thuật toán* từ bên ngoài (ít tự đổi). <br>**State:** Object *tự chuyển đổi trạng thái* và hành vi bên trong theo vòng đời của nó. |
| **Decorator vs. Inheritance** | **Decorator:** Bọc thêm tính năng linh hoạt *tại runtime* (composition), kết hợp được nhiều lớp. <br>**Inheritance:** Mở rộng *cứng tại compile-time*, dễ bùng nổ số lượng class con. |

---

## 4. Tổng kết: Nên & Không nên dùng Pattern nào cho ĐiThôi (MVP)?

| Mức độ ưu tiên | Pattern | Lý do thực tế cho ĐiThôi (`architecture.md`) |
| :--- | :--- | :--- |
| **Nên dùng ngay** | **Facade**, **Adapter**, **Decorator**, **Strategy** | Rất thiết thực cho `IAgentGateway`, `KB Facade`, chuẩn hóa External APIs (Maps/Weather/YouTube), và thêm Cache/Retry (`NFR-03`, `NFR-07`). |
| **Dùng có chọn lọc** | **Singleton** (qua DI), **Builder**, **Command** | Dùng DI Singleton cho config/clients; Builder cho prompt/query nhiều tham số; Command cho `ItineraryProposal` patch (`BR-04`). |
| **Cân nhắc / Chưa cần ép** | **State** (dùng Enum + Guard trước), **Observer** | Ở giai đoạn MVP 1 người, nếu `Trip` mới có ít trạng thái thì dùng `Enum` + hàm validate gọn nhẹ là đủ (theo KISS/YAGNI); chỉ nâng lên State/Observer pattern khi logic chuyển trạng thái hoặc số lượng side-effects phình to. |
