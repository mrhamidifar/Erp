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
| 1 | 1 | audit در namespace Security | انتقال به `Erp.Domain.Common.Auditing` + `Erp.Infrastructure.Common.Auditing`؛ usingها در ۱۹+ مصرف‌کننده به‌روزرسانی شد و namespace قدیمی حذف شد | `src/Erp.Domain/Common/Auditing/AuditedEntity.cs`، `src/Erp.Infrastructure/Common/Auditing/SecurityAuditInterceptor.cs` | build 0/0 + کامل تست‌ها (AuditTests/IdentityAuditTests) | انجام شد (`1e3f9ec`) |
| 2 | 1 | mapping inline Security/Ui | استخراج `IEntityTypeConfiguration`های Security (`IdentityConfigurations`، `SecurityDomainConfigurations`، `SecurityAuditedEntityConfiguration`) و Ui (`UiAuditedEntityConfiguration`، `UiPreferencesConfigurations`)؛ shadow user/FK/filter/converters حفظ شد؛ snapshot/migration جدیدی ساخته نشد | `src/Erp.Infrastructure/Security/Configurations/*`، `src/Erp.Infrastructure/Ui/Configurations/*`، DbContextها | `has-pending-model-changes` هر سه context: «No changes have been made…» + کامل تست‌ها | انجام شد (`1e3f9ec`) + verify EF در مرحله ۵ |
| 3 | 1 | Entities.cs چندمسئولیتی | تفکیک به فایل‌های مسئولیت‌محور (`LoginAudit`, `PermissionNode`, `RolePermission`, `RefreshToken`, `SecuritySetting`, `ActionCatalog`, `NodeKind*`, `PermissionKey`) | `src/Erp.Domain/Security/*.cs` | build 0/0 + کامل تست‌ها | انجام شد (`1e3f9ec`) |
| 4 | 1 | SecurityAdminService ۴۹۹ خط | **بازبینی معمار:** تفکیک اولیه به partial files فقط جابجایی بود و جداسازی مسئولیت محسوب نشد. در commit `b05956c` به همکاران محدود واقعی (`SecurityUserAdmin`، `SecurityRoleAdmin`، `SecurityPermissionAdmin`، `SecuritySettingsAdmin`، `SecurityAuditAdmin`) + facade نازک `SecurityAdminService` + مرز تراکنش مالک‌دار `SecurityAdminDb` منتقل شد؛ `PermissionNodeService.UpdateAsync` برای code+title در یک تراکنش سریالایزبل اضافه شد | `src/Erp.Infrastructure/Security/SecurityAdminService.cs`، `SecurityAdminDb.cs`، `SecurityUserAdmin.cs`، `SecurityRoleAdmin.cs`، `SecurityPermissionAdmin.cs`، `SecuritySettingsAdmin.cs`، `SecurityAuditAdmin.cs`، `src/Erp.Application/Security/PermissionNodeService.cs` | `SecurityAdminCollaboratorTests` (rollback واقعی role-write + retry، رد title خالی بدون rename) + کامل تست‌ها | انجام شد (`1e3f9ec` انتقال اولیه؛ اصلاح واقعی `b05956c`) |
| 5 | 1 | UnitTest1.cs placeholder | rename به `SkeletonTests.cs` و مرتب‌سازی تست‌ها در `Applications/Sales|Security` و `Domain/Sales|Security` | `tests/Erp.Domain.Tests/SkeletonTests.cs`، `tests/**` | کامل تست‌ها | انجام شد (`1e3f9ec`) |
| 6 | 2 | URL در صفحات Sales/Security | افزودن متدهای تایپ‌دار و `SalesApiRoutes`/`SecurityApiRoutes`؛ انتقال URL/query به Bff adapterها؛ fake APIها و تست‌ها هم‌سان شدند؛ مسیرهای HTTP بدون تغییر | `src/Erp.Contracts/Sales/*`، `src/Erp.Contracts/Security/ISecurityApi.cs`، `src/Erp.App.Web/Sales/BffSalesApi.cs`، `src/Erp.App.Web/Security/BffSecurityApi.cs`، صفحات Sales/Security | تست‌های جدید `SecurityApiRoutesTests` + Fake APIهای موجود + کامل تست‌ها | انجام شد (`836d7ec`، تکمیل `3444f82`) |
| 7 | 2 | حلقه تا ۴۰ facet lookup | حذف `.Take(40)`؛ جست‌وجوی گروه همهٔ صفحات facet صفحه‌ای را با `CancellationToken`/stale guard می‌خواند تا لیست کامل گروه‌ها حفظ شود (بدون endpoint جدید و بدون تغییر schema) | `src/Erp.UI.Shared/Sales/SalesOrderListWindow.razor` + `BffSalesApi` | facet tests موجود + کامل تست‌ها + browser facet «ثبت شده ۶» | انجام شد (`836d7ec`) |
| 8 | 3 | ErpDataGrid یکپارچه + reflection/private | استخراج `ErpGridToolbar`، `ErpGridSettingsPanels`، `ErpColumnHeader`، `ErpGridExportRunner`، `ErpGridColumnKeys`/`ErpGridColumnInfo`؛ کلید پایدار ستون (`ColumnKeys`) با سازگاری عنوان‌محور نماهای قدیمی؛ reflection/private MudDataGrid فقط در adapter کوچک `MudDataGridAdapter` متمرکز شد | `src/Erp.UI.Shared/Components/Grid/*`، `Export/ErpGridExportRunner.cs`، `Sales/SalesOrderListWindow.razor` | تست‌های GridView/HeaderFilter/Export/ContextMenu/Bulk + 38 تست منتخب + کل UI.Shared (155) + browser owner/isolated | انجام شد (`97d00e7`، تکمیل `3444f82`؛ adapter باقی است) |
| 9 | 4 | SalesNumber و ErpLookupPicker وابسته | `ErpTextNormalizer` عمومی در Contracts؛ `SalesNumber.Normalize` wrapper سازگار؛ `ErpLookupPicker` از Sales/Forms جدا و به normalizer عمومی وصل شد؛ تست‌های گردش ورودی/Persian digits/clear/no-match/stale ID | `src/Erp.Contracts/Formatting/ErpTextNormalizer.cs`، `Inputs/ErpLookupPicker.razor`، `Forms/SalesNumber.cs`، `tests/.../Forms/InputWrapperTests.cs` | `InputWrapperTests` 4/4 + SalesOrderInteractionTests + کامل تست‌ها + browser فرم مالک (۴۹۰ مشتری، Persian display، free-text clear) | انجام شد (`3444f82`) |
| 10 | 4 | استفادهٔ ناهمگون shared + پوشه‌بندی | `RolesWindow` به `ErpCrudPage` + `ErpRowActionButtons` + `IErpNotifier` (از طریق ErpCrudPage) منتقل شد؛ `UsersWindow` از `ErpRowActionButtons` (+ExtraActions) و `IErpNotifier` استفاده می‌کند؛ اجزا به `Components/{Inputs,Grid,Forms,Feedback}` و `Formatting` منتقل و namespace با `@namespace` حفظ شد؛ نمونهٔ اجرایی `composition-sample` و Sales مصرف‌کننده‌اند | `Security/RolesWindow.razor`، `Security/UsersWindow.razor`، `Components/Feedback/ErpRowActionButtons.razor`، subfolders، `Formatting/*` | `SecurityWindowTests` 9/9 + `InputWrapperTests` 4/4 + کامل تست‌ها + browser owner/isolated | انجام شد (`3444f82`)؛ UI امنیت مرورگر blocked (Security:Enabled=false / نیاز ورود مالک) |
| 11 | 5 | نبود کاتالوگ/راهنمای صفحه بعد | کاتالوگ کوتاه مسئولیت/محل/مصرف‌کننده + چک‌لیست ۸ مرحله‌ای ساخت صفحهٔ بعدی + ارجاع در design-system؛ `composition-sample` حفظ و تأیید شد | `docs/ui-component-catalog.md`، `docs/erp074-design-system-ux.md`، `CompositionSampleWindow.razor` | docs review + build/test | انجام شد (همین commit مرحله ۵) |
| 12 | همه | شواهد نهایی | build 0/0؛ تست کامل 289 پاس + 1 skip؛ node tests PASS؛ EF pending هر ۳ context بدون تغییر؛ secret scan بدون مقدار حساس؛ browser owner 5088 (layout/filter/sort/views/columns/mobile/max/dirty guard/lookup)؛ browser isolated 5188 (CRUD create/edit/delete + readback، view save/delete، pin/cleanup)؛ screenshotها در scratch | `docs/qc-acceptance-remediation.md` (ارجاع متقابل)، scratch evidence | همه اجرا شد؛ UI امنیت مرورگر blocked (بدون ورود امن مالک/vault) | انجام شد؛ محدودیت امنیت مرورگر مستند |

## وضعیت مرحله‌ها
- **Phase 0** — مبنا و فهرست: `53a90bc` (سند مبنا، پنجره‌ها، مصرف‌کنندگان).
- **Phase 1** — ساختار دامنه/زیرساخت: `1e3f9ec` (audit مشترک، Configurationهای EF، تفکیک Entities و SecurityAdminService، rename تست).
- **Phase 2** — قراردادهای تایپ‌دار API: `836d7ec` (Sales/Security typed contracts + routes، حذف truncation ۴۰تایی facet با pagination کامل و cancellation).
- **Phase 3** — گرید ترکیب‌پذیر: `97d00e7` (toolbar/settings/column-header/export runner/column keys/adapter).
- **Phase 4** — ورودی/اعلان/پوستهٔ مشترک: `3444f82` (normalizer عمومی، decouple LookupPicker، ErpCrudPage/RowActions/Notifier در Security، پوشه‌بندی).
- **Phase 5** — کاتالوگ و شواهد نهایی: همین commit مستندات (کاتالوگ، design-system، CURRENT_STATE، این ماتریس).
- هر مرحله جدا روی `main` با build/test/secret scan/`git diff --check` commit شد؛ هیچ branch/worktree جدید، migration/update/seed/schema change، تغییر Erp2/راهکاران، reset/force/delete branch یا push در این مأموریت انجام نشد.

## شواهد مرحله ۵ (خلاصه؛ بدون secret)

| مورد | نتیجه واقعی |
|---|---|
| Build | `dotnet build Erp.sln` → 0 Warning / 0 Error |
| Tests | `dotnet test Erp.sln --no-build` → **289 passed / 0 failed / 1 skipped** (Application 28، Domain 23، Api 34، App.Web 22، Infrastructure 27+1 skip، UI.Shared 155) |
| Node | `node tests/bff-idle.test.mjs` PASS؛ `node tests/shell-gridnav.test.mjs` PASS |
| EF pending model | هر ۳ context (`Sales`, `UiPreferences`, `Security`): «No changes have been made to the model since the last migration.» |
| Owner URL 5088 (read-only) | لیست ۶ ردیف، footer داخل پنجره، بدون overflow افقی در normal/max/mobile 390×844؛ header filter/facet/apply/clear؛ sort؛ columns panel؛ saved-views panel بدون خطا (`[]`)؛ popup فیلتر در viewport/window؛ dirty guard فرم («تغییرات ثبت‌نشده دارید…») و discard؛ customer lookup ۴۹۰ آیتم کامل؛ اعلان/خطا صفر؛ داده Erp2 بدون تغییر (۶ سفارش، pin موجود id=3 حفظ) |
| Isolated 5188 (fixture) | ثبت سفارش واقعی `052740111` با UI → readback API (id 208، یک قلم `05274011101`، مقدار 12.5، count 106→107)؛ ویرایش مقدار به 7.25 → readback؛ حذف از UI/API → count 106 و GET 404؛ saved view `QC-P5-View` save/delete؛ pin سفارش 208 → readback سپس delete (pin 6 حذف؛ فقط pin fixture 5 ماند) |
| UI امنیت مرورگر | **blocked**: `Security:Enabled=false` در محیط dev مالک و ورود امن تعاملی/vault برای ۵۱۸۸/۵۰۸۸ در دسترس نیست؛ auth خاموش/جعل نشد؛ پنجره‌های امنیت با bUnit (`SecurityWindowTests` 9/9) و `SecurityApiRoutesTests` پوشش دارند |

تصاویر/خروجی خام: `~/.hermes/profiles/erp-developer/cache/scratch/architecture-cleanup-evidence/` (01..11) و `ef-pending-model-check.txt`؛ snapshotها/دستورها بدون مقدار حساس.


---

## بستن وب و بازبینی معمار (2026-12-20 — ادامه از `f573747`)

دامنهٔ این دور فقط WEB بود؛ Android کاملاً معوق، Windows فقط اسکلت untracked مالک (خارج commit‌های وب و حفظ‌شده)، iOS/Linux خارج دامنه. Erp2/راهکاران/config/auth bypass/credential تغییر نکردند؛ یک writer روی `main`. مبنای پذیرش: build 0/0 و 289 تست قبلی توسط معمار تأیید شده بود؛ بقیهٔ پذیرش در این دور بررسی/اصلاح شد.

### اصلاحات این دور (commitهای کوچک وب پس از gates)
- `b05956c` — `refactor(security): extract bounded admin collaborators with owned transactions`:
  - partial files حذف و پنج همکار واقعی با مسئولیت محدود و facade نازک ساخته شد؛ `SecurityAdminDb.InTransactionAsync` مرز تراکنش واحد برای عملیات چندمرحله‌ای User/Role/Grant است (rollback + `ChangeTracker.Clear()` + `Commit`).
  - `PermissionNodeService.UpdateAsync` کد (با rekey زیردرخت) و عنوان را پس از validate در یک تراکنش `Serializable` ذخیره می‌کند؛ عنوان خالی دیگر rename را نیمه‌کاره نمی‌گذارد.
  - تست‌ها: `User_update_rolls_back_display_name_when_role_assignment_fails_and_retry_commits_atomically` و `Node_update_rejects_blank_title_without_renaming_and_commits_valid_code_and_title_together`.
- `e996e25` — `test(grid): cover adapter isolation, key migration and facet pagination/cancellation`:
  - `MudDataGridAdapter` تنها محل reflection/private MudBlazor است؛ تست مستقیم adapter (`MudDataGridAdapterTests`) اضافه و `InternalsVisibleTo` تست ثبت شد. grep کد نشان می‌دهد هیچ `GetField/GetMethod/BindingFlags/NonPublic` بیرون adapter در Grid نیست.
  - تست‌های کلید/سازگاری: old title، new stable key، mixed old/new، duplicate/unknown title (هرگز حدس نمی‌زند)، fallback `title:`؛ تست state isolation بین دو گرید با store مشترک.
  - تست‌های facet: call count دقیق ۳ برای ۶۰ گروه/۴۵ تطبیق (initial + pages 1,2 با size 50)؛ آزمون کامل ۱۲۰ گروه با ۳ صفحه facet (صفحات 1,2,3)، نمایش ۳۰→۶۰→۹۰→۱۲۰ و حضور `1120`، تعداد دقیق ۱۳ فراخوانی پس از pagination کامل UI؛ آزمون لغو صفحهٔ دوم در حال پرواز با پاسخ دیرهنگام stale که نتیجهٔ جستجوی جدید را بازنویسی نمی‌کند و صفحهٔ سوم قدیمی ارسال نمی‌شود (old calls=2، کل=5).
  - تست حفظ registry: دقیقاً ۱۳ پنجره با کد/ترتیب/ComponentType/ModulePath و ۱۰ PermissionKey؛ مصرف‌کنندگان واقعی Sales/Security حفظ شدند.
- commit مستندات همین بخش (Phase 5 web closure).

### Web closure matrix (وضعیت واقعی پایان این checkpoint — نه اعلام completion کلی)

| # | بند | وضعیت | شاهد / مسیر |
|---|---|---|---|
| 1 | SecurityAdminService جداسازی واقعی + تراکنش صحیح | **بسته** (`b05956c`) | `src/Erp.Infrastructure/Security/Security*.cs`؛ تست‌های rollback/atomic در `tests/Erp.Infrastructure.Tests/Security/SecurityAdminCollaboratorTests.cs` |
| 2 | Grid private reflection فقط adapter کوچک مستند/تست‌شده | **بسته** (`e996e25`) | `Components/Grid/MudDataGridAdapter.cs` + `tests/Erp.UI.Shared.Tests/Grid/MudDataGridAdapterTests.cs`؛ grep بدون reflection بیرون adapter |
| 3 | Key migration old/new/duplicate-title و state isolation | **بسته** (`e996e25`) | `tests/Erp.UI.Shared.Tests/Grid/GridViewTests.cs` (تست‌های MapSavedEntries، key پایدار، duplicate title، دو گرید/store مشترک) |
| 4 | Facet cancellation/stale/full completeness/call count | **بسته** (`e996e25`) | `tests/Erp.UI.Shared.Tests/Sales/SalesFacetLookupTests.cs` (۵ تست) |
| 5 | EF no-model-drift هر سه context بدون نوشتن DB | **بسته** | `scratch/web-closure-evidence/ef-model-drift.txt` — اتصال design-time عمداً unreachable (`127.0.0.1:1`) و هر سه context: «No changes have been made to the model since the last migration.» |
| 6 | ۱۳ پنجره registry و consumerهای Sales/Security | **بسته** | `tests/Erp.UI.Shared.Tests/Shell/RegistryContractTests.cs` (`WindowRegistryInventoryTests`) + مصرف‌کنندگان واقعی در `Sales/` و `Security/` |
| 7 | Browser واقعی مالک 5088 + API 5091 (read-only regression) | **بسته** | `scratch/web-closure-evidence/owner-regression.json`، `owner-01..06*.png`، `api-5091-regression.txt`: RTL/فوتر/بدون overflow در normal/max/mobile؛ ۶ فیلتر سرستون و ۶ sort؛ فیلتر متنی اعمال/پاک‌سازی و facet وضعیت؛ sort asc/desc؛ پنل ستون‌ها با ۷ کلید پایدار؛ پنل نماها بدون خطا؛ برچسب «حذف پین» ردیف پین‌شده بدون تغییر داده؛ Ctrl+K باز و Escape فقط پالت را بست (پنجره باز ماند)؛ F2 فرم ویرایش را باز کرد و بدون ذخیره بسته شد؛ Dirty Guard با Tab/blur و بستن بدون ذخیره؛ دانلود واقعی Excel (7072B) و PDF (22258B) و حذف فایل‌های دانلودی؛ ۹ endpoint خواندنی API 5091 همه 200 |
| 8 | CRUD/view/pin/export/pager روی fixture ایزوله 5188 + cleanup/readback | **بسته** | `scratch/web-closure-evidence/isolated-grid.json`، `isolated-crud.json`، `isolated-01..06*.png`: صفحه‌بندی ۶ صفحه/۱۰۶ ردیف، صفحه ۲/۶، سایز ۵۰→۳ صفحه؛ فیلتر از صفحه ۲ صفحه را به ۱ برگرداند؛ view ذخیره/اعمال/بعد reload/حذف (نمای fixture حفظ شد)؛ pin ردیف fixture خاموش/روشن (نتیجه فعال بازگشت)؛ ثبت UI سفارش `052750112` → readback API id 1002/item `05275011201`/qty 9.5/count107؛ ویرایش UI qty→7.75 و readback؛ حذف UI با confirm → count106 و GET 404؛ دانلود Excel 9613B و PDF 39831B و حذف فایل‌ها؛ پاک‌سازی فعال: فقط view `نمای QC` و pin ردیف 106؛ ردیف soft-deleted فقط در DB ایزولهٔ disposable می‌ماند؛ Erp2 بدون تغییر (۶ سفارش، pin id=3، views=[]) |
| 9 | Security browser واقعی با SecurityEnabled=true در QA ایزوله + ورود امن vault/مالک | **باز / BLOCKED** | blocker دقیق: vault برای originهای `https://localhost:5088`/`5188` یا APIهای `5091`/`5195` هیچ login ذخیره‌شده‌ای ندارد (بررسی metadata با `browser_vault action=list`؛ بدون چاپ secret)؛ نسخهٔ مالک `Security:Enabled=false` و اسکریپت QA فعلی هم عمداً false اجرا می‌کند. حداقل اقدام لازم مالک: یک نمونهٔ QA ایزوله با `Security:Enabled=true` (DB QA جدا) فعال کند و login همان origin QA را در vault ثبت کند (یا ورود تعاملی امن خودش در مرورگر انجام دهد)؛ تغییر config مالک/auth bypass/رمز در ابزار مجاز نیست. پوشش فعلی فقط bUnit `SecurityWindowTests` (9) و `SecurityApiRoutesTests` است، نه ادعای بسته‌شدن مرورگر امن |
| 10 | GitHub sync main + حذف QC branch پس از sync | **در انتظار اقدام پایان دور** | پیش از push: remote خوانده شد (`main=a1d554c`، `fix/qc-acceptance=83705fe`)، credential store با کاربر `sanagitadmin` موجود، `gh api repos/mrhamidifar/Erp` مجوز `push:true` را گزارش کرد؛ outgoing secret scan و push معمولی حداکثر یک‌بار پس از commit مستندات/گیت‌ها انجام و نتیجه در گزارش نهایی ثبت می‌شود؛ در صورت 403 توقف بدون تکرار. QC branch فقط پس از sync موفق main و تأیید ancestor حذف می‌شود |

### محدودیت‌ها و خارج از دامنه (برای blocker وب شمرده نمی‌شوند)
- Windows skeleton untracked (`Erp.Windows.sln`، `src/Erp.App.Windows/`) مالک حفظ شد و در هیچ commit وب نیامد؛ build/توسعه Windows خارج از این دور است.
- Android معوق؛ iOS/Linux خارج دامنه؛ AI/autosave/bulk status خارج دامنه و برای بستن وب ساخته نشد.
- تست SQL opt-in `SalesNumberingSqlTests` همچنان skip است (نیاز env ایزوله دارد؛ در این دور DB لمس نشد).
- Security-enabled QA browser تنها بند باز وب است؛ نیازمند اقدام مالک در vault/محیط QA.
