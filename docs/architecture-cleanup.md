# Architecture Cleanup Mission — ERP (مبنا، یافته‌ها و ماتریس اجرا)

شروع: 2026-12-19 روی شاخهٔ `main` (کار مستقیم روی main، بدون ساخت branch/worktree جدید؛ سیاست در `AGENTS.md` §3.5.1 و `CURRENT_STATE.md`). یک writer؛ بدون reset/force/delete branch/push در این مأموریت. هیچ migration/update/seed/تغییر schema یا نوشتن در Erp2/راهکاران انجام نمی‌شود؛ configهای ignored با backup خارج repo و checksum حفظ می‌شوند.

## مبنا (Phase 0 — قبل از تغییرات ساختاری)

- HEAD مبنا: `1649ddcef19e9e43a187d65ab80cca53c536e7ab` (`main`، worktree clean؛ merge acceptance remediation `bf5d6c5` با والدهای `bc4fe46` + `83705fe`).
- Build مبنا: `dotnet build Erp.sln` → 0 Warning / 0 Error.
- Test مبنا: `dotnet test Erp.sln --no-build` → **278 passed / 0 failed / 1 skipped** (Application 28، Domain 23، Api 34، App.Web 22، Infrastructure 27+1 skip علت: `SalesNumberingSqlTests` opt-in روی SQL محلی، UI.Shared 144).
- Node مبنا: `node tests/bff-idle.test.mjs` PASS؛ `node tests/shell-gridnav.test.mjs` PASS.
- EF model مبنا (design-time بدون اتصال DB، `ERP_DESIGN_CONNECTION` dummy):
  - `SecurityDbContext`: `No changes have been made to the model since the last migration.`
  - `SalesDbContext`: `No changes have been made to the model since the last migration.`
  - `UiPreferencesDbContext`: `No changes have been made to the model since the last migration.`
- Migrationهای Erp2 قبلاً اعمال شده‌اند (Security/Sales/UI `20261219065158_CreateUiPreferences`) و در این مأموریت لمس نمی‌شوند.

### ارجاعات پروژه‌ها (حفظ می‌شوند)
- `Erp.Contracts` → بدون ProjectReference.
- `Erp.Domain` → بدون ProjectReference (نباید وابسته به EF شود).
- `Erp.Application` → Contracts, Domain.
- `Erp.Infrastructure` → Application (و از طریق آن Domain/Contracts).
- `Erp.Api` → Application, Infrastructure, Contracts.
- `Erp.UI.Shared` → Contracts.
- `Erp.App.Web` → UI.Shared, Contracts.
- تست‌ها هر کدام فقط پروژهٔ متناظر خود را ارجاع می‌دهند.

### پنجره‌های Registry (۱۳ مورد، حفظ و حذف/ادغام نمی‌شوند)
| Code | عنوان | Component | ModulePath | PermissionKey |
|---|---|---|---|---|
| about | درباره سامانه | Desktop/Content/AboutWindow | سامانه | — |
| sample-form | فرم نمونه | Desktop/Content/SampleFormWindow | نمونه‌ها | — |
| composition-sample | ترکیب کامپوننت‌ها | Desktop/Content/CompositionSampleWindow | نمونه‌ها | — |
| sales-order | ثبت سفارش مشتری | Sales/SalesOrderWindow | فروش | sales.orders.sales_order |
| sales-order-list | لیست سفارشات | Sales/SalesOrderListWindow | فروش | sales.orders.sales_order |
| sales-trash | سطل زباله | Sales/SalesTrashWindow | فروش | sales.orders.sales_order |
| security-users | کاربران | Security/UsersWindow | امنیت | security.users.user_list |
| security-roles | نقش‌ها | Security/RolesWindow | امنیت | security.roles.role_list |
| security-role-permissions | مجوزهای نقش | Security/RolePermissionsWindow | امنیت | security.roles.role_permissions |
| security-nodes | درخت مجوزها | Security/NodesWindow | امنیت | security.permissions.node_tree |
| security-sessions | نشست‌های من | Security/SessionsWindow | امنیت | security.sessions.my_sessions |
| security-audit | گزارش ورود | Security/AuditWindow | امنیت | security.audit.login_audit |
| security-settings | تنظیمات امنیت | Security/SettingsWindow | امنیت | security.settings.security_settings |

### مصرف‌کنندگان Shared (مبنا)
- `ErpDataGrid`: SalesOrderListWindow، SalesTrashWindow، Security (AuditWindow، RolesWindow، UsersWindow، SessionsWindow)، CompositionSampleWindow.
- `ErpCrudPage`: SalesOrderWindow، SalesTrashWindow، CompositionSampleWindow.
- `ErpWindowContent`: داخل ErpCrudPage و مستقیم در چند پنجره.
- `ErpRowActionButtons`: SalesOrderListWindow، CompositionSampleWindow.
- `ErpLookupPicker`: SalesOrderWindow، CompositionSampleWindow (وابستگی ناخواسته به `Forms.SalesNumber`).
- `ErpTextField`/`ErpSelect`: SalesOrderWindow، Security (Settings/Audit/Roles/Users/Nodes/RolePermissions)، CompositionSampleWindow.
- `ErpNotifier`: سرویس اعلان سراسری (مصرف در shell/Sales؛ بررسی در مرحله ۴).

### موضوعات/مشکلات مبنا (قبل از اصلاح)
1. `AuditedEntity`/`IAuditedEntity` در `Erp.Domain.Security` قرار دارد و `SecurityAuditInterceptor` در `Erp.Infrastructure.Security`، در حالی که Sales/Ui/Desktop هم از audit مشترک استفاده می‌کنند.
2. `SecurityDbContext.OnModelCreating` (۲۶۸ خط) mapping همهٔ موجودیت‌ها + audit loop + provider-bound SQLite converter را درون context دارد؛ `UiPreferencesDbContext` هم mapping را inline دارد (برخلاف الگوی Configurations در Sales).
3. `Domain/Security/Entities.cs` چند موجودیت/ثابت را یکجا دارد؛ `SecurityAdminService.cs` (۴۹۹ خط) چند مسئولیت را در یک کلاس جمع کرده است.
4. فایل تست placeholder به نام `UnitTest1.cs` وجود دارد (کلاس داخل آن `SkeletonTests` است).
5. `ISalesApi` فقط `GetAsync<T>(path)` عمومی دارد و URL/query در صفحات Sales ساخته می‌شود؛ `ISecurityApi` هم `GetAsync`/`SendAsync` خام دارد و URLها در صفحات Security پخش شده‌اند.
6. `SalesOrderListWindow.LoadFacetAsync` برای جست‌وجوی نام/کد گروه، گروه‌های lookup را با `.Take(40)` قطع می‌کند و برای هر id حداکثر ۴۰ درخواست facet مجزا می‌فرستد (بدون cancellation/stale guard صریح).
7. `ErpDataGrid.razor` (۱۱۹۳ خط) فیلتر سرستون، نما/ستون، export، toolbar/selection را یکجا دارد؛ در چند نقطه از reflection/private MudBlazor (`RenderedColumns`, `CurrentPage` با reflection) استفاده می‌شود؛ کلید نماها/ستون‌ها بر عنوان فارسی تکیه دارد.
8. `SalesNumber` هم normalization عمومی متن/عدد را دارد و هم قاعدهٔ quantity فروش؛ `ErpLookupPicker` (عمومی) به `SalesNumber` وابسته است.
9. `ErpCrudPage`/`ErpWindowContent`/`ErpRowActionButtons`/`IErpNotifier` در Sales و Security به‌صورت ناهمگون استفاده شده‌اند (فرم‌های Security همان استاندارد busy/error/confirm/reload را ندارند).
10. ابزارهای UI.Shared در یک پوشهٔ `Components` مسطح‌اند؛ کاتالوگ واحد و نمونهٔ composition اجرایی وجود ندارد/به‌روز نیست.
11. سرویس‌های زندهٔ مالک روی 5088/5091 در این مأموریت فقط برای شواهد مرورگر لمس می‌شوند؛ push گیت‌هاب مستقل و خارج از این مأموریت است (403 قبلی؛ بدون تغییر credential/remote).

## ماتریس یافته، اقدام، فایل، تست، وضعیت

| # | مرحله | یافته | اقدام | فایل‌ها | تست | وضعیت |
|---|---|---|---|---|---|---|
| 1 | 1 | audit در namespace Security | انتقال به `Erp.Domain.Common.Auditing` + `Erp.Infrastructure.Common.Auditing` | Domain/Common/Auditing، Infrastructure/Common/Auditing | build + AuditTests/IdentityAuditTests | در حال انجام |
| 2 | 1 | mapping inline Security/Ui | استخراج `IEntityTypeConfiguration`ها؛ حفظ shadow user/FK/filter/converters | Infrastructure/Security/Configurations، Ui/Configurations، DbContextها | EF pending-model-changes + model tests | در حال انجام |
| 3 | 1 | Entities.cs چندمسئولیتی | تفکیک موجودیت‌ها به فایل‌های مسئولیت‌محور | Domain/Security/*.cs | build + tests | در حال انجام |
| 4 | 1 | SecurityAdminService ۴۹۹ خط | تفکیک به همکار/partialهای محدود با حفظ قرارداد/ترنزاکشن | Infrastructure/Security/SecurityAdminService*.cs | SecurityApiTests/StoreTests | در حال انجام |
| 5 | 1 | UnitTest1.cs placeholder | rename به SkeletonTests.cs؛ مرتب‌سازی پوشه‌ای تست‌ها | tests/** | full test | در حال انجام |
| 6 | 2 | URL در صفحات Sales/Security | typed API contracts و انتقال URL/query به adapter/قرارداد | Contracts/Sales، Contracts/Security، BffSalesApi، BffSecurityApi، صفحات | build + صفحه‌ها + Fake APIs | در حال انجام |
| 7 | 2 | حلقه تا ۴۰ facet lookup | جایگزینی با facet صفحه‌ای موجود/حل ماژول بدون truncation؛ cancellation/stale test | SalesOrderListWindow، SalesOrderFilters/Store در صورت نیاز | facet tests + request count/cancel tests | در حال انجام |
| 8 | 3 | ErpDataGrid یکپارچه + reflection/private | استخراج اجزای فیلتر/نما/export/selection؛ حذف reflection از CurrentPage/RenderedColumns تا حد ممکن؛ GridKey/ColumnKey پایدار + سازگاری نماهای قدیمی | Components/ErpDataGrid*، ErpColumnKey*، GridViewStore | GridViewTests/HeaderFilterTests/Export tests + browser | در حال انجام |
| 9 | 4 | SalesNumber و ErpLookupPicker وابسته | استخراج normalize عمومی؛ decouple ErpLookupPicker؛ tests clear/no-match/Persian digits/stale ID | Formatting/TextNormalizer، ErpLookupPicker، SalesNumber | SalesOrderInteractionTests + new tests | در حال انجام |
| 10 | 4 | استفادهٔ ناهمگون shared + پوشه‌بندی | استفادهٔ ErpCrudPage/WindowContent/RowActions/Notifier در Sales و یک مصرف‌کنندهٔ Security واقعی؛ چیدمان Inputs/Grid/Forms/Feedback/Formatting؛ roundtrip input | Components subfolders، Security pages، SalesOrderWindow | full test + browser | در حال انجام |
| 11 | 5 | نبود کاتالوگ/راهنمای صفحه بعد | به‌روزرسانی کاتالوگ کوتاه + composition اجرایی + راهنمای ساخت صفحه | docs/architecture-cleanup.md، docs/erp074-design-system-ux.md، CompositionSampleWindow | build/test | در حال انجام |
| 12 | همه | شواهد نهایی | build/test/node/EF pending/browser owner URL + isolated cleanup | — | گزارش نهایی | در حال انجام |

## وضعیت مرحله‌ها
- Phase 0: ثبت شد.
- Phase 1..5: در حال اجرا؛ هر commit جدا روی `main` پس از build/test/secret scan/`git diff --check`.
