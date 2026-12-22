# Bài học: Clean Code & Code Quality

> **Tư duy cốt lõi:** *Một chương trình chạy đúng **không đồng nghĩa** với một chương trình có chất lượng tốt.*  
> Đây là kiến thức nền tảng cho Developer, QA Engineer và đặc biệt là Automation Tester.

---

## 1. Clean Code là gì?

**Clean Code** (mã nguồn sạch) là cách viết code sao cho:
- **Dễ đọc** (*Readability*)
- **Dễ hiểu** (*Understandability*)
- **Dễ bảo trì** (*Maintainability*)
- **Dễ mở rộng** (*Extensibility*)
- **Dễ kiểm thử** (*Testability*)

### Ví dụ: Kiểm tra người dùng có đủ tuổi đăng ký hay không

**Bad Code** — Code khó đọc và khó hiểu:
```csharp
public bool Check(int a)
{
    if (a >= 18)
    {
        return true;
    }
    return false;
}
```
- *Vấn đề:* Tên hàm `Check` không thể hiện mục đích; tham số `a` không rõ ý nghĩa; người đọc phải tự suy luận logic.

**Clean Code** — Code rõ ràng, tự giải thích:
```csharp
public bool IsEligibleToRegister(int age)
{
    return age >= 18;
}
```
- *Ưu điểm:* Tên hàm thể hiện đúng mục đích, tên biến có ý nghĩa, logic ngắn gọn, dễ viết Unit Test.

---

## 2. Những nguyên tắc quan trọng của Clean Code

### 2.1. Meaningful Names – Đặt tên có ý nghĩa
Tên biến, hàm, class cần thể hiện đúng mục đích. Người đọc phải hiểu được ý nghĩa mà không cần đọc toàn bộ phần cài đặt bên trong.

| Không nên | Nên |
| :--- | :--- |
| `x` | `customerAge` |
| `data` | `customerList` |
| `Get()` | `GetCustomerById()` |
| `Check()` | `IsAccountActive()` |
| `Process()` | `CalculateOrderTotal()` |

### 2.2. Single Responsibility Principle (SRP)
Một class hoặc function chỉ nên có **một trách nhiệm chính** và **một lý do duy nhất để thay đổi**.

- **Bad Design:** Một class `UserService` ôm đồm tất cả: kiểm tra dữ liệu, tạo tài khoản, gửi email, lưu DB, tạo báo cáo.
- **Better Design:** Tách rõ trách nhiệm:
  ```text
  UserService      → Điều phối nghiệp vụ người dùng
  UserValidator    → Kiểm tra dữ liệu đầu vào
  EmailService     → Gửi email
  UserRepository   → Truy xuất database
  ```
- *Lợi ích:* Khi cần sửa chức năng gửi email, không làm ảnh hưởng đến logic nghiệp vụ người dùng.

### 2.3. DRY – Don't Repeat Yourself
Không lặp lại cùng một logic nghiệp vụ ở nhiều nơi.

```csharp
// Bad Code: lặp lại điều kiện tuổi ở nhiều chỗ
if (user.Age >= 18) { /* Register account */ }
if (user.Age >= 18) { /* Allow access */ }

// Better Code: đóng gói thành 1 quy tắc dùng chung
public bool IsAdult(User user)
{
    return user.Age >= 18;
}
```
> **Lưu ý:** DRY không có nghĩa là gom mọi đoạn code *trông giống nhau* thành một hàm. Chỉ trừu tượng hóa khi chúng thực sự chia sẻ **cùng một quy tắc hoặc ý nghĩa nghiệp vụ**.

### 2.4. KISS – Keep It Simple, Stupid
Ưu tiên giải pháp đơn giản, dễ hiểu, tránh thiết kế phức tạp không cần thiết.

```csharp
// Phức tạp không cần thiết
if (isActive == true)
{
    return true;
}
else
{
    return false;
}

// Đơn giản hơn
return isActive;
```

### 2.5. YAGNI – You Aren't Gonna Need It
Không xây dựng chức năng chỉ vì *"nghĩ rằng tương lai có thể sẽ cần"*.
- *Ví dụ:* Hệ thống hiện tại chỉ cần đăng nhập Email/Password nhưng lại xây sẵn 5 cơ chế OAuth khác nhau → tăng độ phức tạp và chi phí bảo trì mà chưa tạo ra giá trị thực tế.

### 2.6. Clean Functions & Control Flow *(Bổ sung)*
- **Early Return (Guard Clauses):** Tránh lồng `if/else` quá sâu (nested code) bằng cách kiểm tra điều kiện lỗi và thoát sớm.
- **Tránh Magic Numbers / Magic Strings:** Thay các hằng số vô danh như `if (status == 3)` bằng Enum hoặc hằng số có tên (`TripStatus.Confirmed`).
- **Ít tham số:** Hàm nên có từ 0–3 tham số; nếu nhiều hơn, hãy gom thành một object/DTO (ví dụ: `CreateTripRequest`).

```csharp
// Bad: lồng nhiều tầng if
public void ConfirmTrip(Trip trip)
{
    if (trip != null)
    {
        if (trip.Status == TripStatus.Proposed)
        {
            trip.Status = TripStatus.Confirmed;
        }
    }
}

// Clean: dùng Guard Clause (Early Return)
public void ConfirmTrip(Trip trip)
{
    if (trip is null) throw new ArgumentNullException(nameof(trip));
    if (trip.Status != TripStatus.Proposed) return;

    trip.Status = TripStatus.Confirmed;
}
```

### 2.7. Comments & Error Handling *(Bổ sung)*
- **Comment giải thích *Tại sao (Why)*, không giải thích *Làm gì (What)*:** Code tốt tự nói lên nó làm gì; comment chỉ dùng để ghi chú lý do nghiệp vụ đặc biệt hoặc các ràng buộc khó hiểu.
- **Không nuốt lỗi im lặng:** Tránh `catch (Exception) { }` không log, không xử lý — rất khó debug khi chạy production.

---

## 3. Code Quality là gì?

Clean Code là một phần của **Code Quality**. Code Quality rộng hơn, bao gồm nhiều tiêu chí đánh giá chất lượng tổng thể của phần mềm:

| Tiêu chí | Ý nghĩa |
| :--- | :--- |
| **Readability** | Dễ đọc |
| **Maintainability** | Dễ bảo trì |
| **Testability** | Dễ kiểm thử |
| **Reliability** | Độ tin cậy |
| **Security** | An toàn bảo mật |
| **Performance** | Hiệu năng |
| **Reusability** | Khả năng tái sử dụng |
| **Scalability** | Khả năng mở rộng |

> *Ví dụ:* Một hàm rất ngắn và dễ đọc (tốt về **Readability**) nhưng lại gọi query database 1.000 lần trong một vòng lặp (kém về **Performance**). Vì vậy, Clean Code chưa đủ để đảm bảo Code Quality toàn diện.

---

## 4. Các công cụ đánh giá Code Quality

Đặc biệt quan trọng cho Developer, QA và Automation Testing:

### Hệ sinh thái .NET (C#) & Đa ngôn ngữ
- **SonarQube:** Phân tích mã nguồn tĩnh để tìm Bugs, Vulnerabilities, Code Smells, Duplicated Code và đo Test Coverage.
  > *Lưu ý:* Code Coverage cao không đồng nghĩa code không có bug (nếu test case viết hời hợt hoặc thiếu edge case).
- **Roslyn Analyzers:** Phân tích code C# ngay lúc viết và build.
- **StyleCop Analyzers:** Kiểm tra coding conventions và quy tắc trình bày code C#.

### Hệ sinh thái Python & Frontend *(Bổ sung cho đa stack)*
- **Python:** `Ruff` (lint + format cực nhanh), `Mypy` (kiểm tra kiểu tĩnh / type hints), `Pytest` (unit & integration test).
- **Vue / TypeScript:** `ESLint` (phát hiện lỗi logic & convention), `Prettier` (format code đồng nhất), `vue-tsc` (type-check cho Vue SFC).

---

## 5. Clean Code liên quan gì đến Testing?

Clean Code giúp Tester và Automation Tester làm việc hiệu quả hơn rất nhiều:
- Nếu một hàm dài 100 dòng, lồng nhiều `if/else` và gọi thẳng DB/API bên ngoài, việc viết Unit Test gần như bất khả thi.
- Ngược lại, khi chia nhỏ theo trách nhiệm:
  ```text
  OrderService
   ├── ValidateOrder()
   ├── CalculateTotal()
   ├── ApplyDiscount()
   └── SaveOrder()
  ```
  Bạn có thể kiểm thử độc lập từng hàm logic mà không cần dựng cả database.

**Chuỗi giá trị:**  
`Clean Code` → `Cấu trúc rõ ràng (SRP)` → `Dễ kiểm thử (Testability)` → `Dễ viết Unit & Integration Test` → `Dễ bảo trì lâu dài`

---

## 6. Một số Code Smells phổ biến cần nhận diện *(Bổ sung)*

| Code Smell | Dấu hiệu nhận biết | Hướng xử lý |
| :--- | :--- | :--- |
| **Long Method** | Hàm dài > 40–50 dòng, làm nhiều việc | Tách thành các hàm nhỏ có tên rõ ràng |
| **God Class** | Một class chứa hàng nghìn dòng, ôm nhiều module | Tách theo SRP / Bounded Context |
| **Deep Nesting** | `if / for` lồng 3–4 cấp trở lên | Dùng Early Return (Guard Clauses) |
| **Magic Numbers** | Số/chuỗi cứng rải rác (`status == 2`) | Thay bằng `Enum` hoặc `const` |
| **Dead Code** | Biến không dùng, code bị comment bỏ lại lâu ngày | Xóa bỏ (đã có Git lưu lịch sử) |

---

## 7. Tổng kết kiến thức cần ghi nhớ

| Khái niệm | Nội dung cốt lõi |
| :--- | :--- |
| **Clean Code** | Viết code dễ đọc, dễ hiểu, dễ bảo trì, dễ test |
| **Meaningful Names** | Đặt tên tự giải thích mục đích |
| **SRP** | Mỗi hàm/class chỉ có 1 trách nhiệm chính |
| **DRY** | Không lặp lại cùng một quy tắc nghiệp vụ |
| **KISS** | Giữ giải pháp đơn giản nhất có thể |
| **YAGNI** | Không code thứ chưa thực sự cần |
| **Code Quality** | Chất lượng tổng thể (Readability, Performance, Security, Testability...) |
| **Static Analysis** | Dùng SonarQube, Roslyn, Ruff, ESLint để kiểm soát chất lượng tự động |

---

## 8. Liên hệ thực tế với dự án **ĐiThôi**

Áp dụng trực tiếp các nguyên tắc trên vào kiến trúc **Modular Monolith (.NET + Vue) & Python AI Agent** trong [architecture.md](../../working_space/DiThoi/docs/architecture.md):

1. **KISS & YAGNI trong quyết định kiến trúc (ADR-001):**
   - Với quy mô MVP 1 Developer, ĐiThôi chọn **Modular Monolith** (1 .NET API + 1 Vue SPA + 1 Python Agent process) thay vì tách ngay thành 5–6 Microservices. Đây là ứng dụng chuẩn của **YAGNI & KISS**: tránh chi phí vận hành mạng/deploy sớm khi chưa cần thiết.
2. **SRP & Module Boundaries trong `.NET API`:**
   - 5 module (`Users`, `Trips`, `Conversations`, `KB`, `Feedback`) không được gọi chéo bảng DB của nhau mà giao tiếp qua Application Service / Interface nội bộ.
   - Ví dụ trong module `Trips`: không nhồi tất cả logic vào `TripController`, mà tách rõ `TripService` (điều phối), `ItineraryValidator` (kiểm tra quy tắc `BR-04`), và `TripRepository` (truy xuất PostgreSQL).
3. **Testability cho `Python AI Agent` (tiết kiệm chi phí LLM — `NFR-07`):**
   - Tách riêng phần **Orchestration** (LangGraph) với từng **Tool** (`search_places`, `get_weather`, `retrieve_narration`, `text_to_speech`).
   - Nhờ tách theo **SRP**, bạn có thể viết Unit Test cho logic parse dữ liệu, fallback khi API lỗi, hoặc format lịch trình mà **không cần gọi LLM thật**, giúp test nhanh và không tốn token.
4. **Checklist Clean Code trước khi commit cho ĐiThôi:**
   - [ ] Tên biến/hàm/endpoint thể hiện đúng thuật ngữ nghiệp vụ (`ItineraryProposal`, `ConfirmTrip`, `GuestSession`).
   - [ ] Đã dùng Early Return cho các bước validate đầu vào chưa?
   - [ ] Có gọi chéo DB giữa các module `.NET` không?
   - [ ] Các lỗi từ External API (Maps, Weather, YouTube) hoặc LLM có được log và xử lý fallback rõ ràng không?
   - [ ] Đã chạy linter/formatter tương ứng (`dotnet format`/Roslyn, `ruff`, `eslint`) chưa?
