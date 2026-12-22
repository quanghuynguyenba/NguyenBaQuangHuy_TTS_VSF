# SOLID

## 1. Single Responsibility Principle (SRP)

### Nguyên lý

> Một class chỉ giữ một trách nhiệm duy nhất và chỉ nên có một lý do duy nhất để thay đổi.

### Ví dụ vi phạm SRP

```csharp
public class Employee
{
    public decimal CalculatePay() { ... } // Kế toán quản lý
    public void Save() { ... }            // DBA/Kỹ thuật quản lý
    public string ReportHours() { ... }   // Nhân sự (HR) quản lý
}
```

Class `Employee` đang gom ba trách nhiệm:

1. `CalculatePay()` thuộc về kế toán.
2. `Save()` thuộc về DBA hoặc kỹ thuật.
3. `ReportHours()` thuộc về nhân sự (HR).

Khi công thức tính lương hoặc cách lập báo cáo giờ làm thay đổi, class `Employee` đều phải được sửa. Điều này tạo nhiều lý do thay đổi trong cùng một class và làm code khó quản lý.

### Cách áp dụng SRP

Tách trách nhiệm thành các class riêng:

- `Employee`: Giữ thông tin cốt lõi của nhân viên.
- `PayCalculator`: Xử lý nghiệp vụ tính lương.
- `HourReporter`: Xử lý báo cáo giờ làm.
- `EmployeeRepository`: Quản lý việc lưu trữ dữ liệu nhân viên.

Nhờ đó:

1. Cập nhật công thức kế toán: Tìm đến class tính lương.
2. Cập nhật thông tin nhân viên: Tìm đến class `Employee`.
3. Cập nhật báo cáo nhân sự: Tìm đến class báo cáo.

### Tóm tắt tư duy theo kiến trúc phần mềm

1. **Vấn đề:** Gom nghiệp vụ của nhiều phòng ban, như kế toán, HR và DBA, vào cùng class `Employee`.
2. **Rủi ro:** Các phòng ban dễ ảnh hưởng lẫn nhau. Việc sửa code kế toán có thể vô tình làm hỏng tính năng của HR, đồng thời khó tìm và bảo trì code.
3. **Giải pháp:**
   - `Employee` chỉ giữ dữ liệu cốt lõi của nhân viên.
   - Tách mỗi luồng nghiệp vụ thành class riêng: `PayCalculator`, `HourReporter`, `EmployeeRepository`.
4. **Kết quả:** Khi cần sửa nghiệp vụ của một phòng ban, có thể mở đúng class chịu trách nhiệm nghiệp vụ đó.

---

## 2. Open/Closed Principle (OCP)

### Nguyên lý

> Mở rộng để thêm chức năng mới, nhưng không sửa đổi code đã hoạt động.

Có thể mở rộng hệ thống bằng kế thừa, composition hoặc implementation của interface. Tuy nhiên, không phải mọi class mới đều nên kế thừa class hiện tại.

### Cách hiểu sai

Kế thừa không phù hợp nếu các class không có quan hệ **IS-A**:

```csharp
public class LuongNhanVien : NhanVien
{
}

public class BaoHiemNhanVien : NhanVien
{
}
```

`LuongNhanVien` và `BaoHiemNhanVien` không phải là một `NhanVien`. Kế thừa thường phù hợp cho các quan hệ IS-A, ví dụ:

- `NhanVienFullTime` là một `NhanVien`.
- `NhanVienThoiVu` là một `NhanVien`.

### Cách hiểu đúng

#### Bước 1: Tách riêng entity dữ liệu

- `NhanVien`: Chứa thông tin cá nhân của nhân viên.
- `LuongNhanVien`: Chứa thông tin lương của nhân viên.
- `BaoHiemNhanVien`: Chứa thông tin bảo hiểm của nhân viên.

#### Bước 2: Mở rộng tính năng xử lý bằng Service

Giả sử hệ thống ban đầu chỉ thu thập dữ liệu cơ bản, sau này cần thêm các tính năng trừ tiền bảo hiểm và thưởng Tết mà không thay đổi code hiện có.

```csharp
// 1. Interface định nghĩa hành vi chung
public interface IThongTinNhanVienProvider
{
    string LayChiTiet(int nhanVienId);
}

// 2. Provider cho thông tin cơ bản
public class ThongTinCoBanProvider : IThongTinNhanVienProvider
{
    public string LayChiTiet(int nhanVienId)
        => "Thông tin hồ sơ nhân viên...";
}

// 3. Provider cho thông tin lương
public class ThongTinLuongProvider : IThongTinNhanVienProvider
{
    public string LayChiTiet(int nhanVienId)
        => "Bảng lương chi tiết...";
}

// 4. Provider cho thông tin bảo hiểm
public class ThongTinBaoHiemProvider : IThongTinNhanVienProvider
{
    public string LayChiTiet(int nhanVienId)
        => "Thông tin đóng BHXH...";
}
```

Khi màn hình hồ sơ nhân viên cần thêm tab Lương hoặc Bảo hiểm, hệ thống chỉ cần truyền thêm implementation mới của `IThongTinNhanVienProvider`.

Code CRUD nhân viên và code lấy thông tin cơ bản không cần thay đổi, do đó vẫn giữ được tính ổn định và an toàn.

---

## 3. Liskov Substitution Principle (LSP)

> Trong một chương trình, các object của class con có thể thay thế class cha mà không làm thay đổi tính đúng đắn của chương trình.

Hiểu một cách đơn giản: class B là con của class A thì bất kỳ chỗ nào trong code đang dùng A, bạn có thể truyền B vào và chương trình vẫn chạy đúng logic, không ném exception hay buộc người dùng phải xử lý riêng trường hợp A và B.

LSP yêu cầu class con thay thế class cha ở mọi nơi mà không làm sai hành vi hoặc buộc client phải xử lý riêng. Subtype phải thỏa mãn hợp đồng của base type, gồm hành vi, điều kiện đầu vào và đầu ra.

Ví dụ: class `NhanVien : Nguoi` chỉ hợp lệ nếu mọi `Nguoi` đều có thể `Di()` và `Chay()`, đồng thời `NhanVien` không vi phạm quy tắc của `Nguoi`.

### 1. Ví dụ kinh điển vi phạm LSP

Giả sử bạn thiết kế hệ thống quản lý chim:

```csharp
public class Bird
{
    public virtual void Fly()
    {
        Console.WriteLine("Chim đang bay trên trời...");
    }
}

public class Sparrow : Bird // Chim sẻ -> Bay tốt, chuẩn LSP
{
    public override void Fly() => Console.WriteLine("Chim sẻ đang bay...");
}

public class Penguin : Bird // Chim cánh cụt -> Vẫn là chim, nhưng không biết bay
{
    public override void Fly()
    {
        throw new NotImplementedException("Chim cánh cụt không biết bay!");
    }
}
```

Chuyện gì xảy ra khi chạy code?

```csharp
public void MakeBirdsFly(List<Bird> birds)
{
    foreach (var bird in birds)
    {
        bird.Fly(); // Chương trình sập khi gặp Penguin
    }
}
```

Tại sao vi phạm LSP? Về mặt sinh học, `Penguin` là một `Bird` (đúng quan hệ IS-A). Nhưng về mặt hành vi trong code, `Penguin` không thực hiện được hành vi `Fly()` của `Bird`. Nó đã phá vỡ bản hợp đồng mà class cha cam kết.

### 2. Ví dụ thực tế trong dự án C#/.NET

Quay lại hệ thống quản lý nhân sự: giả sử class cha `NhanVien` có hàm `TinhThuongTet()` để tính thưởng Tết. Sau này công ty tuyển thêm `NhanVienThucTap` (thực tập sinh), loại nhân viên không có thưởng Tết:

```csharp
public class NhanVien
{
    public virtual decimal TinhThuongTet() => 5_000_000m;
}

public class NhanVienThucTap : NhanVien
{
    public override decimal TinhThuongTet()
    {
        // Vi phạm LSP: Ném lỗi hoặc làm sai lệch quy trình tính lương chung
        throw new InvalidOperationException("Thực tập sinh không có thưởng Tết!");
    }
}
```

Khi bộ phận kế toán chạy vòng lặp `foreach (var nv in danhSachNhanVien)` để cộng tổng quỹ thưởng Tết, chương trình sẽ bị sập ngay khi chạm tới thực tập sinh.

Nếu dev chữa cháy bằng cách sửa code thành `if (nv is not NhanVienThucTap)`, thì sẽ vi phạm nguyên lý OCP vì phải mở code cũ ra và thêm nhánh `if-else`.

### 3. Cách sửa chuẩn LSP

Đừng ép class cha phải gánh những hành vi mà không phải class con nào cũng có. Hãy tách nhỏ hành vi bằng interface hoặc phân cấp lại class cha:

```csharp
// Class cha chỉ giữ những hành vi mọi nhân viên đều có
public class NhanVien
{
    public string HoTen { get; set; }
    public virtual void ChamCong() => Console.WriteLine("Đã chấm công.");
}

// Tách riêng quyền lợi nhận thưởng thành interface
public interface INhanThuongTet
{
    decimal TinhThuongTet();
}

// Nhân viên chính thức: có chấm công và có thưởng Tết
public class NhanVienChinhThuc : NhanVien, INhanThuongTet
{
    public decimal TinhThuongTet() => 5_000_000m;
}

// Thực tập sinh: chỉ kế thừa NhanVien, không ép phải nhận thưởng
public class NhanVienThucTap : NhanVien
{
    // Không cần override hay throw exception gì cả
}
```

Lúc này, hàm tính quỹ thưởng Tết của kế toán chỉ nhận `List<INhanThuongTet>`; nhờ vậy, bất kỳ đối tượng nào truyền vào danh sách này đều chắc chắn tính được thưởng mà không bao giờ làm sập hệ thống:

```csharp
public decimal TinhTongQuyThuongTet(List<INhanThuongTet> nhanVienDuocThuong)
{
    decimal tongThuong = 0m;

    foreach (var nhanVien in nhanVienDuocThuong)
    {
        tongThuong += nhanVien.TinhThuongTet();
    }

    return tongThuong;
}
```

Ví dụ: `NhanVienChinhThuc` có thể truyền vào hàm, còn `NhanVienThucTap` không triển khai `INhanThuongTet` nên sẽ không nằm trong danh sách này.


Dấu hiệu nhận biết code đang vi phạm LSP (Code Smells)

Khi review code, nếu thấy 1 trong 3 dấu hiệu này ở class con, khả năng cao LSP đang bị vi phạm:
1. Class con override hàm của class cha nhưng bỏ trống ruột (không làm gì cả).
2. Class con override hàm của class cha và ném ra NotImplementedException hoặc NotSupportedException.
3. Ở nơi gọi hàm, bạn phải kiểm tra kiểu dữ liệu bằng từ khóa is hoặc ép kiểu as (if (item is NhanVienThucTap)).

---

## 4. Interface Segregation Principle (ISP)

> Thay vì dùng một interface lớn, ta nên tách thành nhiều interface nhỏ, mỗi interface có một mục đích cụ thể.

Thay vì tạo một "fat interface" ôm đồm hàng chục hành vi, hãy chia nhỏ thành các interface chuyên biệt. Mỗi class chỉ triển khai những interface thực sự phù hợp với vai trò của nó.

### 1. Ví dụ vi phạm ISP

Tạo một interface chung cho các nghiệp vụ của nhân viên trong hệ thống:

```csharp
public interface INhanVienActions
{
    void ChamCong();
    decimal TinhThuongTet();
    void DuyetNghiPhep(); // Chỉ quản lý mới có quyền này
}
```

Khi class `NhanVienVanPhong` triển khai `INhanVienActions`, C# bắt buộc nó phải viết đầy đủ cả ba hàm:

```csharp
public class NhanVienVanPhong : INhanVienActions
{
    public void ChamCong() => Console.WriteLine("Đã chấm công.");

    public decimal TinhThuongTet() => 5_000_000m;

    // Vi phạm ISP: Nhân viên bình thường không có quyền duyệt nghỉ phép
    public void DuyetNghiPhep()
    {
        throw new NotImplementedException("Nhân viên không có quyền duyệt!");
    }
}
```

Hậu quả:

- Class chứa các hàm rác hoặc ném `NotImplementedException`, đồng thời có thể dẫn đến vi phạm LSP.
- Tăng coupling: khi chữ ký của `DuyetNghiPhep()` thay đổi, các class không sử dụng đến hàm này vẫn có thể bị ảnh hưởng. Ví dụ, nếu thêm tham số `lyDoDuyet`, toàn bộ class triển khai `INhanVienActions` đều phải cập nhật.

### 2. Cách thiết kế chuẩn ISP

Tách `INhanVienActions` thành các role interface theo từng nhóm chức năng:

```csharp
// Interface 1: Nghiệp vụ cơ bản ai cũng làm
public interface IChamCong
{
    void ChamCong();
}

// Interface 2: Quyền lợi thưởng
public interface INhanThuong
{
    decimal TinhThuongTet();
}

// Interface 3: Quyền hạn của cấp quản lý
public interface IQuanLyNhanSu
{
    void DuyetNghiPhep();
}
```

Các class chỉ chọn đúng các interface phù hợp với vai trò của mình:

```csharp
// Thực tập sinh: chỉ cần chấm công
public class NhanVienThucTap : IChamCong
{
    public void ChamCong() => Console.WriteLine("Thực tập sinh chấm công.");
}

// Nhân viên chính thức: chấm công và nhận thưởng
public class NhanVienVanPhong : IChamCong, INhanThuong
{
    public void ChamCong() => Console.WriteLine("Nhân viên chấm công.");

    public decimal TinhThuongTet() => 5_000_000m;
}

// Trưởng phòng: có đủ cả ba chức năng
public class TruongPhong : IChamCong, INhanThuong, IQuanLyNhanSu
{
    public void ChamCong() => Console.WriteLine("Trưởng phòng chấm công.");

    public decimal TinhThuongTet() => 15_000_000m;

    public void DuyetNghiPhep() => Console.WriteLine("Đã duyệt đơn nghỉ phép.");
}
```

### 3. Mối liên hệ giữa SRP và ISP

Hai nguyên lý có tư duy tương tự nhưng áp dụng ở hai cấp độ khác nhau:

- SRP khuyên chia nhỏ class để mỗi class chỉ phục vụ một nhóm người dùng hoặc một trách nhiệm.
- ISP khuyên chia nhỏ interface để mỗi class chỉ triển khai những hành vi mà nó thực sự cần.

Thư viện chuẩn của .NET cũng áp dụng ISP. Ví dụ, thay vì chỉ cung cấp `IList<T>`, framework tách thành các interface chuyên biệt như `IEnumerable<T>` để duyệt dữ liệu, `ICollection<T>` để đếm, thêm và xóa phần tử.

---

## 5. Dependency Inversion Principle (DIP)

> 1. Các module cấp cao không nên phụ thuộc vào các module cấp thấp. Cả hai nên phụ thuộc vào abstraction.
> 2. Abstraction không nên phụ thuộc vào chi tiết; chi tiết mới là phần phụ thuộc vào abstraction.
>
> Các class giao tiếp với nhau thông qua interface, không phải thông qua implementation.

Hiểu một cách thực tế: logic nghiệp vụ cốt lõi của bạn (cấp cao) không được phép cứng nhắc dính chặt vào công cụ kỹ thuật cụ thể như SQL Server, Email hoặc file PDF (cấp thấp). Cả hai phải giao tiếp với nhau thông qua một “ổ cắm chung” là interface.

### 1. Ví dụ vi phạm DIP

Giả sử class nghiệp vụ cấp cao `TuyenDungService` là quy trình nhận nhân viên mới. Khi tiếp nhận nhân viên, nó cần gửi thông báo bằng class cấp thấp `EmailSender`.

```csharp
// Module cấp thấp: công cụ kỹ thuật cụ thể
public class EmailSender
{
    public void SendEmail(string to, string message)
    {
        Console.WriteLine($"Đang gửi Email tới {to}: {message}");
    }
}

// Module cấp cao: nghiệp vụ cốt lõi
public class TuyenDungService
{
    // ❌ VI PHẠM DIP: Tự khởi tạo (new) class cấp thấp bên trong.
    private readonly EmailSender _emailSender = new EmailSender();

    public void NhanNhanVienMoi(string emailNhanVien)
    {
        // 1. Lưu hồ sơ nhân viên.
        // 2. Gửi thông báo.
        _emailSender.SendEmail(emailNhanVien, "Chào mừng bạn gia nhập công ty!");
    }
}
```

**Vấn đề:**

- `TuyenDungService` bị khóa chặt với `EmailSender`.
- Khi công ty đổi sang Zalo, SMS hoặc gửi đồng thời nhiều kênh, phải sửa trực tiếp `TuyenDungService`, đồng thời có thể vi phạm OCP.
- Khó viết unit test vì khi test logic nhận nhân viên, hệ thống có thể gửi email thật ra ngoài; `EmailSender` không thể được thay thế bằng dependency giả.

### 2. Cách thiết kế chuẩn DIP

Thay vì để `TuyenDungService` gọi trực tiếp `EmailSender`, ta đặt một interface ở giữa làm trung gian.

#### Bước 1: Tạo abstraction

```csharp
public interface INotificationSender
{
    void Send(string recipient, string message);
}
```

#### Bước 2: Các module cấp thấp triển khai interface

```csharp
public class EmailSender : INotificationSender
{
    public void Send(string recipient, string message)
        => Console.WriteLine($"[Email] Gửi tới {recipient}: {message}");
}

public class ZaloSender : INotificationSender
{
    public void Send(string recipient, string message)
        => Console.WriteLine($"[Zalo] Gửi tới {recipient}: {message}");
}
```

#### Bước 3: Module cấp cao chỉ phụ thuộc vào interface

```csharp
public class TuyenDungService
{
    private readonly INotificationSender _notificationSender;

    // Constructor nhận interface từ bên ngoài thay vì tự tạo implementation.
    // Đây là Dependency Injection: đối tượng cụ thể được truyền vào và gắn vào field.
    public TuyenDungService(INotificationSender notificationSender)
    {
        _notificationSender = notificationSender;
    }

    public void NhanNhanVienMoi(string contact)
    {
        // TuyenDungService không cần biết bên dưới là Email hay Zalo.
        _notificationSender.Send(contact, "Chào mừng bạn gia nhập công ty!");
    }
}
```

### 3. Tại sao gọi là đảo ngược phụ thuộc?

- **Cách truyền thống (không DIP):**
  - `TuyenDungService` (cấp cao) → `EmailSender` (cấp thấp).
  - Luồng phụ thuộc đi từ module cao xuống module thấp.

- **Sau khi áp dụng DIP:**
  - `TuyenDungService` (cấp cao) → `INotificationSender`.
  - `EmailSender` (cấp thấp) → `INotificationSender`.
  - Hướng phụ thuộc của module cấp thấp đã được đảo về interface do tầng nghiệp vụ định nghĩa.

### 4. Mối liên hệ giữa DIP, DI và IoC Container

Ba khái niệm bổ trợ cho nhau:

- **DIP (nguyên lý thiết kế):** Yêu cầu module cấp cao và module cấp thấp cùng phụ thuộc vào abstraction. Class nghiệp vụ không được phụ thuộc trực tiếp vào `EmailSender` hay `ZaloSender`, mà chỉ phụ thuộc vào interface `INotificationSender`. DIP trả lời câu hỏi *code nên phụ thuộc vào điều gì*.
- **DI (kỹ thuật thực hiện):** Là cách cung cấp dependency cho một class từ bên ngoài thay vì để class tự tạo bằng `new`. Với constructor injection, `TuyenDungService` nhận `INotificationSender` qua constructor, sau đó container hoặc code khởi tạo bên ngoài quyết định truyền `EmailSender` hay `ZaloSender`. DI trả lời câu hỏi *dependency được đưa vào class như thế nào*.
- **IoC (nguyên tắc đảo control):** Là nguyên tắc chuyển việc tạo và quản lý object khỏi class đang sử dụng sang một bộ phận bên ngoài. Thay vì `TuyenDungService` chủ động tạo sender, framework hoặc container sẽ chịu trách nhiệm khởi tạo, quản lý vòng đời và tiêm dependency.
- **IoC Container (công cụ thực thi):** Trong ASP.NET Core, `builder.Services.AddScoped<INotificationSender, ZaloSender>()` đăng ký rằng khi cần `INotificationSender`, container sẽ tạo `ZaloSender` với thời gian sống scoped. Container tự giải quyết dependency và truyền implementation đúng vào constructor. Khi đổi sang Email, bạn chỉ cần thay đăng ký thành `AddScoped<INotificationSender, EmailSender>()` ở `Program.cs`, trong khi code nghiệp vụ không thay đổi.

  Nếu đăng ký cả hai implementation:

  ```csharp
  builder.Services.AddScoped<INotificationSender, ZaloSender>();
  builder.Services.AddScoped<INotificationSender, EmailSender>();
  ```

  Khi constructor nhận một `INotificationSender`, container mặc định cung cấp implementation đăng ký sau cùng — ở đây là `EmailSender`. Để nhận và sử dụng **cả hai**, inject `IEnumerable<INotificationSender>`:

  ```csharp
  public class TuyenDungService
  {
      private readonly IEnumerable<INotificationSender> _notificationSenders;

      public TuyenDungService(IEnumerable<INotificationSender> notificationSenders)
      {
          _notificationSenders = notificationSenders;
      }

      public void NhanNhanVienMoi(string contact)
      {
          foreach (var sender in _notificationSenders)
          {
              sender.Send(contact, "Chào mừng bạn gia nhập công ty!");
          }
      }
  }
  ```

  Trong ví dụ này, lời chào được gửi qua cả Zalo và Email. Dùng `IEnumerable` khi muốn gọi nhiều implementation; nếu chỉ muốn chọn một implementation, hãy đăng ký một sender hoặc dùng cách lựa chọn phù hợp với nghiệp vụ.

Nói ngắn gọn: **DIP định hướng thiết kế**, **DI là cách cung cấp dependency** và **IoC Container là công cụ tự động hóa quá trình đó**. Mối quan hệ này giúp code dễ thay implementation, mở rộng và kiểm thử mà không làm thay đổi class sử dụng dependency.
