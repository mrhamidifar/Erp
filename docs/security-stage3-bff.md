# Stage 3 — BFF operations (ERP-044/045/047)

- Run Web over HTTPS even in development: `dotnet run --project src/Erp.App.Web --no-launch-profile --urls https://localhost:7192`. Configure `Api__BaseUrl` for the server-to-server API address. No database or Infrastructure reference belongs in Web.
- `/login`, `/change-password`, and `/logout` are static SSR. Login/change/logout POSTs validate antiforgery. GET `/account/logout` does not sign out. The taskbar navigates to the SSR logout confirmation.
- The protected `erp.bff` cookie is HttpOnly, Secure, SameSite Strict and carries only `sid`. Its session ticket has a 12-hour upper bound; it is not the idle authority. No API tokens or user/role claims are placed in that ticket.
- Tokens live only in `IMemoryCache`. **Restarting Web loses every session; everyone must log in again.** This implementation is single-instance; scaling requires a shared store and shared Data Protection configuration.
- Cache sliding expiration uses `/api/me`'s `IdleTimeoutMinutes`. A separate last-human-activity deadline prevents periodic permission polling or token refresh from keeping idle sessions alive. Only trusted input signals call the circuit activity callback. Polling is every 15 seconds; the browser idle check is every second. Idle expiry removes the server session and navigates to login (the browser timer may instead reach the static logout confirmation first).
- The named `Api` client uses `BffTokenHandler`. Session identity travels in server-only `HttpRequestMessage.Options`, never in the handler's factory scope. A 401 replays once after serialized refresh, including unexpired rejected tokens. Concurrent requests compare their observed rejected token after taking the session gate.
- App.Web decorates registry discovery and rejects descriptors without a page permission key. Existing sample descriptors remain useful in standalone shell tests, but are deliberately hidden by the secured host. No security administration windows are added in stage 3; those are stage 4.
- `/api/me` refreshes grants and prefix authorization in the current circuit. Permission notifications remount launcher/palette discovery and close windows no longer present in the authorized registry.

## Verification

`dotnet build Erp.sln --nologo`

`dotnet test Erp.sln --no-build --nologo`

`node tests/bff-idle.test.mjs`

Web tests are isolated in `Erp.App.Web.Tests` and use the BFF assembly marker instead of the API's global `Program`. Tests generate token/password data at runtime and redact session rendering. Local browser QA uses only `127.0.0.1/ErpSecurityDev`, never the remote development database.
