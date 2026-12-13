# ERP-054: temporary configuration-only auth bypass

`Security:Enabled` defaults to `true`, including when the key is absent. Tracked
API/Web base settings explicitly enable security; local ignored Development
settings alone opt out. Never expose a bypass host on an untrusted network.

When disabled, the API resolves the **existing bootstrap administrator** by the
existing `SecurityBootstrapper.AdminUserName` and administrator-role membership,
requires an active account, and installs that database identity for the request.
No fixed user id, account creation, token issuance, password-state update or
migration is involved. Missing administrator returns 503; incompatible database
schema remains an error, never a fallback identity. API startup bootstrap is
skipped in bypass mode, even when BootstrapOnStartup is configured true.

Web obtains this identity from `/api/me`, server-to-server with the direct client;
no Web Infrastructure/database reference or BFF token/session is required. The
password and idle-login gates are skipped and every Security window is excluded
from the shared launcher/palette/deep-link registry. Existing secure paths and
permission checks remain in place when enabled.

## Verification

```sh
dotnet build Erp.sln --nologo
dotnet test Erp.sln --no-build --nologo
```

API integration tests use isolated SQLite, not the configured remote database.
They cover disabled anonymous access with actual seeded database admin identity,
missing admin failure, and true/missing flag rejection. Existing enabled tests
cover unauthorized, forbidden, forced-password, refresh and lockout paths. Web
host tests cover direct shell with no session/token and enabled login redirect;
registry tests ensure all seven Security windows disappear.

## Starting safely (operator-controlled)

Before starting API, confirm the target database already has the approved
integer-key schema and existing administrator. Do **not** apply ERP-052 migration
as part of this feature. Supply connection/JWT secrets externally, never in the
commands or tracked files. Retain `Security__ApplyMigrationsOnStartup=false` and
`Security__BootstrapOnStartup=false` during manual verification.

```sh
ASPNETCORE_ENVIRONMENT=Development Security__BootstrapOnStartup=false Security__ApplyMigrationsOnStartup=false dotnet run --no-launch-profile --project src/Erp.Api --urls http://127.0.0.1:5091
ASPNETCORE_ENVIRONMENT=Development Api__BaseUrl=http://127.0.0.1:5091 dotnet run --no-launch-profile --project src/Erp.App.Web --urls http://127.0.0.1:5088
curl -i http://127.0.0.1:5091/api/me
curl -i http://127.0.0.1:5091/api/security/users
```

Open `http://127.0.0.1:5088/` directly: actual administrator display name, shell,
no sign-in/password redirect, no Security launcher/palette entries. Repeat with
`Security__Enabled=true` on **both** hosts: anonymous API is 401 and Web redirects
to login. Automated host coverage is not a claim of live browser verification.
