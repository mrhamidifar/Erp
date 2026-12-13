# ERP-054: temporary credential-free development bypass

`Security:Enabled` defaults to `true`, including when the key is absent. Tracked
API/Web base settings explicitly enable security; local ignored Development
settings alone opt out. Never expose a bypass host on an untrusted network.

When disabled, the API skips all security EF/Identity/DbContext, stores,
bootstrapper, permission services and JWT registrations. Neither
`ConnectionStrings:Erp` nor `Security:Jwt:SigningKey` is required. The former
existing-database-admin requirement is superseded: `DevelopmentIdentityMiddleware`
installs the fixed integer actor **1**, username `development`, display name
`Development administrator`, administrator role, with no database access.
`/api/me` returns that development profile to anonymous HTTP callers (the middleware
supplies the request identity), without tokens, cookies or password/idle gates.
Security administration/session and authentication endpoints explicitly return
503 `security_disabled`; their database-backed handlers are not mapped.

The HTTP-context audit interceptor remains registered and reads the same integer
actor directly from claims, without security database calls. Future business
contexts may use it; security schema/audit foreign-key changes are not part of
this bypass. No account is created, and no migration or bootstrap runs.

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

Disabled API WebApplicationFactory coverage configures **only**
`Security:Enabled=false`, omitting both ConnectionStrings and SigningKey, without
registering a test database or seeding. It checks startup, anonymous `/api/me` 200,
fixed actor/interceptor, absent security services and explicit 503 endpoints.
Enabled tests use isolated SQLite and cover unauthorized, forbidden,
forced-password, refresh and lockout paths. True/missing flags still require JWT
configuration. Web host tests cover direct shell with no session/token and enabled
login redirect; registry tests ensure all seven Security windows disappear.

## Live verification (operator-controlled)

No local Development configuration is changed by this fix. The operator owns
restoring any real connection/JWT configuration and starting hosts. Disabled
security needs only `Security__Enabled=false` on both hosts, plus Web's API URL.
Check `/api/me` is 200 and `/api/security/users` is 503, and open the shell directly:
fixed development name, no sign-in/password redirect, no Security launcher entries.

Enabled live verification requires real external connection/JWT configuration;
do not fabricate credentials or apply migrations as part of this fix. Keep
`Security__ApplyMigrationsOnStartup=false` and `Security__BootstrapOnStartup=false`
for manual verification. Anonymous API must return 401 and Web redirect to login.
Automated in-process host coverage is not a claim of live browser/SQL verification.
