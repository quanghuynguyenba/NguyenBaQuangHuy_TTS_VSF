# PLAN — FND-03: Guest session

Ký hiệu: `[ ]` chưa làm · `[x]` xong · `[!]` bị chặn (xem Blocker) · `[~]` huỷ (ghi lý do)

Mọi đường dẫn tương đối với `working_space/EasyTravel/`. Lệnh chạy từ thư mục này trừ khi ghi `cd`. Nếu `dotnet` không có trong PATH: `$env:PATH = "C:\Program Files\dotnet;$env:PATH"`. Viết tắt trong lệnh EF (PowerShell, truyền bằng splatting `@ef`): `$ef = @('--project', 'backend/src/Modules/Users/Users', '--startup-project', 'backend/src/Host', '--context', 'UsersDbContext')`.

## Tasks

### Chuẩn bị

### [x] Task 1 — Thêm package EF Core và local tool `dotnet-ef`
- **Layer / module**: Build
- **File**: `backend/Directory.Packages.props` (sửa), `.config/dotnet-tools.json` (tạo bằng `dotnet new tool-manifest`), `backend/src/Modules/Users/Users/Users.csproj` (sửa), `backend/src/Host/Host.csproj` (sửa)
- **Chi tiết**:
  - `PackageVersion` (bản ổn định mới nhất của major 10 tại thời điểm thực thi, cùng một version cho các package EF): `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Design`, `Npgsql.EntityFrameworkCore.PostgreSQL`, `Microsoft.Extensions.TimeProvider.Testing`.
  - `Users.csproj`: `PackageReference` `Npgsql.EntityFrameworkCore.PostgreSQL`; thêm `<InternalsVisibleTo Include="Users.Tests" />` và `<InternalsVisibleTo Include="Host.Tests" />`.
  - `Host.csproj`: `PackageReference` `Microsoft.EntityFrameworkCore.Design` với `PrivateAssets="all"`.
  - `dotnet new tool-manifest` rồi `dotnet tool install dotnet-ef --version <cùng major 10>`.
  - Không thêm package nào khác ngoài danh sách này (Profile §9).
- **Đáp ứng**: AC-8
- **Kiểm chứng**: `dotnet tool restore && dotnet tool run dotnet-ef --version` → in version 10.x; `dotnet build backend/EasyTravel.sln` → 0 warning, 0 error.

### Users.Contracts

### [x] Task 2 — Khai báo hợp đồng public của Users
- **Layer / module**: `Users.Contracts`
- **File**: `backend/src/Modules/Users/Users.Contracts/UsersAuthentication.cs`, `IGuestContext.cs` (tạo)
- **Symbol**: `UsersAuthentication.SchemeName = "GuestSession"`, `UsersAuthentication.GuestIdClaimType = "guest_id"`, `IGuestContext.GuestId: Guid?`
- **Chi tiết**: Chỉ hằng số và interface thuần, không reference framework/package (test `Contracts_csproj_has_no_project_or_framework_references` phải vẫn xanh).
- **Đáp ứng**: AC-7
- **Kiểm chứng**: `dotnet test backend/tests/Architecture.Tests` → pass.

### Users — Domain

### [x] Task 3 — Tạo project test `Users.Tests`
- **Layer / module**: Tests
- **File**: `backend/tests/Users.Tests/Users.Tests.csproj` (tạo, theo mẫu `Shared.Kernel.Tests.csproj`); thêm vào `backend/EasyTravel.sln` (`dotnet sln backend/EasyTravel.sln add …`)
- **Chi tiết**: `PackageReference` `Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio`, `Microsoft.Extensions.TimeProvider.Testing`; `ProjectReference` `Users.csproj`.
- **Đáp ứng**: AC-1, AC-5 (hạ tầng test)
- **Kiểm chứng**: `dotnet build backend/EasyTravel.sln` → 0 warning, 0 error.

### [x] Task 4 — `GuestToken`: sinh, hash và kiểm tra định dạng token
- **Layer / module**: `Users` / folder `Domain` (namespace `Users.Domain`)
- **File**: `backend/src/Modules/Users/Users/Domain/GuestToken.cs` (tạo), `backend/tests/Users.Tests/Domain/GuestTokenTests.cs` (tạo)
- **Symbol**: `GuestToken.New(): GuestToken`, `GuestToken.TryHash(string? value, out byte[] hash): bool`, `GuestToken.ByteLength = 32`
- **Chi tiết**:
  - `New()`: 32 byte từ `RandomNumberGenerator`, `Value` = `Base64Url.EncodeToString` (43 ký tự), `Hash` = `SHA256.HashData(bytes)`.
  - `TryHash`: `false` khi null/rỗng, độ dài khác 43, hoặc decode Base64Url thất bại hoặc ra khác 32 byte; ngược lại hash 32 byte.
  - Chỉ dùng BCL (`System.Security.Cryptography`, `System.Buffers.Text`), không EF/ASP.NET.
- **Đáp ứng**: AC-1, AC-2
- **Kiểm chứng**: `dotnet test backend/tests/Users.Tests` → pass các test: `New_produces_43_char_base64url_and_32_byte_hash`, `New_tokens_are_unique`, `TryHash_matches_hash_from_New`, `TryHash_rejects_null_empty_wrong_length_and_invalid_chars`.

### [x] Task 5 — Entity `GuestSession` với rule hết hạn và gia hạn
- **Layer / module**: `Users` / `Domain`
- **File**: `backend/src/Modules/Users/Users/Domain/GuestSession.cs` (tạo), `backend/tests/Users.Tests/Domain/GuestSessionTests.cs` (tạo)
- **Symbol**: `GuestSession.Create(byte[] tokenHash, DateTimeOffset now, TimeSpan lifetime)`, `IsActive(now)`, `ShouldRenew(now, lifetime)`, `Renew(now, lifetime)`
- **Chi tiết**:
  - `Create`: `Id = Guid.CreateVersion7(now)`, `CreatedAt = now`, `ExpiresAt = now + lifetime`; ném `ArgumentException` nếu hash khác 32 byte hoặc `lifetime <= 0`.
  - `IsActive`: `now < ExpiresAt` (đúng biên: `now == ExpiresAt` là hết hạn).
  - `ShouldRenew`: `IsActive(now) && ExpiresAt - now < lifetime / 2`.
  - `Renew`: `ExpiresAt = now + lifetime`.
  - Constructor không tham số `private` cho EF.
- **Đáp ứng**: AC-1, AC-5
- **Kiểm chứng**: `dotnet test backend/tests/Users.Tests` → pass: `Create_sets_expiry_from_lifetime`, `Create_rejects_invalid_hash_or_lifetime`, `Is_inactive_at_exact_expiry`, `Should_renew_only_when_less_than_half_lifetime_left`, `Renew_extends_expiry_from_now`.

### Users — Application

### [x] Task 6 — Port `IGuestSessionStore`, `GuestSessionOptions`
- **Layer / module**: `Users` / `Application`
- **File**: `backend/src/Modules/Users/Users/Application/IGuestSessionStore.cs`, `GuestSessionOptions.cs` (tạo)
- **Symbol**: theo SPEC §5 (`FindByTokenHashAsync`, `Add`, `SaveChangesAsync`; `LifetimeDays` [1..365] = 30, `CreatePermitPerMinute` [1..1000] = 10, `SectionName = "Users:GuestSession"`)
- **Đáp ứng**: AC-5, AC-6, AC-11
- **Kiểm chứng**: `dotnet build backend/EasyTravel.sln` → 0 warning, 0 error.

### [x] Task 7 — Use case `GuestSessionService`
- **Layer / module**: `Users` / `Application`
- **File**: `backend/src/Modules/Users/Users/Application/GuestSessionService.cs` (tạo), `backend/tests/Users.Tests/Application/GuestSessionServiceTests.cs`, `backend/tests/Users.Tests/Application/InMemoryGuestSessionStore.cs` (tạo)
- **Symbol**: `EnsureAsync(string? existingToken, ct): Task<GuestSessionIssue>`, `AuthenticateAsync(string? token, ct): Task<GuestSessionAuthentication?>`
- **Chi tiết**:
  - `EnsureAsync`: token hợp lệ + tìm thấy + `IsActive` → `GuestSessionIssue(session, null, Created: false)` (nếu `ShouldRenew` thì `Renew` + `SaveChangesAsync`); ngược lại `GuestToken.New()`, `GuestSession.Create`, `Add`, `SaveChangesAsync` → `GuestSessionIssue(session, token.Value, Created: true)`.
  - `AuthenticateAsync`: `TryHash` false → `null` **không gọi store**; không tìm thấy / hết hạn → `null`; `ShouldRenew` → `Renew` + `SaveChangesAsync`, `Renewed = true`.
  - Thời gian lấy từ `TimeProvider.GetUtcNow()`.
- **Đáp ứng**: AC-1, AC-2, AC-3, AC-5
- **Kiểm chứng**: `dotnet test backend/tests/Users.Tests` → pass: `Ensure_creates_new_session_when_no_token`, `Ensure_returns_existing_active_session_without_saving`, `Ensure_creates_new_when_token_expired_or_unknown_or_malformed`, `Authenticate_returns_null_without_store_call_for_malformed_token`, `Authenticate_renews_when_less_than_half_left`, `Authenticate_does_not_save_when_more_than_half_left` (dùng `FakeTimeProvider`).

### Users — Infrastructure

### [x] Task 8 — `UsersDbContext`, mapping và adapter lưu trữ
- **Layer / module**: `Users` / `Infrastructure`
- **File**: `backend/src/Modules/Users/Users/Infrastructure/Persistence/UsersDbContext.cs`, `GuestSessionConfiguration.cs`, `EfGuestSessionStore.cs` (tạo)
- **Symbol**: `UsersDbContext : DbContext` (`internal sealed`, `DbSet<GuestSession> GuestSessions`), `EfGuestSessionStore : IGuestSessionStore`
- **Chi tiết**:
  - `HasDefaultSchema("users")`; bảng `guest_sessions`; cột `id`, `token_hash`, `created_at`, `expires_at` (đặt tên tay, snake_case); unique index `ux_guest_sessions_token_hash`; `id` `ValueGeneratedNever`.
  - Đăng ký (ở Task 11) bằng `UseNpgsql(connectionString, o => o.MigrationsHistoryTable("__ef_migrations_history", "users"))`.
  - Không bật `EnableSensitiveDataLogging`.
- **Đáp ứng**: AC-1, AC-8, AC-9
- **Kiểm chứng**: `dotnet build backend/EasyTravel.sln` → 0 warning, 0 error.

### [x] Task 9 — Migration `InitialUsers` và kiểm tra rollback
- **Layer / module**: `Users` / `Infrastructure`
- **File**: `backend/src/Modules/Users/Users/Infrastructure/Persistence/Migrations/*` (sinh tự động); `backend/src/Modules/Users/Users/UsersModule.cs` (thêm `ApplyMigrationsAsync`)
- **Chi tiết**:
  - Cần Host đọc được `ConnectionStrings:Default` lúc design-time (user-secrets của Development). Nếu thiếu, đặt tạm `$env:ConnectionStrings__Default` trong phiên terminal — không ghi giá trị vào file.
  - `dotnet tool run dotnet-ef migrations add InitialUsers @ef --output-dir Infrastructure/Persistence/Migrations`.
  - Review file migration: chỉ tạo schema `users`, bảng `guest_sessions`, index unique; không có cột khác.
  - `UsersModule.ApplyMigrationsAsync(IServiceProvider, ct)`: tạo scope, `GetRequiredService<UsersDbContext>().Database.MigrateAsync(ct)`.
  - Generated code có thể vi phạm analyzer (`TreatWarningsAsErrors`): thêm `[*/Migrations/*.cs] generated_code = true` vào `.editorconfig` thay vì sửa tay file sinh ra.
- **Đáp ứng**: AC-8
- **Kiểm chứng** (cần `docker compose up -d db`):
  - `dotnet tool run dotnet-ef database update @ef` → thành công; `docker compose exec db psql -U easytravel -d easytravel -c "\dt users.*"` → có `guest_sessions` và `__ef_migrations_history`.
  - `dotnet tool run dotnet-ef database update 0 @ef` → `\dt users.*` không còn `guest_sessions`; chạy lại `database update` để khôi phục.

### Users — Api

### [x] Task 10 — Scheme xác thực, cookie và `IGuestContext`
- **Layer / module**: `Users` / `Api`
- **File**: `backend/src/Modules/Users/Users/Api/GuestSessionCookie.cs`, `GuestSessionAuthenticationHandler.cs`, `HttpGuestContext.cs` (tạo)
- **Symbol**:
  - `GuestSessionCookie.Name = "et_guest"`, `Append(HttpResponse, string token, IHostEnvironment env, TimeSpan lifetime)`
  - `GuestSessionAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>`
  - `HttpGuestContext : IGuestContext` (đọc claim `guest_id` qua `IHttpContextAccessor`)
- **Chi tiết**:
  - Handler: đọc cookie → `GuestSessionService.AuthenticateAsync` → `null` thì `AuthenticateResult.NoResult()`; có phiên thì principal với claim `guest_id`; nếu `Renewed` thì gọi `GuestSessionCookie.Append` với **token đang có** (không đổi token).
  - `HandleChallengeAsync`: `401` ProblemDetails qua `IProblemDetailsService`, `title = "Guest session required"`, extension `code = "GUEST_SESSION_REQUIRED"`.
  - Cookie: `HttpOnly = true`, `SameSite = Lax`, `Path = "/api"`, `Secure = !env.IsDevelopment()`, `MaxAge = lifetime`.
  - Không log token, hash hay giá trị cookie (AC-9). Log `Debug` khi gia hạn: chỉ `guestId`.
- **Đáp ứng**: AC-3, AC-4, AC-5, AC-9
- **Kiểm chứng**: `dotnet build backend/EasyTravel.sln` → 0 warning, 0 error (test hành vi ở Task 13).

### [x] Task 11 — Endpoint, rate limit và đăng ký module
- **Layer / module**: `Users` / `Api` + module entry
- **File**: `backend/src/Modules/Users/Users/Api/GuestSessionEndpoints.cs` (tạo), `backend/src/Modules/Users/Users/UsersModule.cs` (sửa)
- **Symbol**: `POST /api/users/guest-sessions`, `GET /api/users/me`, `UsersModule.CreateGuestSessionRateLimitPolicy`
- **Chi tiết**:
  - `POST`: `.AllowAnonymous().RequireRateLimiting(CreateGuestSessionRateLimitPolicy)`; gọi `EnsureAsync(cookie)`; `Created` → `Append` cookie + `201`; ngược lại `200` (append cookie nếu vừa gia hạn). Body `{ guestId, expiresAt }`. Đặt `Location: /api/users/me` cho `201`.
  - `GET /me`: yêu cầu phiên (fallback policy); body `{ kind: "guest", guestId, expiresAt }` — `expiresAt` lấy từ store qua service, không tin claim.
  - `AddUsersModule`:
    - `AddOptions<GuestSessionOptions>().BindConfiguration(SectionName).ValidateDataAnnotations().ValidateOnStart()`;
    - `AddDbContext<UsersDbContext>` (connection string `Default`, history table như Task 8);
    - `TryAddSingleton(TimeProvider.System)`, `AddScoped<IGuestSessionStore, EfGuestSessionStore>`, `AddScoped<GuestSessionService>`, `AddHttpContextAccessor`, `AddScoped<IGuestContext, HttpGuestContext>`;
    - `AddAuthentication(UsersAuthentication.SchemeName).AddScheme<…, GuestSessionAuthenticationHandler>(…)`;
    - `AddRateLimiter`: policy fixed window 1 phút, `PermitLimit = CreatePermitPerMinute`, `QueueLimit = 0`, partition theo `RemoteIpAddress?.ToString() ?? "unknown"`; `OnRejected` → `429` ProblemDetails `code = "RATE_LIMITED"`.
- **Đáp ứng**: AC-1, AC-2, AC-3, AC-6, AC-11
- **Kiểm chứng**: `dotnet build backend/EasyTravel.sln` → 0 warning, 0 error.

### Host

### [x] Task 12 — Bật xác thực mặc định ở `Host`
- **Layer / module**: `Host`
- **File**: `backend/src/Host/Program.cs`, `backend/src/Host/appsettings.json` (sửa)
- **Chi tiết**:
  - `AddAuthorization(o => o.FallbackPolicy = new AuthorizationPolicyBuilder(UsersAuthentication.SchemeName).RequireAuthenticatedUser().Build())`.
  - Pipeline: `UseExceptionHandler()` → `UseAuthentication()` → `UseAuthorization()` → `UseRateLimiter()` → map endpoints.
  - `MapHealthChecks("/api/health", …).AllowAnonymous()`.
  - `appsettings.json`: `"Users": { "GuestSession": { "LifetimeDays": 30, "CreatePermitPerMinute": 10 } }`.
- **Đáp ứng**: AC-4, AC-11
- **Kiểm chứng**: `dotnet test backend/tests/Host.Tests` → toàn bộ 7 test health hiện có vẫn pass.

### Tests tích hợp & kiến trúc

### [x] Task 13 — Integration test endpoint phiên khách
- **Layer / module**: `Host.Tests`
- **File**: `backend/tests/Host.Tests/GuestSessionEndpointTests.cs` (tạo), `backend/tests/Host.Tests/EasyTravelApiFactory.cs` (sửa nếu cần cho phép override setting)
- **Chi tiết**:
  - `IAsyncLifetime` của class test gọi `UsersModule.ApplyMigrationsAsync(factory.Services)`; **không** migrate trong factory dùng chung (test `Returns_503_Unhealthy_when_db_unreachable` dùng DB giả).
  - Client tạo với `HandleCookies = false` và tự gắn header `Cookie` để kiểm soát chính xác.
  - `Host.Tests.csproj` thêm `PackageReference` `Microsoft.Extensions.TimeProvider.Testing`.
  - Factory dùng cho các test thường đặt `Users:GuestSession:CreatePermitPerMinute = 1000` để các test cùng class không vô tình bị `429`; test rate limit dùng factory riêng với giá trị `2`.
  - Test gia hạn: thay `TimeProvider` bằng `FakeTimeProvider` qua `ConfigureTestServices`, tua thời gian quá ½ lifetime.
  - Test log: logger provider giả thu log, assert không chứa giá trị cookie/token.
- **Đáp ứng**: AC-1 → AC-6, AC-9, AC-11
- **Kiểm chứng**: `dotnet test backend/tests/Host.Tests` → pass:
  - `Post_without_cookie_returns_201_sets_httponly_cookie_and_hides_token`
  - `Stored_row_contains_only_hash_of_cookie_token` (đọc DB qua `UsersDbContext`, so `SHA256(cookie)`)
  - `Post_with_valid_cookie_returns_200_same_guest_without_new_row`
  - `Post_with_expired_or_malformed_cookie_creates_new_session`
  - `Get_me_with_cookie_returns_guest`
  - `Get_me_without_or_with_invalid_cookie_returns_401_problem_details`
  - `Health_is_reachable_without_session`
  - `Session_is_renewed_and_cookie_reissued_after_half_lifetime`
  - `Create_is_rate_limited_per_ip_with_429`
  - `Logs_do_not_contain_guest_token`
  - `Fails_fast_when_guest_session_lifetime_out_of_range`

### [x] Task 14 — Luật kiến trúc cho module mỏng `Users`
- **Layer / module**: `Architecture.Tests`
- **File**: `backend/tests/Architecture.Tests/ThinModuleLayerTests.cs` (tạo)
- **Chi tiết**:
  - Theory cho `Users` (dữ liệu dạng `[InlineData]` để KB/Feedback thêm sau): types trong namespace `Users.Domain` không phụ thuộc `Microsoft.EntityFrameworkCore`, `Microsoft.AspNetCore`, `Users.Application`, `Users.Infrastructure`, `Users.Api`.
  - Types trong `Users.Application` không phụ thuộc `Users.Infrastructure`, `Users.Api`, `Microsoft.EntityFrameworkCore`, `Microsoft.AspNetCore`.
  - Dùng `Types.InAssembly(...).That().ResideInNamespace(...)`; thêm assert namespace có ít nhất 1 type để test không "xanh rỗng".
  - Kiểm tra âm: tạm thêm `using Microsoft.EntityFrameworkCore;` + một tham chiếu kiểu vào `GuestSession` → test fail → hoàn tác.
- **Đáp ứng**: AC-7
- **Kiểm chứng**: `dotnet test backend/tests/Architecture.Tests` → pass (gồm test cũ).

### Web

### [x] Task 15 — Client API phiên khách
- **Layer / module**: Web `api`
- **File**: `web/src/api/http.ts` (sửa), `web/src/api/guestSession.ts` (tạo), `web/src/api/__tests__/guestSession.spec.ts` (tạo)
- **Symbol**: `postJson<T>(path, body?)`, `ensureGuestSession()`, `resetGuestSessionCache()`
- **Chi tiết**:
  - `postJson`: cùng quy tắc với `getJson` (chỉ path `/api/`, lỗi mạng → `ApiError('NETWORK_ERROR')`, status không ok → `ApiError('HTTP_<status>')`); `method: 'POST'`, header `Accept` và `Content-Type: application/json` khi có body; `credentials: 'same-origin'`.
  - `ensureGuestSession`: memo một promise dùng chung; lỗi → xoá memo rồi ném lại.
  - Không đọc/ghi token ở JS, không dùng `localStorage`.
- **Đáp ứng**: AC-10
- **Kiểm chứng**: `cd web && npm run test:unit -- --run` → pass: gọi đúng `POST /api/users/guest-sessions`; 2 lần gọi đồng thời chỉ 1 fetch; lỗi rồi gọi lại thì fetch lần nữa.

### [x] Task 16 — Hiển thị trạng thái phiên trên trang trạng thái hệ thống
- **Layer / module**: Web `pages`
- **File**: `web/src/pages/SystemStatusPage.vue` (sửa), `web/src/pages/__tests__/SystemStatusPage.spec.ts` (sửa)
- **Chi tiết**:
  - `onMounted` gọi `loadHealth()` và `ensureGuestSession()` song song, độc lập (lỗi phiên không ảnh hưởng hiển thị health).
  - Dòng "Phiên khách" dưới danh sách check: `Sẵn sàng` / `Chưa tạo được` / `Đang tạo…`; không hiển thị `guestId`.
  - Giữ style hiện có, mobile-first.
- **Đáp ứng**: AC-10
- **Kiểm chứng**: `cd web && npm run lint && npm run type-check && npm run test:unit -- --run` → pass, gồm test: phiên lỗi nhưng health vẫn hiển thị.

### Tài liệu & kiểm tra cuối

### [x] Task 17 — Cập nhật tài liệu và cấu hình mẫu
- **Layer / module**: Docs & cấu hình
- **File**: `docs/architecture.md`, `.agent-workspace/PROJECT-PROFILE.md`, `.env.example`, `README.md` (sửa)
- **Chi tiết**:
  - `docs/architecture.md` §6 (Frontend → Auth): ghi quyết định cookie `et_guest` HttpOnly + opaque token + fallback policy + quy tắc CSRF cho endpoint ghi (yêu cầu JSON); §4 Persistence: bảng lịch sử migration theo schema module, migration chạy tường minh.
  - Profile §4: thêm dòng "DB migration" (`dotnet tool restore` + lệnh `database update` cho `UsersDbContext`) và rollback; §7 Auth: bỏ "giả định", ghi cơ chế guest session; Lịch sử thay đổi → v0.3.
  - `.env.example`: `Users__GuestSession__LifetimeDays=30`, `Users__GuestSession__CreatePermitPerMinute=10`.
  - `README.md`: bước `dotnet tool restore` và `database update` sau khi `docker compose up -d db`, trước `dotnet run`.
- **Đáp ứng**: AC-8, AC-11
- **Kiểm chứng**: Review diff: không có secret thật; lệnh trong README chạy được copy-paste.

### [x] Task 18 — Kiểm tra toàn bộ & E2E
- **Đáp ứng**: AC-1 → AC-11
- **Kiểm chứng**:
  - .NET: `dotnet build backend/EasyTravel.sln` (0 warning) · `dotnet format backend/EasyTravel.sln --verify-no-changes` · `dotnet test backend/EasyTravel.sln` (cần Docker) → xanh.
  - Agent (không đổi, chạy lại để chắc chắn): lệnh lint + test trong Profile §4 → xanh.
  - Web: `cd web && npm run lint && npm run type-check && npm run test:unit -- --run && npm run build` → xanh.
  - E2E thủ công: `docker compose up -d db` → `database update` → `dotnet run --project backend/src/Host` → `cd web && npm run dev` → mở trang trạng thái: dòng "Phiên khách: Sẵn sàng"; DevTools → cookie `et_guest` có `HttpOnly`, `Path=/api`, `SameSite=Lax`; reload không tạo bản ghi mới (`select count(*) from users.guest_sessions` không đổi).
  - `curl.exe -i http://localhost:5080/api/users/me` không cookie → `401` có `"code":"GUEST_SESSION_REQUIRED"`.

## Ghi chú thực thi
- **Task 1**: Dùng `Microsoft.EntityFrameworkCore` / `Design` / `dotnet-ef` `10.0.16`, `Npgsql.EntityFrameworkCore.PostgreSQL` `10.0.4`, `Microsoft.Extensions.TimeProvider.Testing` `10.11.1`. `dotnet new tool-manifest` trên SDK 10.0.405 tạo file `dotnet-tools.json` ở gốc `EasyTravel/` (hoạt động bình thường với `dotnet tool restore` và `dotnet tool run dotnet-ef`).
- **Task 9 (Migration)**: Sinh `20261221070934_InitialUsers`; đã chạy `database update` → `\dt users.*` có `users.__ef_migrations_history` và `users.guest_sessions` → rollback `database update 0` → re-apply `database update` thành công. Chạy `dotnet format` để đồng bộ LF/UTF-8 cho file migration sinh tự động.
- **Task 14 (kiểm tra âm)**: Tạm thêm property `Microsoft.EntityFrameworkCore.EntityState` vào `Users.Domain.GuestSession` → `Thin_module_Domain_does_not_depend_on_EfCore_AspNetCore_or_outer_layers(moduleName: "Users")` fail (1 failed / 1 passed) → đã hoàn tác và re-verify (`Architecture.Tests` 56/56 pass).
- **Task 18 (Kiểm tra toàn bộ)**:
  - `.NET`: `dotnet build backend/EasyTravel.sln --no-restore` (0 warning, 0 error); `dotnet format backend/EasyTravel.sln --verify-no-changes --no-restore` (pass); `dotnet test backend/EasyTravel.sln --no-build` → `Shared.Kernel.Tests` (4/4), `Architecture.Tests` (56/56), `Users.Tests` (19/19), `Shared.AgentClient.Tests` (19/19), `Host.Tests` (18/18).
  - `Web`: `npm run lint` (pass), `npm run type-check` (pass), `npm run test:unit -- --run` (3 files, 12/12 pass), `npm run build` (pass).
  - `curl.exe` E2E live trên `:5080`:
    - `GET /api/users/me` không cookie → `401` (`application/problem+json`, `"code":"GUEST_SESSION_REQUIRED"`).
    - `POST /api/users/guest-sessions` → `201`, `Location: /api/users/me`, `Set-Cookie: et_guest=...; max-age=2592000; path=/api; samesite=lax; httponly`, body không chứa token.
    - `POST /api/users/guest-sessions` kèm cookie → `200`, cùng `guestId`, không phát lại `Set-Cookie`.
    - `GET /api/users/me` kèm cookie → `200`, `{"kind":"guest","guestId":...,"expiresAt":...}`.
    - `GET /api/health` không cookie → `200` (truy cập được không cần phiên).

## Blocker
Không còn blocker. `SPEC.md` đã chuyển sang `In Review`, sẵn sàng chạy `qa-code-reviewer`.
