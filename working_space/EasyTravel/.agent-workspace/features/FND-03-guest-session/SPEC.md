# SPEC — FND-03: Guest session

| Mục | Nội dung |
| :--- | :--- |
| Trạng thái | Done |
| Phiên bản | v1 |
| Module bị ảnh hưởng | `Users` (Domain/Application/Infrastructure/Api folder), `Users.Contracts`, `Host`, `Architecture.Tests`, `Host.Tests`, `Users.Tests` (mới), `web/` (api, page trạng thái) |
| Profile | `.agent-workspace/PROJECT-PROFILE.md` v0.2 |

## 1. Mục tiêu & phạm vi
- **Mục tiêu**: Người dùng mở ứng dụng là có ngay một phiên khách ẩn danh, không cần đăng ký. Mọi API nghiệp vụ sau này (chat `F-01`, lịch trình…) biết request thuộc phiên khách nào để tách dữ liệu giữa các người dùng (`NFR-04`).
- **Trong phạm vi**:
  - Module `Users` phát hành phiên khách: token ngẫu nhiên gửi qua cookie `HttpOnly`, DB chỉ lưu hash SHA-256 của token (schema `users`, bảng `guest_sessions`).
  - Endpoint `POST /api/users/guest-sessions` (tạo hoặc trả lại phiên hiện có) và `GET /api/users/me`.
  - Authentication scheme `GuestSession` + authorization **fallback policy**: mọi endpoint mặc định yêu cầu phiên khách, trừ endpoint đánh dấu `AllowAnonymous` (`/api/health`, tạo phiên).
  - Gia hạn trượt (sliding expiration) có giới hạn số lần ghi DB; rate limit tạo phiên theo IP.
  - `Users.Contracts.IGuestContext` để module khác (bắt đầu từ `F-01`) đọc `GuestId` của request hiện tại mà không phụ thuộc ASP.NET Core.
  - EF Core + Npgsql lần đầu vào dự án: `UsersDbContext`, migration đầu tiên, công cụ `dotnet-ef` dạng local tool.
  - SPA: đảm bảo có phiên khách khi mở trang và hiển thị trạng thái phiên trên trang trạng thái hệ thống.
- **Ngoài phạm vi**:
  - Đăng ký/đăng nhập email/OAuth và gộp lịch sử guest vào tài khoản (`F-05` phần login, Could-have).
  - Đăng xuất / xoá phiên và dữ liệu theo yêu cầu, job dọn phiên hết hạn — chờ chính sách lưu trữ (Open question #9).
  - Hồ sơ sở thích (`F-04`).
  - Gắn `GuestId` vào hội thoại/lịch trình — thuộc `F-01`, `F-06`…
  - Forwarded headers / reverse proxy, HTTPS termination, CORS cho domain khác — thuộc `OPS-01`.

## 2. Truy vết yêu cầu

| Mã yêu cầu | Nội dung tóm tắt | Acceptance criteria |
| :--- | :--- | :--- |
| `F-05` (phần guest), `US-19` | Dùng được hệ thống không cần tài khoản; gắn phiên tạm | AC-1, AC-2, AC-3, AC-10 |
| `NFR-04` | Tách dữ liệu guest; thu thập tối thiểu; không lưu thừa dữ liệu nhạy cảm | AC-1, AC-4, AC-9 |
| `NFR-03` | Lỗi phụ trợ không làm hỏng luồng chính | AC-10 |
| `NFR-06` | Giới hạn tải bất thường | AC-6 |
| ADR-002 | Clean Architecture per module, giao tiếp qua Contracts | AC-7 |
| Architecture §6 | "Auth: guest token … do module Users phát hành" | AC-1, AC-4 |
| Open question #2 | Guest trước, login sau | Giả định Q1 (§11) |

### Acceptance criteria
- **AC-1 — Tạo phiên**: Given request không có cookie phiên hợp lệ, When `POST /api/users/guest-sessions`, Then trả `201` với body `{ guestId, expiresAt }` (không chứa token) và header `Set-Cookie: et_guest=<token>; Path=/api; HttpOnly; SameSite=Lax; Max-Age=<LifetimeDays × 86400>` (thêm `Secure` khi môi trường khác `Development`). DB chỉ lưu `token_hash` (SHA-256, 32 byte); không có cột nào chứa token gốc.
- **AC-2 — Idempotent**: Given cookie phiên còn hạn, When gọi lại `POST /api/users/guest-sessions`, Then trả `200` với cùng `guestId`, không tạo bản ghi mới. Cookie sai định dạng, không tồn tại trong DB hoặc đã hết hạn được coi như không có cookie → tạo phiên mới `201` và ghi đè cookie.
- **AC-3 — Đọc phiên hiện tại**: Given cookie hợp lệ, When `GET /api/users/me`, Then `200 { kind: "guest", guestId, expiresAt }`. Given không có cookie / cookie sai / hết hạn, Then `401` dạng ProblemDetails với `code = "GUEST_SESSION_REQUIRED"`, không có stack trace hay chi tiết nội bộ.
- **AC-4 — Mặc định yêu cầu phiên**: Mọi endpoint không khai báo `AllowAnonymous` trả `401` (như AC-3) khi không có phiên hợp lệ. `GET /api/health` và `POST /api/users/guest-sessions` vẫn gọi được không cần cookie; toàn bộ test health của FND-01 giữ nguyên và xanh.
- **AC-5 — Gia hạn trượt**: Given phiên còn hạn nhưng thời gian còn lại < ½ `LifetimeDays`, When request được xác thực, Then `expires_at` được đặt lại thành `now + LifetimeDays` và cookie được phát lại với `Max-Age` mới. Given thời gian còn lại ≥ ½, Then không ghi DB và không phát lại cookie.
- **AC-6 — Rate limit**: Given cùng một IP đã tạo quá `CreatePermitPerMinute` phiên trong 1 phút, When gọi tiếp `POST /api/users/guest-sessions`, Then trả `429` (ProblemDetails, `code = "RATE_LIMITED"`), không tạo bản ghi.
- **AC-7 — Kiến trúc**:
  - Namespace `Users.Domain` không phụ thuộc `Microsoft.EntityFrameworkCore`, `Microsoft.AspNetCore`, `Users.Application`, `Users.Infrastructure`, `Users.Api`.
  - Namespace `Users.Application` không phụ thuộc `Users.Infrastructure`, `Users.Api`, `Microsoft.EntityFrameworkCore`, `Microsoft.AspNetCore`.
  - `Users.Contracts` vẫn không có project/framework reference (test hiện có).
  - Module khác chỉ tham chiếu `Users.Contracts` (test hiện có).
- **AC-8 — Migration**: Migration `InitialUsers` tạo schema `users`, bảng `users.guest_sessions` và bảng lịch sử migration `users.__ef_migrations_history`. Rollback bằng `database update 0` xoá sạch bảng `guest_sessions` (đã chạy thử).
- **AC-9 — Không lộ bí mật qua log**: Log không chứa giá trị cookie, token hay hash. Log tạo/gia hạn phiên chỉ ghi `guestId` (ở mức `Information`/`Debug`).
- **AC-10 — SPA**: Khi mở trang trạng thái hệ thống, SPA gọi đảm bảo phiên (tối đa 1 request đồng thời, dùng lại kết quả trong phiên trình duyệt) và hiển thị dòng "Phiên khách": `Sẵn sàng` khi thành công, `Chưa tạo được` khi lỗi. Lỗi tạo phiên không chặn phần hiển thị sức khoẻ hệ thống.
- **AC-11 — Cấu hình fail fast**: `Users:GuestSession:LifetimeDays` ngoài khoảng 1–365 hoặc `CreatePermitPerMinute` ngoài khoảng 1–1000 → Host dừng khi khởi động với thông báo nêu tên khoá cấu hình.

## 3. Luồng dữ liệu

```mermaid
sequenceDiagram
  participant SPA as Vue SPA
  participant Host as Host (auth middleware)
  participant Api as Users.Api
  participant App as Users.Application (GuestSessionService)
  participant Infra as Users.Infrastructure (EfGuestSessionStore)
  participant DB as PostgreSQL (users.guest_sessions)

  SPA->>Api: POST /api/users/guest-sessions (cookie et_guest nếu có)
  Api->>App: EnsureAsync(cookieToken)
  App->>Infra: FindByTokenHashAsync(sha256(token))
  Infra->>DB: SELECT … WHERE token_hash = @h
  alt phiên còn hạn
    App-->>Api: Existing(session)
    Api-->>SPA: 200 {guestId, expiresAt}
  else không có / hết hạn
    App->>Infra: AddAsync(GuestSession.Create(hash, now, lifetime))
    Infra->>DB: INSERT
    App-->>Api: Created(session, token)
    Api-->>SPA: 201 + Set-Cookie et_guest
  end

  SPA->>Host: GET /api/users/me (cookie)
  Host->>App: AuthenticateAsync(token) qua GuestSessionAuthenticationHandler
  App->>Infra: FindByTokenHashAsync
  opt còn < ½ lifetime
    App->>Infra: SaveChangesAsync (expires_at mới)
    Host-->>SPA: Set-Cookie (Max-Age mới)
  end
  Host->>Api: ClaimsPrincipal (guest_id)
  Api-->>SPA: 200 {kind, guestId, expiresAt}
```

## 4. Thay đổi theo layer

`Users` là module mỏng: một project `backend/src/Modules/Users/Users` chia folder `Domain/ Application/ Infrastructure/ Api/`; namespace theo folder (`Users.Domain`, …).

| Layer | File / symbol | Tạo / Sửa | Mô tả |
| :--- | :--- | :--- | :--- |
| Build | `backend/Directory.Packages.props` | Sửa | Thêm EF Core, Npgsql EF provider, EF Design, `Microsoft.Extensions.TimeProvider.Testing` |
| Build | `.config/dotnet-tools.json` | Tạo | Local tool `dotnet-ef` (cùng major với EF Core) |
| `Users.Contracts` | `IGuestContext.cs`, `UsersAuthentication.cs` | Tạo | Interface đọc `GuestId`; hằng số tên scheme, claim, policy |
| `Users` Domain | `Domain/GuestToken.cs`, `Domain/GuestSession.cs` | Tạo | Sinh/parse token, hash; entity + rule hết hạn & gia hạn |
| `Users` Application | `Application/IGuestSessionStore.cs`, `Application/GuestSessionService.cs`, `Application/GuestSessionOptions.cs` | Tạo | Port lưu trữ; use case `EnsureAsync`, `AuthenticateAsync`; options |
| `Users` Infrastructure | `Infrastructure/Persistence/UsersDbContext.cs`, `GuestSessionConfiguration.cs`, `EfGuestSessionStore.cs`, `Migrations/*` | Tạo | DbContext schema `users`, mapping snake_case, adapter port, migration `InitialUsers` |
| `Users` Api | `Api/GuestSessionAuthenticationHandler.cs`, `Api/GuestSessionCookie.cs`, `Api/HttpGuestContext.cs`, `Api/GuestSessionEndpoints.cs` | Tạo | Scheme xác thực, ghi cookie, implement `IGuestContext`, 2 endpoint + rate limit policy |
| `Users` | `UsersModule.cs`, `Users.csproj`, `AssemblyReference.cs` | Sửa | Đăng ký DI/options/DbContext/scheme/rate limiter; `ApplyMigrationsAsync`; `InternalsVisibleTo` cho test |
| `Host` | `Program.cs`, `Host.csproj`, `appsettings.json` | Sửa | Fallback policy, `UseAuthentication/UseAuthorization/UseRateLimiter`, health `AllowAnonymous`, tham chiếu EF Design, cấu hình mặc định |
| Tests | `backend/tests/Users.Tests/*` | Tạo | Unit test Domain + Application (fake store, `FakeTimeProvider`) |
| Tests | `backend/tests/Host.Tests/GuestSessionEndpointTests.cs`, `EasyTravelApiFactory.cs` | Tạo / Sửa | Integration test với Postgres Testcontainers |
| Tests | `backend/tests/Architecture.Tests/ThinModuleLayerTests.cs` | Tạo | Luật namespace cho module mỏng (AC-7) |
| Web | `web/src/api/http.ts`, `web/src/api/guestSession.ts`, `web/src/pages/SystemStatusPage.vue` + test | Sửa / Tạo | `postJson`, `ensureGuestSession()` có memo, dòng trạng thái phiên |
| Docs | `docs/architecture.md`, `PROJECT-PROFILE.md`, `.env.example`, `README.md`, `ROADMAP.md` | Sửa | Ghi quyết định auth, lệnh migration, biến cấu hình |

## 5. Interface & DTO

### `Users.Contracts`
```csharp
namespace Users.Contracts;

public static class UsersAuthentication
{
    public const string SchemeName = "GuestSession";
    public const string GuestIdClaimType = "guest_id";
}

/// Scoped; đọc từ request hiện tại. Null khi request không có phiên hợp lệ (endpoint AllowAnonymous).
public interface IGuestContext
{
    Guid? GuestId { get; }
}
```

### `Users.Domain`
```csharp
public sealed class GuestSession
{
    public Guid Id { get; }
    public byte[] TokenHash { get; }          // 32 byte SHA-256
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset ExpiresAt { get; private set; }

    public static GuestSession Create(byte[] tokenHash, DateTimeOffset now, TimeSpan lifetime);
    public bool IsActive(DateTimeOffset now);                     // now < ExpiresAt
    public bool ShouldRenew(DateTimeOffset now, TimeSpan lifetime); // ExpiresAt - now < lifetime / 2
    public void Renew(DateTimeOffset now, TimeSpan lifetime);     // ExpiresAt = now + lifetime
}

public readonly record struct GuestToken(string Value, byte[] Hash)
{
    public const int ByteLength = 32;                 // Value = Base64Url, 43 ký tự
    public static GuestToken New();                    // RandomNumberGenerator
    public static bool TryHash(string? value, out byte[] hash); // false nếu null/sai độ dài/sai Base64Url
}
```

### `Users.Application`
```csharp
public interface IGuestSessionStore
{
    Task<GuestSession?> FindByTokenHashAsync(byte[] tokenHash, CancellationToken ct);
    void Add(GuestSession session);
    Task SaveChangesAsync(CancellationToken ct);
}

public sealed class GuestSessionOptions
{
    public const string SectionName = "Users:GuestSession";
    [Range(1, 365)] public int LifetimeDays { get; init; } = 30;
    [Range(1, 1000)] public int CreatePermitPerMinute { get; init; } = 10;
}

public sealed record GuestSessionIssue(GuestSession Session, string? NewToken, bool Created);
public sealed record GuestSessionAuthentication(GuestSession Session, bool Renewed);

public sealed class GuestSessionService(IGuestSessionStore store, TimeProvider time, IOptions<GuestSessionOptions> options)
{
    public Task<GuestSessionIssue> EnsureAsync(string? existingToken, CancellationToken ct);
    public Task<GuestSessionAuthentication?> AuthenticateAsync(string? token, CancellationToken ct);
}
```

### `Users` (module entry)
```csharp
public static class UsersModule
{
    public static IServiceCollection AddUsersModule(this IServiceCollection services, IConfiguration configuration);
    public static IEndpointRouteBuilder MapUsersEndpoints(this IEndpointRouteBuilder app);
    public static Task ApplyMigrationsAsync(IServiceProvider services, CancellationToken ct = default);
    public const string CreateGuestSessionRateLimitPolicy = "users-guest-session-create";
}
```

### Web
```ts
// web/src/api/http.ts
export async function postJson<T>(path: string, body?: unknown): Promise<T>

// web/src/api/guestSession.ts
export interface GuestSession { guestId: string; expiresAt: string }
export function ensureGuestSession(): Promise<GuestSession> // memo promise; lỗi thì xoá memo để lần sau thử lại
export function resetGuestSessionCache(): void              // chỉ dùng trong test
```

## 6. API contract

**`POST /api/users/guest-sessions`** — tạo hoặc trả lại phiên khách. `AllowAnonymous`, rate limit theo IP.

Request: không có body. Cookie `et_guest` (tuỳ chọn).

Response `201` (phiên mới, kèm `Set-Cookie`) / `200` (phiên hiện có, không `Set-Cookie` trừ khi vừa gia hạn):
```json
{ "guestId": "3f2b0c1e-5d6a-4b7c-8e9f-0a1b2c3d4e5f", "expiresAt": "2027-01-20T06:58:00+00:00" }
```

**`GET /api/users/me`** — phiên hiện tại. Yêu cầu phiên khách.

Response `200`:
```json
{ "kind": "guest", "guestId": "3f2b0c1e-5d6a-4b7c-8e9f-0a1b2c3d4e5f", "expiresAt": "2027-01-20T06:58:00+00:00" }
```

Cookie:

| Thuộc tính | Giá trị |
| :--- | :--- |
| Tên | `et_guest` |
| Giá trị | Base64Url của 32 byte ngẫu nhiên (43 ký tự) |
| `Path` | `/api` |
| `HttpOnly` | luôn bật |
| `SameSite` | `Lax` |
| `Secure` | bật khi `Environment != Development` |
| `Max-Age` | `LifetimeDays × 86400` |

| HTTP | Mã lỗi (`code` trong ProblemDetails) | Khi nào |
| :--- | :--- | :--- |
| 401 | `GUEST_SESSION_REQUIRED` | Endpoint yêu cầu phiên mà không có cookie / cookie sai / hết hạn |
| 429 | `RATE_LIMITED` | Vượt `CreatePermitPerMinute` lần tạo phiên/phút/IP |
| 500 | — | Lỗi không mong đợi (ProblemDetails chuẩn, không lộ chi tiết — FND-01) |

## 7. Dữ liệu & migration
- Schema `users`, bảng `users.guest_sessions`:

| Cột | Kiểu | Ràng buộc |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (= `guestId`, sinh bởi ứng dụng bằng `Guid.CreateVersion7()`) |
| `token_hash` | `bytea` | NOT NULL, UNIQUE index `ux_guest_sessions_token_hash` |
| `created_at` | `timestamptz` | NOT NULL |
| `expires_at` | `timestamptz` | NOT NULL |

- Không lưu IP, user agent hay dữ liệu cá nhân nào khác (`NFR-04`).
- Bảng lịch sử migration riêng của module: `users.__ef_migrations_history`.
- Migration: `InitialUsers` (thư mục `Users/Infrastructure/Persistence/Migrations`).
- Áp migration: **chạy lệnh tường minh** (không tự migrate khi Host khởi động):
  `dotnet tool run dotnet-ef database update --project backend/src/Modules/Users/Users --startup-project backend/src/Host --context UsersDbContext`.
  Integration test gọi `UsersModule.ApplyMigrationsAsync`.
- Rollback: `dotnet tool run dotnet-ef database update 0 --project … --startup-project … --context UsersDbContext` (xoá bảng; schema `users` có thể còn rỗng — chấp nhận được), rồi `dotnet tool run dotnet-ef migrations remove …` nếu cần bỏ hẳn migration chưa phát hành.

## 8. Lỗi, edge case & NFR

| Tình huống | Xử lý mong đợi |
| :--- | :--- |
| Cookie rỗng / sai độ dài / không phải Base64Url | `GuestToken.TryHash` trả `false` → coi như không có phiên, **không** truy vấn DB |
| Cookie hợp lệ về định dạng nhưng không có trong DB | Không có phiên (401 ở endpoint bảo vệ; tạo mới ở `POST`) |
| Phiên hết hạn | Như trên; bản ghi cũ giữ lại (dọn dẹp chờ #9) |
| Hai tab cùng tạo phiên lần đầu | Có thể sinh 2 bản ghi; cookie cuối cùng thắng; bản ghi còn lại tự hết hạn. Chấp nhận ở MVP |
| Va chạm `token_hash` (xác suất ~0) | Unique index chặn; lỗi DB → 500 ProblemDetails, không retry |
| DB down | `POST`/`GET me` → 500 ProblemDetails; `/api/health` vẫn trả 503 như FND-01 (health không cần phiên) |
| Chưa chạy migration | `POST` → 500; README ghi rõ bước migration |
| Request tới route không tồn tại, không có phiên | 401 (fallback policy áp cho mọi request đi qua authorization middleware). Chấp nhận |
| CSRF | `SameSite=Lax` chặn gửi cookie với POST cross-site; endpoint hiện có không thay đổi dữ liệu nhạy cảm. Endpoint ghi dữ liệu ở feature sau phải yêu cầu `Content-Type: application/json` (kích hoạt CORS preflight) — ghi vào ADR |
| Lấy cắp token qua XSS | Cookie `HttpOnly`, JS không đọc được; SPA không lưu token ở `localStorage` |
| Spam tạo phiên | Rate limit theo `RemoteIpAddress` (AC-6). Sau reverse proxy cần cấu hình forwarded headers tin cậy — `OPS-01` (Profile §10 điểm 4) |
| Log | Không log token/hash/cookie; chỉ `guestId` |

## 9. Cấu hình (`.env.example`)

| Biến | Ý nghĩa | Ví dụ (giả) | Bắt buộc |
| :--- | :--- | :--- | :--- |
| `Users__GuestSession__LifetimeDays` | Số ngày phiên khách còn hiệu lực kể từ lần tạo/gia hạn gần nhất | `30` | Không (mặc định 30) |
| `Users__GuestSession__CreatePermitPerMinute` | Số phiên tối đa mỗi IP được tạo trong 1 phút | `10` | Không (mặc định 10) |

Không có secret mới: token sinh ngẫu nhiên mỗi phiên, không cần khoá ký.

## 10. Quyết định & đánh đổi
- **Token ngẫu nhiên lưu hash trong DB (opaque token)**, không dùng JWT — thu hồi/hết hạn được ngay ở server, không cần quản lý khoá ký, dễ xoá dữ liệu guest khi có chính sách #9. Đánh đổi: 1 truy vấn DB theo index cho mỗi request có xác thực — chấp nhận ở quy mô MVP. Loại: JWT tự ký (không thu hồi được, thêm secret).
- **Gửi token qua cookie `HttpOnly; SameSite=Lax`**, không dùng header `Authorization` + `localStorage` — JS không đọc được token (giảm rủi ro XSS), và trình duyệt tự gửi cookie cho cả request SSE/stream của `F-01` mà không cần code thêm. Đánh đổi: cần lưu ý CSRF (xem §8); SPA và API phải cùng origin (dev qua Vite proxy; prod do `OPS-01` đảm bảo).
- **Fallback authorization policy ở `Host`** — an toàn mặc định: endpoint mới của mọi module tự được bảo vệ mà không cần module đó tham chiếu `Users`; chỉ cần `AllowAnonymous` khi thật sự công khai. Host là composition root sở hữu auth (ADR-002). Loại: gắn `RequireAuthorization` từng endpoint (dễ quên).
- **`IGuestContext` trong `Users.Contracts`** — `Conversations.Application`/`Trips.Application` (từ `F-01`) đọc `GuestId` qua interface thuần, đúng luật "Application chỉ phụ thuộc Domain và `<Other>.Contracts`". Implement bằng `IHttpContextAccessor` nằm trong `Users.Api`.
- **Gia hạn trượt khi còn < ½ thời hạn** — giữ phiên cho người dùng quay lại thường xuyên mà chỉ ghi DB tối đa ~1 lần mỗi nửa chu kỳ. Loại: cập nhật `last_seen_at` mỗi request (ghi DB quá nhiều, thêm dữ liệu hành vi không cần).
- **Không tự migrate lúc Host khởi động** — giữ hành vi FND-01 (Host vẫn chạy và báo `503` khi DB down); migration là bước tường minh trong README; production dùng script idempotent ở `OPS-01`. Đánh đổi: dev phải nhớ chạy lệnh migration.
- **Mapping snake_case viết tay trong `GuestSessionConfiguration`** thay vì thêm package `EFCore.NamingConventions` — chỉ 4 cột, tránh dependency ngoài danh sách.
- **Dùng `TimeProvider` của .NET** thay vì tự viết `IClock` trong `Shared.Kernel` — có sẵn, test bằng `FakeTimeProvider`.
- **Port `IGuestSessionStore` dù module mỏng** — cho phép unit test toàn bộ rule tạo/gia hạn không cần Postgres; chi phí chỉ 1 interface 3 method.

## 11. Câu hỏi mở

| # | Câu hỏi | Loại | Giả định tạm (nếu Non-blocking) | Trả lời |
| :--- | :--- | :--- | :--- | :--- |
| Q1 | MVP có bắt buộc đăng nhập từ đầu không? (Open question #2) | Non-blocking | Guest trước; login là `F-05` sau MVP. Thiết kế giữ `kind: "guest"` để sau thêm `"account"` | — |
| Q2 | Phiên khách và dữ liệu gắn với nó giữ bao lâu, khi nào xoá? (Open question #9) | Non-blocking | Phiên hết hạn sau 30 ngày không gia hạn; chưa xoá bản ghi hết hạn. Job dọn dẹp + xoá theo yêu cầu làm khi chốt #9 | — |
| Q3 | Production SPA và API có cùng origin không? | Non-blocking | Có (reverse proxy phục vụ cả hai). Nếu khác origin phải đổi `SameSite` và thêm CORS — xem lại ở `OPS-01` | — |
