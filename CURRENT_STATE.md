# CURRENT STATE — ERP

آخرین به‌روزرسانی: 2026-12-21 (تغییر برچسب نمایشی به «تاریخ تحویل» + جریان «ثبت و جدید»/«جدید» و readback امن در فرم Sales؛ migration جدید انجام نشد؛ Android معوق)

## Git
- **Branch policy (مالک، 2026-12-19): کار مستقیم روی `main` مجاز و پیش‌فرض است؛ ساخت هیچ شاخهٔ جدید محلی/remote ممنوع (no new branches).** جزئیات در `AGENTS.md` بخش 3.5.1.
- Current Branch: `main`
- HEAD/commits اخیر: `532b54f` (redirect صفحه login در حالت SecurityEnabled=false) → `7f0ff04` (فیلدهای Domain/Contracts/EF/Service/Migration + تست‌ها) → `c3dd66d` (فرم اقلام Sales + PDF + تست‌های UI) → `1418689` (مستندات/AGENTS) → `c97db21` (چیدمان بدون overflow افقی/برش کنترل در normal/max/mobile) → `85c1ec1` (مستندات نهایی چیدمان) → `0659d36` (برچسب «تاریخ تحویل» + جریان ثبت و جدید/جدید/readback) → commit مستندات جاری. `Erp.Windows.sln` و `src/Erp.App.Windows/` متعلق به مالک حفظ شده‌اند و خارج commit‌های این بسته‌اند.
- sync قبلی موفق: remote `origin/main` = `8e70733` و شاخهٔ `fix/qc-acceptance` محلی/remote حذف شد؛ تغییرات جدید **ahead از remote** هستند (نه blocker تاریخی 403). push این بسته طبق دستور مالک انجام نمی‌شود.
- Worktree: پاک پس از commit نهایی CSS/Razor و همین commit مستندات؛ فایل‌های scratch (شواهد/پروب‌ها) خارج repo هستند و commit نمی‌شوند.

## Build / Test (آخرین تأیید — پس از تغییر برچسب و جریان ثبت و جدید Sales)
- Build: 0 خطا / 0 هشدار (`dotnet build Erp.sln --no-restore`)
- Test: **321 پاس / 0 شکست / 1 skip** (تست SQL opt-in): Application 32, Domain 24, App.Web 25, Infrastructure 30 (+1 skip), UI.Shared 176, Api 34 — پس از diff نهایی؛ تست‌های affected `SalesOrderItemFieldsTests` + `SalesOrderInteractionTests` + `SalesOrderRegisterAndNewTests` **45/45 پاس**. JS: `node tests/bff-idle.test.mjs` و `node tests/shell-gridnav.test.mjs` PASS.
- EF pending model (هر سه context): «No changes have been made to the model since the last migration.»
- JS tests: `node tests/bff-idle.test.mjs` PASS؛ `node tests/shell-gridnav.test.mjs` PASS
- EF pending model (هر سه context): «No changes have been made to the model since the last migration.»
- Secret scan خروجی public: صفر تطابق مقادیر حساس واقعی config؛ فقط placeholder/identifierهای کد (گزارش در scratch، بدون مقدار).
- شواهد مرورگر این دور: `scratch/web-closure-evidence/` (owner-regression.json، isolated-grid.json، isolated-crud.json، api-5091-regression.txt، ef-model-drift.txt، runtime-stale-check.txt، post-restart-smoke.json، screenshotها)؛ owner 5088 read-only regression کامل و isolated 5188 CRUD/cleanup/readback موفق؛ UI امنیت مرورگر با SecurityEnabled=true در QA ایزوله blocked است چون vault برای localhost:5088/5188/5091/5195 ورودی ندارد (نیازمند افزودن login QA به vault یا ورود تعاملی مالک؛ بدون bypass/رمز در ابزار).

## وضعیت تأییدشده ماژول‌ها
- Security: کامل (ERP-042..052)، merge‌شده روی main (70272bd)، فعلاً با flag غیرفعال (Security:Enabled=false). کد حذف نشده.
- Sales: فرم ثبت سفارش مشتری کامل (ERP-056 تا 070): گروه در هدر، شماره‌ساز ۹/۱۱ رقمی، واحد خودکار از راهکاران، لیست با فیلتر/سورت/پیجینگ، CRUD کامل. افزودهٔ 2026-12-20: هر قلم `SalesRequestedShipByDate` (date nullable، برچسب نمایشی «تاریخ تحویل») و `IsPriority` (bit NOT NULL default 0، checkbox «اولویت‌دار») در Domain/EF/Contracts/Service/Store/فرم/PDF + migration افزایشی `20261220080741_AddSalesItemShipDateAndPriority`؛ تست‌ها: 1 Domain + 2 Contract JSON + 2 Service + 1 Model + 1 SQLite persistence + 6 UI + تکمیل 2 تست موجود. نام API/DB/SalesRequestedShipByDate و معنای درخواست فروش برای ارسال تغییر نکرد؛ برچسب در فرم/thead/data-label/PDF/تست‌ها «تاریخ تحویل» است.
- UI Shared (ERP-073/074): کامپوننت‌های مشترک (ErpDataGrid، ErpCrudPage، ErpWindowContent، ErpRowActionButtons، ...)، استاندارد UX/Design System، خروجی Excel/PDF/چاپ، کلیک راست گرید، انتخاب گروهی، نمای ذخیره‌شده، جستجوی سراسری، پالت فرمان، میان‌برها، سبد بازیافت، نوتیفیکیشن سراسری.

## Taskهای تکمیل‌شده (روی feature/ui-components)
- ERP-060..070 (Sales) — commitها: 27d3845 … 952cdcf
- ERP-071 (Orchestrator v2.0 / AGENTS.md / CURRENT_STATE) — 8446c27
- ERP-073 (کامپوننت‌های مشترک)
- ERP-074 (استاندارد Design System/UX؛ زیرکارها: ERP-074-6..15 از جمله ERP-074-12 fix context menu — 6947ec4، ERP-074-13 selection/bulk، ERP-074-14 recycle bin، ERP-074-15 palette/snackbar/tooltips)
- رفع QC تحویل‌گیری ERP-074 (QC01..QC09) روی fix/qc-acceptance — گزارش: docs/qc-acceptance-remediation.md
- چک‌پوینت ۲: QC02 ترتیب ستون ذخیره‌شده (`0126d36`) + خروجی Excel/PDF مطابق نمای اعمال‌شده/ستون مخفی/بدون checkbox-actions (`bee7615`) با regression واقعی XLSX و PDF؛ بازآزمون مرورگری QC01/03/04/05/06/07 و فیلتر نمونه؛ ماتریس ۱۳ پنجره ثبت شد. UI امنیت (۷ پنجره + login/cookie/session) blocked: نیاز به ورود واقعی مالک/vault با Security:Enabled=true (vault ورودی localhost:5188/5195/5088/5091 ندارد؛ admin ایزوله MustChangePassword=1).
- چک‌پوینت ۳: بازیابی سطل زباله با fixture خودم (شماره/آیتم‌ها/لیست/اعلان) و cleanup readback؛ ماتریس پوسته (light/dark، ۵ پنجره، ۸ جهت resize، snap چپ/راست/بالا=Maximized، min/max/restore/close، Ctrl+K/S/F، F2، Tab/arrows، refresh/deeplink، موبایل 390×844) با شواهد؛ دو باگ واقعی کشف و رفع شد: clamp اشتباه resize لبهٔ چپ/بالا (`b6bfc4e`) و گیر کردن پیمایش کیبورد در thead که F2 را غیرقابل‌استفاده می‌کرد (`0eda376` + تست JS `504d8bf`). bulk status فقط تحلیل+پیشنهاد (transition مصوب وجود ندارد: تنها وضعیت `registered/ثبت شده`). UI امنیت همچنان blocked (بدون ورود امن مالک/vault).

## افزودن فیلدهای قلم سفارش Sales (2026-12-20)
- **قرارداد داده:** فقط دو ستون جدید در `sales.SalesOrderItem`: `SalesRequestedShipByDate date NULL` و `IsPriority bit NOT NULL DEFAULT (CONVERT([bit],(0)))`؛ بدون جدول/enum/سطوح اولویت، بدون validation تاریخ گذشته/الگوریتم برنامه‌ریزی، بدون aggregate جدید در گرید هدر.
- **کد/تست:** commitهای `7f0ff04` و `c3dd66d`؛ تست‌های RED قبل از اصلاح service/UI اجرا شد (2 service failed + 6 UI failed) و سپس GREEN. build 0/0، تست‌ها 311 پاس + 1 skip، node tests PASS.
- **Migration QA ایزوله (`ERP_QC_Fix_5371d35f26`):** قبل: 15 ستون، تاریخچه 3 ردیف، `orders_active=106`, `items_all=4`, `items_live=1`, checksum ستون‌های قبلی `-437202848`؛ اعمال فقط همان migration → 17 ستون، تاریخچه 4 ردیف، ستون‌ها `date NULL` و `bit NOT NULL default CONVERT([bit],(0))`؛ checksum/شمارش‌ها یکسان و همهٔ ردیف‌های قبلی `NULL/0`. شواهد: `scratch/sales-item-fields-evidence/qa-pre-migration.txt`، `qa-migration-apply.log`، `qa-post-migration.txt`.
- **Migration Erp2 (`192.168.11.82/Erp2`):** پیش‌بررسی فقط‌خواندنی: `server=9b118142cfcb db=Erp2`، تاریخچه 3 ردیف، 15 ستون، `orders_all=16 orders_active=6 items_all=27 items_live=9`, checksum `1580037479`. backup: `BACKUP DATABASE [Erp2] ... WITH COPY_ONLY, INIT, CHECKSUM` → فایل `/var/opt/mssql/data/Erp2_sales_item_pre_20261220_092520.bak` (Full، ۱۴٬۷۷۰٬۱۷۶ bytes، `damaged=False`, `has_backup_checksums=True`)، سپس `RESTORE VERIFYONLY ... WITH CHECKSUM` موفق. اعمال فقط `20261220080741_AddSalesItemShipDateAndPriority` → تاریخچه 4 ردیف، 17 ستون، `IsPriority bit NOT NULL default CONVERT([bit],(0))` و `SalesRequestedShipByDate date NULL`؛ `orders_all=16 orders_active=6 items_all=27 items_live=9` و checksum `1580037479` بدون تغییر؛ همهٔ 27 ردیف قبلی `NULL/0`. شواهد: `scratch/sales-item-fields-evidence/erp2-{pre-migration,backup-verify,post-migration}.txt`، `erp2-backup-handle.txt`، `erp2-migration-apply.log`.
- **Browser:** QA 5188 CRUD با دو قلم مستقل: ایجاد `052750113` (date `2026-12-30` + priority true؛ قلم دوم NULL/false)، ویرایش true→false/date→NULL و false→true/date→`2027-01-15`، readback API/UI/DB، حذف و cleanup (orders_active=106، GET سفارش 404، دادهٔ fixture قبلی دست‌نخورده). owner 5088 فقط read-only: `/login` 302 به `/`، 6 سفارش و pin دست‌نخورده، فرم سفارش `052690010` ستون‌های جدید را با مقادیر disabled NULL/false نشان می‌دهد.
- **چیدمان نهایی (commit `c97db21`):** جدول در normal/max بدون اسکرول افقی داخل `.sales-table-scroll` (مقادیر scrollWidth/clientWidth: QA normal 954/954، max 1388/1388؛ owner normal 922/922) و در عرض کمتر از 920px (mobile) ردیف‌ها کارت عمودی می‌شوند (QA 366/366، owner 332/332) با اسکرول عمودی داخل `.erp-window-body` و بدون کنترل خارج‌شده یا برش‌خورده (تمام 16 کنترل در هر حالت داخل سلول/پنجره؛ labelClip=0). شواهد نهایی: `scratch/sales-item-fields-evidence/{qa-layout.json,owner-readonly-layout.json,qa-form-normal.png,qa-form-maximized.png,qa-form-mobile.png,qa-form-mobile-fields.png,owner-readonly-fields.png,owner-readonly-mobile.png,owner-readonly-mobile-fields.png}`. اسکرین‌شات‌های `qa-created-readback.png`، `qa-updated-readback.png`، `qa-deleted-cleanup.png` شاهد عملکردی CRUD پیش از CSS نهایی‌اند (در `EVIDENCE-NOTE.md` مستند شد). بررسی read-only نهایی migration/schema: QA تاریخچه 4 ردیف/17 ستون/orders_active=106/items_live=1 و Erp2 تاریخچه 4 ردیف/17 ستون/orders_active=6/items_live=9/checksum قبلی `1580037479` بدون تغییر؛ هیچ migration/backup/CRUD جدیدی اجرا نشد (`qa-readonly-schema-check.txt`, `erp2-readonly-schema-check.txt`).

## تغییر دامنه UX و برچسب فرم Sales (2026-12-21 — commit `0659d36`)
- **برچسب نمایشی:** فقط rename نمایشی «ارسال ترجیحی تا» → «تاریخ تحویل» در فرم/thead/data-label/ErpDatePicker/PDF/تست‌ها؛ API/DBSalesRequestedShipByDate و معنای درخواست فروش برای ارسال بدون تغییر؛ هیچ migration/backup/seed/CRUD روی Erp2 یا تغییر schema انجام نشد.
- **UX ثبت و جدید:** در حالت create/copy دکمه `ثبت و جدید` کنار `ثبت سفارش`؛ ثبت عادی سند را read-only می‌کند و دکمه `جدید` را روی read-only فعال می‌گذارد (با dirty guard در صورت وجود dirty). reset واقعاً create mode است (OrderId/CopyAsNew/StartEditable اولیه، شماره خالی، یک ردیف خالی، پاک‌شدن customer/group/type/notes/priority/date قلم، تاریخ امروز، فوکوس مشتری) و پیام موفقیت با شماره سفارش قبلی حفظ می‌شود. inline از طریق `NewRequested` والد را پاک می‌کند و نمونهٔ پایدار می‌ماند. Ctrl+S/update موفق خودکار create نمی‌شود. busy/doubleclick محافظت دارد.
- **readback امن:** POST/PUT موفق + GET ناموفق = بدون resubmit، بدون reset و بدون پاک‌شدن dirty؛ نمایش پیام ثبت/ذخیره‌شده + شماره و دکمهٔ `تلاش دوباره برای بازخوانی`؛ فقط GET تکراری اجرا می‌شود و نوتیف لیست یک‌بار در POST/PUT است. تست‌های جدید `SalesOrderRegisterAndNewTests` (10 تست) + affected 45/45 پاس. JS `focusCustomer` اضافه شد.
- **Browser/QA:** ایجاد دو سفارش موقت روی fixture ایزوله (`052760114` با تاریخ تحویل `2026-12-31` و اولویت‌دار=true؛ `052760115` ساده) از طریق `ثبت و جدید` و `ثبت سفارش`+`جدید`؛ reset/focus/read-only/دکمه‌های footer مشاهده شد؛ سپس هر دو از UI حذف و readback DB: هر دو سفارش/اقلام soft-delete، `orders_active=106`, `items_live=1`, `totalCount=106`. شواهد: `scratch/sales-register-new-evidence/` (`qa-register-and-new-reset.png`, `qa-register-readonly-new-button.png`, `qa-new-button-reset.png`, `qa-register-new-{normal,max,mobile}.png`, `qa-register-new-layout.json`, `qa-temp-orders-cleaned.png`, `owner-readonly-delivery-label.png`, `EVIDENCE-NOTE.md`).
- **Layout:** normal پنجره 1008px → scroll/table 954/954؛ max 1388/1388؛ mobile 364/364 با thead مخفی و سه دکمهٔ footer داخل پنجره؛ برچسب‌های «تاریخ تحویل» و «اولویت‌دار» نمایان و بدون کنترل خارج از viewport. owner read-only: برچسب‌ها «تاریخ تحویل»، برچسب قدیمی صفر، همهٔ ورودی‌ها disabled و `جدید` فعال؛ فقط GET/read-only. در readback نهایی Erp2 schema بدون تغییر (4 migration، 17 ستون دو فیلد جدید با تعریف قبلی) و 7 سفارش فعال/11 قلم live دیده شد؛ سفارش `052760015` (id 17) ثبت امروز است و توسط این بسته ایجاد نشد (نوشتن مالک انجام نشد).
- **Runtime:** owner Web `https://localhost:5088` و API `http://127.0.0.1:5091` و QA Web `https://localhost:5188` و API `http://127.0.0.1:5195` بالا؛ `/login` هر دو 302→`/`، شل/API کسب‌وکار 200، `/api/security/users` owner 503 `security_disabled`؛ configهای ignored دست‌نخورده و `SecurityEnabled=false`؛ push نشد.

## بستن وب (2026-12-20 — checkpoint، نه completion کلی)
- `b05956c`: جداسازی واقعی `SecurityAdminService` به پنج همکار محدود + `SecurityAdminDb` با تراکنش مالک‌دار؛ `PermissionNodeService.UpdateAsync` اتمیک؛ تست‌های rollback/atomic سبز.
- `e996e25`: تست مستقیم `MudDataGridAdapter` (تنها محل reflection)، تست‌های key migration/duplicate title/state isolation، facet full/call-count/cancel-stale، و حفظ ۱۳ پنجره registry.
- شواهد مرورگر owner 5088/API 5091 و fixture ایزوله 5188 در `scratch/web-closure-evidence/` (owner-regression.json، isolated-grid.json، isolated-crud.json، api-5091-regression.txt، ef-model-drift.txt، screenshots)؛ EF pending-model-changes هر سه context با اتصال unreachable بدون تغییر مدل.
- تنها بند باز وب: Security browser با `Security:Enabled=true` در QA ایزوله و ورود امن vault/مالک — vault برای localhost:5088/5188/5091/5195 ورودی ندارد؛ نیازمند افزودن login QA به vault یا ورود تعاملی مالک؛ auth bypass/رمز در ابزار استفاده نشد.
- Windows/Android جزو blocker وب نیستند؛ GitHub sync/QC branch در انتهای گزارش ثبت می‌شود.

## پاک‌سازی معماری/توسعه‌پذیری (2026-12-19 — تکمیل‌شده روی main لوکال)
- مراحل ۰ تا ۵ کامل شد: audit مشترک (`Common/Auditing`)، Configurationهای EF برای Security/Ui با snapshot بدون تغییر، تفکیک Entities/SecurityAdminService، قراردادهای تایپ‌دار Sales/Security + routes/adapterها، حذف truncation ۴۰تایی facet با pagination کامل و cancellation، ترکیب‌پذیری ErpDataGrid (toolbar/settings/column-header/export runner/column keys/adapter)، `ErpTextNormalizer` عمومی و decouple کردن `ErpLookupPicker`، استفادهٔ `ErpCrudPage`/`ErpRowActionButtons`/`IErpNotifier` در Roles/Users، چیدمان `Components/{Inputs,Grid,Forms,Feedback}` و `Formatting`.
- کاتالوگ کوتاه + راهنمای ساخت صفحهٔ بعدی: `docs/ui-component-catalog.md`؛ ماتریس/شواهد کامل: `docs/architecture-cleanup.md`.
- رفتار کسب‌وکار، ۱۳ پنجره/registry/permission، UI ظاهری (به‌جز استفادهٔ استاندارد RolesWindow از پوستهٔ ErpCrudPage/RowActionButtons)، مسیرهای HTTP، شماره‌سازی، snapshot راهکاران، RBAC، soft-delete، audit و بدون migration/تغییر داده Erp2 حفظ شد.

## Taskهای منسوخ / معوق
- ERP-072: منسوخ — فقط روی شاخهٔ bench-kimi است و به این شاخه/main منتقل نمی‌شود.
- ERP-075 (Autosave پیش‌نویس فرم‌های طولانی): معوق — در این مرحله پیاده‌سازی نمی‌شود.

## وضعیت sync
- sync قبلی با موفقیت انجام شد: `origin/main` = `8e70733` و شاخهٔ `fix/qc-acceptance` محلی/remote حذف شد. commitهای جدید این بسته (`532b54f`, `7f0ff04`, `c3dd66d` و commit مستندات) ahead از remote هستند؛ push در این بسته انجام نشد و blocker تاریخی 403 موضوعیت ندارد. همگام‌سازی بعدی با مجوز/مسیر امن مالک انجام می‌شود.

## تصمیمات تأییدشدهٔ کلیدی (خلاصه؛ جزئیات در Hindsight bank `erp`)
- ERP-049: secretها تا release در appsettings.Development.json (gitignored)؛ قبل از release برگشت به user-secrets/env + چرخش.
- ERP-052: کلید همهٔ جداول int identity + ۶ فیلد audit؛ حذف منطقی = DeletedAt.
- ERP-054: امنیت با flag Security:Enabled موقتاً خاموش (بدون حذف کد).
- ERP-057: ابژه‌های مشترک با راهکاران (مشتری/کالا/واحد/موجودی) موجودیت مستقل ندارند؛ زنده از API راهکاران.
- ERP-060→ERP-069: فرم «ثبت سفارش مشتری» متعلق به Sales است (Sales = ثبت نیاز؛ Planning = تأمین).
- ERP-066-b: شماره هدر ۹ رقم (سال۲+روزسال۳+شمارنده۴)، آیتم = هدر + ۲ رقم.
- ERP-067: timezone شماره‌گذاری Asia/Tehran.
- ERP-068: DbContext فقط DbSet؛ config در IEntityTypeConfiguration.
- ERP-071: پروتکل Orchestrator v2.0 پذیرفته شد (AGENTS.md).

## مشکلات باز / انحرافات موقت (باید قبل از Security:Enabled=true برگردند)
1. Sales API فعلاً administrator-only به‌جای policy کلیدی.
2. TTL cache از config (Rahkaran:LookupCacheTtlSeconds) نه DB settings.
3. audit bypass وابسته به security.User id=1.

## محیط
- SQL: 192.168.11.82 / Erp2 (sa؛ credential در appsettings.Development.json)
- راهکاران: http://192.168.11.82/sgwebapi + X-Api-Key
- Api: http://127.0.0.1:5091 | Web: https://localhost:5088
- Migrationها روی Erp2 اعمال‌شده (Security: InitialSecurity+ERP052؛ Sales: InitialSales+Snapshots+HeaderGroupAndYearNumbering؛ UI: `20261219065158_CreateUiPreferences` در 2026-12-19 با backup تأییدشده اعمال شد — جزئیات در docs/qc-acceptance-remediation.md)

## قدم بعدی
- commitهای جدید main (از `532b54f` تا HEAD) برای sync بعدی آماده‌اند؛ طبق دستور مالک push نشد و همگام‌سازی با مسیر امن مورد تأیید مالک انجام می‌شود.
- ادامهٔ کار مستقیماً روی `main` با رعایت policy بخش 3.5.1 `AGENTS.md` (بدون شاخهٔ جدید) و قاعده ضد‌لوپ بخش 8.
- باقی‌مانده‌های معلق خارج این بسته: ورود امن مالک/vault برای UI امنیت، تصمیم کاتالوگ وضعیت/transition bulk status، و موارد معوق ERP-075 (Autosave)، event-log کامل، AI/proforma؛ Android/Firebase و Windows خارج دامنه/معوق.
