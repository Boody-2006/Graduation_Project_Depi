# MediCare — Security & Error Handling Architecture

This document summarizes the security controls, authentication/authorization policies, error handling, and logging implemented in **MediCare**.

---

## 1. Authentication & Account Access Control

- **ASP.NET Core Identity:** Passwords are hashed using Identity's default PBKDF2 password hasher.
- **Brute-Force Lockout:** Accounts lock for **15 minutes** after **5 failed login attempts** (`Program.cs`).
- **Admin Account Activation (`IsActive`):**
  - `AuthService.LoginAsync` verifies `user.IsActive` on every login attempt. Blocked patients and deactivated doctors are refused login and logged via `ILogger`.
  - Blocking/deactivating a user calls `UserManager.UpdateSecurityStampAsync(user)` and `SecurityStampValidatorOptions.ValidationInterval` is set to **1 minute** so existing sessions are invalidated promptly.
- **Doctor Approval Gate:** Doctors with `ApprovalStatus` equal to `Pending` or `Rejected` are blocked from signing in.
- **Admin Seeding:** Default admin credentials are never hardcoded in `appsettings.json` (stored in `user-secrets` locally and App Settings in production).

---

## 2. Authorization Policy Review

Every controller in `MediCare.Web/Controllers` has an explicit authorization posture:

| Controller | Attribute / Policy | Notes |
|---|---|---|
| `AdminController` | `[Authorize(Roles = "Admin")]` | Restricted to Admin role only |
| `DoctorDashboardController` | `[Authorize(Roles = "Doctor")]` | Restricted to approved Doctors |
| `BookingController` | `[Authorize]` | Patient ownership enforced in `BookingService` |
| `MedicalRecordController` | `[Authorize]` | Doctor/Patient ownership enforced in service |
| `MriController` | `[Authorize]` | Doctor/Patient ownership enforced in `MriScanService` |
| `NotificationsController` | `[Authorize]` | User-scoped notifications |
| `SlotsController` | `[Authorize]` | Authenticated slot queries |
| `AccountController` | `[Authorize]` / `[AllowAnonymous]` | Login/Register anonymous; Logout/Profile authorized |
| `DoctorsController` | Public (read-only) | Public doctor directory |
| `HomeController` | `[AllowAnonymous]` | Landing page and error/status endpoints |

No controller touches `DbContext` directly; all data access flows through `Service -> IUnitOfWork -> Repository`.

---

## 3. CSRF, XSS & Input Validation

- **Anti-Forgery Protection:** Every `[HttpPost]` action across all controllers is decorated with `[ValidateAntiForgeryToken]`, and forms include `@Html.AntiForgeryToken()` or TagHelper tokens.
- **XSS Prevention:** Zero uses of `@Html.Raw` with user-supplied input exist in Razor views. All output is Razor-encoded by default.
- **Input Validation:** ViewModels use `System.ComponentModel.DataAnnotations` (`[Required]`, `[StringLength]`, `[Range]`, `[Phone]`, `[EmailAddress]`) paired with server-side `ModelState.IsValid` checks.
- **Open Redirect Protection:** Redirects using `returnUrl` validate `Url.IsLocalUrl(returnUrl)`.

---

## 4. Transport, Cookies & Security Headers

- **HTTPS Redirection & HSTS:** `app.UseHttpsRedirection()` is enabled globally, and `app.UseHsts()` is enabled in non-Development environments.
- **Cookie Security (`Program.cs`):**
  - `Cookie.HttpOnly = true` (prevents client-side script access)
  - `Cookie.SameSite = SameSiteMode.Lax`
  - `Cookie.SecurePolicy = CookieSecurePolicy.Always` in Production (`SameAsRequest` in Development)
- **HTTP Security Headers Middleware:**
  - `X-Content-Type-Options: nosniff`
  - `X-Frame-Options: DENY`
  - `Referrer-Policy: strict-origin-when-cross-origin`

---

## 5. File Upload Security

MRI uploads (`MriScanService`) enforce:
1. Non-empty file and maximum file size limit.
2. Extension allowlist (`.jpg`, `.jpeg`, `.png`).
3. **Magic-byte file signature verification** matching the extension.
4. **Randomized GUID filenames** stored outside `wwwroot` (`App_Data`), served only through an ownership-checked controller action.

---

## 6. Global Error Handling & Logging

- **No Stack Traces Exposed:** `app.UseExceptionHandler("/Home/Error")` and `app.UseStatusCodePagesWithReExecute("/Home/StatusCode", "?code={0}")` route all unhandled exceptions and HTTP errors to friendly views:
  - `404` -> `Views/Shared/NotFound.cshtml`
  - `403` -> `Views/Shared/AccessDenied.cshtml`
  - `500` -> `Views/Shared/Error.cshtml` (shows only `RequestId`, never exception messages or stack traces)
- **Structured Logging (`ILogger`):**
  - `HomeController.Error` logs unhandled exceptions (`IExceptionHandlerPathFeature`) with path, user, and `RequestId`.
  - `HomeController.StatusCode` logs `404` / `403` events.
  - `AuthService` logs registrations, successful logins, failed logins, lockouts, and blocked `IsActive = false` attempts.
  - `BookingService` logs appointment bookings, cancellations, and errors.
  - `AdminDoctorService`, `AdminPatientService`, `AdminSpecializationService`, and `ClinicSettingsService` log all administrative actions (approvals, rejections, profile edits, blocks/unblocks, specialization changes, and settings updates).
