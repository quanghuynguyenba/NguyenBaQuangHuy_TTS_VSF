# QA-REPORT — FND-03: Guest session

Trạng thái lỗi: `OPEN` → `FIXED` (executor) → `VERIFIED` / `REOPENED` (QA) · `WONT_FIX` (executor, kèm lý do; chỉ Medium/Low hoặc ngoài SPEC)

---

## Vòng 1 — 2026-12-21 — **FAIL**

### Kiểm tra tự động

| Lệnh | Kết quả |
| :--- | :--- |
| `dotnet build backend/EasyTravel.sln` | ✅ 0 warning, 0 error |
| `dotnet format backend/EasyTravel.sln --verify-no-changes` | ✅ (trước và sau khi QA thêm test) |
| `dotnet test backend/EasyTravel.sln` (trước khi QA thêm test) | ✅ Shared.Kernel 4/4 · Architecture 56/56 · Users 19/19 · Shared.AgentClient 19/19 · Host 18/18 |
| `dotnet test backend/EasyTravel.sln` (sau khi QA thêm test) | ✅ Shared.Kernel 4/4 · Architecture 56/56 · Users 20/20 · Shared.AgentClient 19/19 · Host 28/28 |
| Agent: `ruff check .` · `ruff format --check .` · `mypy src` · `lint-imports` | ✅ ruff sạch · 24 files formatted · mypy 0 issues / 17 files · import-linter 4 kept |
| Agent: `pytest -q` | ✅ 34 passed |
| Web: `npm run lint` · `npm run type-check` · `npm run build` | ✅ |
| Web: `npm run test:unit -- --run` (trước khi QA thêm test) | ✅ 12/12 |
| Web: `npm run test:unit -- --run` (sau khi QA thêm test) | ❌ 12 passed, 1 failed — `shows_guest_session_even_when_health_request_fails` không thấy dòng `Phiên khách` |
| `dotnet tool restore` · `dotnet tool run dotnet-ef database update --project backend/src/Modules/Users/Users --startup-project backend/src/Host --context UsersDbContext` | ✅ DB local đã up to date. `\dt users.*` có `guest_sessions` và `__ef_migrations_history`. `\d users.guest_sessions` chỉ có `id`, `token_hash`, `created_at`, `expires_at` và unique index `ux_guest_sessions_token_hash` |
| Rollback AC-8 trên Testcontainers (`InitialUsers_migration_creates_schema_and_rollback_drops_guest_sessions`) | ✅ `MigrateAsync("0")` xoá `users.guest_sessions`, sau đó migrate lại |
| E2E live: Host `:5080`, Agent `:8001`, SPA `:5173` | ✅ `GET /api/users/me` không cookie → `401` `application/problem+json`, `code=GUEST_SESSION_REQUIRED`, không có stack/Exception. `POST /api/users/guest-sessions` → `201`, cookie `max-age=2592000; path=/api; samesite=lax; httponly`, body không chứa token. Trang trạng thái hiện `Phiên khách` / `Sẵn sàng` trên desktop và viewport 390×844. JS không đọc được cookie, `localStorage`/`sessionStorage` trống. Reload giữ nguyên số bản ghi `users.guest_sessions` (5). Log Host không chứa `et_guest=` |

### Đối chiếu Acceptance criteria

| AC | Code | Test | Kết quả |
| :--- | :--- | :--- | :--- |
| AC-1 | `GuestSessionEndpoints.cs`, `GuestSessionCookie.cs`, `GuestSessionConfiguration.cs` | `Post_without_cookie_returns_201_sets_httponly_cookie_and_hides_token` (có `max-age=2592000`, không `Secure` ở Development), `Stored_row_contains_only_hash_of_cookie_token` (cột DB), `Cookie_is_secure_outside_development`; E2E cookie flags | ✅ |
| AC-2 | `GuestSessionService.EnsureAsync` | `Post_with_valid_cookie_returns_200_same_guest_without_new_row`, `Post_with_expired_or_malformed_cookie_creates_new_session`, `Post_with_expired_cookie_creates_new_session_and_overwrites_cookie`, `Ensure_creates_new_when_token_expired_or_unknown_or_malformed` | ✅ |
| AC-3 | `GuestSessionAuthenticationHandler.HandleChallengeAsync`, `GetMeAsync` | `Get_me_with_cookie_returns_guest`, `Get_me_without_or_with_invalid_cookie_returns_401_problem_details`, `Get_me_with_expired_cookie_returns_401_problem_details`; E2E 401 | ✅ |
| AC-4 | `Host/Program.cs` fallback policy; health và POST phiên `AllowAnonymous` | `Health_is_reachable_without_session`, `Protected_unknown_route_without_session_returns_401`; health FND-01 vẫn xanh trong Host.Tests 28/28 | ✅ |
| AC-5 | `GuestSession.ShouldRenew`, `GuestSessionAuthenticationHandler`, `GuestSessionService` | `Session_is_renewed_and_cookie_reissued_after_half_lifetime` (Max-Age + `expiresAt`), `Session_is_not_renewed_when_more_than_half_lifetime_left`, `Post_renews_cookie_when_less_than_half_lifetime_left`, unit `Authenticate_renews_when_less_than_half_left`, `Ensure_renews_when_less_than_half_left` | ✅ |
| AC-6 | `UsersModule` rate limiter | `Create_is_rate_limited_per_ip_with_429` (`429`, `RATE_LIMITED`, không thêm bản ghi) | ✅ |
| AC-7 | namespace `Users.Domain` / `Users.Application`; `Users.Contracts.csproj` trống | `ThinModuleLayerTests`, `Contracts_csproj_has_no_project_or_framework_references`; Architecture 56/56 | ✅ |
| AC-8 | `20261221070934_InitialUsers.cs` | Schema local + test rollback Testcontainers | ✅ |
| AC-9 | log tạo/gia hạn chỉ `guestId` | `Logs_do_not_contain_guest_token` (token + hash hex/base64); log Host live sạch | ✅ |
| AC-10 | `guestSession.ts`, `SystemStatusPage.vue` | Memo/retry API: `guestSession.spec.ts`. Health vẫn hiện khi phiên lỗi: `shows_health_even_when_guest_session_fails`. Khi health lỗi mạng, dòng `Phiên khách` bị ẩn: `shows_guest_session_even_when_health_request_fails` **fail** (`QA-1`). Happy path live đạt | ❌ `QA-1` |
| AC-11 | `GuestSessionOptions` + `ValidateOnStart` | `Fails_fast_when_guest_session_lifetime_out_of_range` (`0`, `366`), `Fails_fast_when_create_permit_out_of_range` (`0`, `1001`) | ✅ |

### Danh sách lỗi

| ID | Mức | Vị trí | Mô tả | Cách khắc phục | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| QA-1 | High | `web/src/pages/SystemStatusPage.vue:73-93` | AC-10 yêu cầu khi mở trang trạng thái, SPA hiển thị dòng `Phiên khách` (`Sẵn sàng` / `Chưa tạo được`). Dòng này nằm trong `v-else-if="report"`, nên khi `fetchHealth` lỗi mạng trang chỉ hiện `Không kết nối được máy chủ` và `Thử lại`. `loadGuestSession()` vẫn chạy, nhưng người dùng không thấy trạng thái phiên. Test QA `shows_guest_session_even_when_health_request_fails` fail. | Đưa dòng `Phiên khách` ra ngoài nhánh health thành công, để vẫn hiện khi health đang tải hoặc lỗi. Giữ nguyên yêu cầu lỗi phiên không chặn health. Cho test QA xanh. | VERIFIED — vòng 2: dòng phiên nằm ngoài nhánh health; test và trình duyệt xác nhận. |
| QA-2 | Medium | `web/src/pages/SystemStatusPage.vue:70`, `:95` | Nút `Thử lại` và `Kiểm tra lại` chỉ gọi `loadHealth()`. Nếu tạo phiên thất bại, người dùng không thử lại được phiên từ trang; phải reload. AC-10 không bắt buộc nút retry phiên, nhưng trạng thái `Chưa tạo được` hiện không có hành động khắc phục trên UI. | Khi bấm retry, gọi lại cả `loadHealth()` và `loadGuestSession()` (memo đã xoá khi lỗi nên sẽ POST lại). | VERIFIED — vòng 2: `refreshAll()`; test retry phiên và trình duyệt phục hồi `Sẵn sàng`. |
| QA-3 | Medium | `backend/src/Modules/Users/Users/UsersModule.cs:57-74` | Rate limit gắn vào mọi `POST /api/users/guest-sessions`, kể cả request trả lại phiên còn hạn. Probe QA: sau 2 lần tạo với `CreatePermitPerMinute=2`, POST kèm cookie hợp lệ trả `429` thay vì `200`. SPA gọi POST mỗi lần mở trang, nên reload quá `CreatePermitPerMinute` lần/phút có thể làm phiên hợp lệ hiện `Chưa tạo được`. AC-6 viết “gọi tiếp POST” sau khi đã tạo quá hạn mức, nên `429` không trái câu chữ AC-6; tác động là edge case SPA. | Chỉ tính permit khi thực sự tạo phiên mới, hoặc bỏ qua limiter khi cookie còn hạn. Nếu giữ hành vi hiện tại, ghi `WONT_FIX` kèm lý do. | WONT_FIX — giữ fixed-window limiter trên toàn bộ `POST /api/users/guest-sessions` để chặn spam truy vấn DB bằng cookie giả trước khi chạm store; khớp câu chữ AC-6 (ngưỡng mặc định 10/phút/IP đủ cho reload bình thường). |
| QA-4 | Low | `web/src/pages/SystemStatusPage.vue:95` | `Kiểm tra lại` không gọi lại `ensureGuestSession()`. Phiên đã memo thành công thì không sao; nếu lần đầu lỗi, nút này không phục hồi dòng phiên. | Gộp vào cách sửa `QA-2`. | VERIFIED — vòng 2: `Kiểm tra lại` cũng gọi `refreshAll()`. |

### Test QA đã thêm
- `backend/tests/Host.Tests/GuestSessionEndpointTests.cs` — `Max-Age`, không `Secure` ở Development, `Secure` ngoài Development, cột DB chỉ gồm 4 cột đã SPEC, POST cookie hết hạn tạo phiên mới, `GET /me` cookie hết hạn → 401 ProblemDetails không stack, route bảo vệ không tồn tại → 401, gia hạn có Max-Age/`expiresAt`, không gia hạn khi còn ≥ ½ hạn, POST cũng phát lại cookie khi gia hạn, 429 không tạo bản ghi, log không chứa hash, fail-fast `LifetimeDays=366` và `CreatePermitPerMinute` ngoài khoảng, rollback migration trên Testcontainers — pass.
- `backend/tests/Users.Tests/Application/GuestSessionServiceTests.cs` — `Ensure_renews_when_less_than_half_left` — pass.
- `web/src/pages/__tests__/SystemStatusPage.spec.ts` — `shows_guest_session_even_when_health_request_fails` — **fail** (`QA-1`).
- Probe rate limit (đã chạy, không giữ test đỏ vì AC-6 cho phép 429 ở POST tiếp theo): `Post_with_valid_cookie_still_returns_200_after_create_limit` nhận `429` (`QA-3`).

### Ngoài phạm vi (không tính verdict)
- `SPEC.md` vẫn ghi Profile `v0.2`; `PROJECT-PROFILE.md` hiện là `v0.3`.
- `ROADMAP.md` vẫn để FND-03 `Ready` trong khi SPEC đang review. QA không đổi roadmap vì không được yêu cầu.
- QA không chạy `database update 0` trên DB Docker Compose local (sẽ xoá `users.guest_sessions` đang dùng). Rollback được chứng minh trên Postgres Testcontainers của Host.Tests, rồi migrate lại.
- Cảnh báo npm `Unknown env config "devdir"` đến từ môi trường máy, không làm lint/type-check/build web đỏ.
- taste-skill / taste-copywriting: trang giữ layout FND-01, câu chữ AC-10 (`Phiên khách`, `Sẵn sàng`, `Chưa tạo được`, `Đang tạo…`) đúng SPEC, đọc được trên desktop và 390px. Không có lệch thẩm mỹ riêng ngoài `QA-1`.

### Verdict
**FAIL** — còn `QA-1` mức High đang `OPEN`, và web unit test đỏ. Khi health lỗi mạng, trang trạng thái không hiện dòng `Phiên khách` dù AC-10 yêu cầu hiển thị trạng thái phiên lúc mở trang. Build/lint/.NET/Agent xanh; AC-1 đến AC-9 và AC-11 đạt. Medium `QA-2`, `QA-3` và Low `QA-4` cần executor `FIXED` hoặc `WONT_FIX` có lý do.

---

## Vòng 2 — 2026-12-21 — **PASS**

### Kiểm tra tự động

| Lệnh | Kết quả |
| :--- | :--- |
| `dotnet build backend/EasyTravel.sln` | ✅ 0 warning, 0 error |
| `dotnet format backend/EasyTravel.sln --verify-no-changes` | ✅ |
| `dotnet test backend/EasyTravel.sln` | ✅ Shared.Kernel 4/4 · Architecture 56/56 · Users 20/20 · Shared.AgentClient 19/19 · Host 28/28 |
| Agent: `ruff check .` · `ruff format --check .` · `mypy src` · `lint-imports` | ✅ ruff sạch · 24 files formatted · mypy 0 issues / 17 files · import-linter 4 kept |
| Agent: `pytest -q` | ✅ 34 passed |
| Web: `npm run lint` · `npm run type-check` · `npm run build` | ✅ |
| Web: `npm run test:unit -- --run` | ✅ 14/14, gồm `shows_guest_session_even_when_health_request_fails` và `retry_retries_guest_session_after_failure` |
| E2E live SPA `:5173` | ✅ Lúc tải: `Phiên khách` / `Đang tạo…`. Happy path: `Sẵn sàng` trên desktop và 390×844. Tắt Host rồi reload: vẫn hiện `Không kết nối được máy chủ`, `Phiên khách` / `Chưa tạo được`, nút `Thử lại`. Bật lại Host rồi bấm `Thử lại`: health `Hoạt động tốt` và phiên `Sẵn sàng`. |

### Xác minh lỗi vòng trước

| ID | Trạng thái mới | Ghi chú |
| :--- | :--- | :--- |
| QA-1 | VERIFIED | `session-row` nằm ngoài `v-else-if="report"` (`SystemStatusPage.vue:92-97`). Test `shows_guest_session_even_when_health_request_fails` pass. Trình duyệt: health lỗi vẫn hiện `Phiên khách` / `Chưa tạo được`. |
| QA-2 | VERIFIED | `Thử lại` và `Kiểm tra lại` gọi `refreshAll()`. Test `retry_retries_guest_session_after_failure` pass. Trình duyệt: sau khi Host trở lại, `Thử lại` đưa phiên từ `Chưa tạo được` sang `Sẵn sàng`. |
| QA-3 | WONT_FIX | Lý do executor chấp nhận được: limiter trên mọi POST chặn spam cookie giả trước khi vào store; AC-6 cho phép `429` ở POST tiếp theo; mặc định 10/phút đủ cho reload thường. Không chặn PASS. |
| QA-4 | VERIFIED | Đã gộp vào `refreshAll()` cùng QA-2. |

### Đối chiếu Acceptance criteria

| AC | Kết quả |
| :--- | :--- |
| AC-1 … AC-9, AC-11 | ✅ Giữ nguyên từ vòng 1; Host.Tests 28/28 và Users.Tests 20/20 vẫn xanh |
| AC-10 | ✅ Memo phiên, health không bị chặn khi phiên lỗi, dòng `Phiên khách` hiện cả khi health lỗi, retry phục hồi phiên |

### Lỗi mới
Không có.

### Test QA đã thêm ở vòng 2
- `web/src/pages/__tests__/SystemStatusPage.spec.ts` — `retry_retries_guest_session_after_failure`: phiên lỗi rồi bấm retry thì gọi lại `ensureGuestSession` và hiện `Sẵn sàng` — pass.

### Ngoài phạm vi (không tính verdict)
- `SPEC.md` vẫn ghi Profile `v0.2`; `PROJECT-PROFILE.md` hiện là `v0.3`.
- `ROADMAP.md` vẫn để FND-03 `Ready`. QA không đổi roadmap vì không được yêu cầu.
- Cảnh báo npm `Unknown env config "devdir"` đến từ môi trường máy.

### Verdict
**PASS** — build/lint/test xanh, không còn Critical/High `OPEN`, mọi AC có test. QA-1, QA-2, QA-4 đã xác minh. QA-3 giữ `WONT_FIX` với lý do. SPEC chuyển `Done`.
