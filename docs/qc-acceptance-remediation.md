# QC Acceptance Remediation — 2026-12-19

Branch: `fix/qc-acceptance` (from `main` @ `bc4fe46`). Scope: QC01..QC08 + composition sample filter.

## یادداشت طراحی — ماندگاری ترجیحات UI (QC02/QC07)

- **مالکیت backend:** ترجیحات UI فقط از طریق API مدیریت می‌شوند؛ کلاینت هیچ‌گاه `userId` ارسال نمی‌کند. هویت از `ClaimsPrincipal.Sub` سرور خوانده می‌شود (JWT در حالت امنیتی روشن، و `DevelopmentIdentityMiddleware` با id=1 در bypass توسعه).
- **جداسازی از Sales:** مدل جدید در bounded context مستقل `Erp.Domain.Ui` + `UiPreferencesDbContext` با schema `ui` و تاریخچه migration جدای `ui.__EFMigrationsHistory` است. هیچ جدول/منطق/قرارداد Sales تغییر نمی‌کند؛ FK audit فقط به `security.User` (reference-only، ExcludeFromMigrations) است.
- **ERP-052:** هر دو موجودیت `UserGridView` و `UserPinnedRecord` دارای کلید `int` identity و شش فیلد audit (`CreatedBy/At`، `ModifiedBy/At`، `DeletedBy/At`) هستند؛ حذف منطقی با `DeletedAt` و interceptor موجود انجام می‌شود.
- **Migration افزایشی:** `CreateUiPreferences` فقط `ui.UserGridView` و `ui.UserPinnedRecord` و ایندکس‌های یکتای فیلترشده (نام در user+grid؛ type+recordId در user) را می‌سازد. این migration فقط روی SQL محلی disposable اعمال می‌شود؛ Erp2 و راهکاران لمس نمی‌شوند.
- **قرارداد افزایشی API:** `/api/ui/grid-views` (GET/POST/DELETE) و `/api/ui/pins` (GET/POST/DELETE) با DTOهای بدون userId. ذخیرهٔ نما upsert بر اساس `(user, gridKey, name)` است و ستون‌های مخفی/ترتیب/سورت/فیلتر را به‌صورت JSON ذخیره می‌کند؛ پین upsert بر اساس `(user, recordType, recordId)` است. حذف فقط روی رکورد مالکِ همان کاربر اثر دارد (در غیر این صورت 404).
- **دسترسی:** endpointها فقط `RequireAuthorization()` (کاربر احراز هویت‌شده) هستند؛ حتی کاربر غیرمدیر هم فقط ترجیحات خودش را می‌بیند. ownership در سرویس/store با شرط `UserId == currentUserId` اعمال و تست می‌شود.
- **تست‌ها:** تست‌های Infrastructure روی SQLite برای persist/ownership/soft-delete/audit؛ تست‌های API برای جدایی کاربران، نادیده گرفتن هر userId ورودی، و بازیابی پس از reload؛ تست‌های UI برای نام‌گذاری/پنهان/ترتیب/سورت/فیلتر/حذف نما و pin/unpin؛ و تست مرورگری پس از refresh کامل روی SQL disposable ایزوله.

## چک‌پوینت اصلاح و بازآزمون — 2026-12-19

شاخه: `fix/qc-acceptance` (base `main@bc4fe46`)؛ بدون merge/push. Erp2، راهکاران و تنظیمات امنیتی محیط live لمس نشدند. migration فقط روی دیتابیس disposable محلی `ERP_QC_Fix_5371d35f26` (SQL Server محلی docker) اعمال و readback شد؛ هیچ secret در کد/گزارش/آرگومان ثبت نشد.

### کامیت‌های شاخه
- `3876576` رفع QC01: صفحه‌بندی خروجی در chunkهای حداکثر ۱۰۰ ردیف و خطای صریح به‌جای فایل ناقص/خالی.
- `ffc271c` رفع QC03: نگه‌داشتن dirty guard تا موفقیت واقعی save+readback و محافظ close در inline edit/copy.
- `ce9617a` رفع QC04/QC05: نرمال‌سازی cancellation/خطاهای فارسی و بازخورد حذف/حذف گروهی (تأیید فوری، پاک‌شدن انتخاب، گزارش شکست جزئی).
- `01cfe11` رفع QC06: ارقام فارسی و aria-labelهای تقویم.
- `6fe8912` رفع فیلتر فرم نمونه (reload با تایپ و ارقام فارسی).
- `f355773` رفع QC02/QC07 (backend): schema جدا `ui`، DbContext مستقل `UiPreferencesDbContext`، migration افزایشی `CreateUiPreferences`، endpointهای `/api/ui/grid-views` و `/api/ui/pins` با مالکیت سمت سرور.
- `90ad760` رفع QC02/QC07 (UI): نمای نام‌دار پایدار (پنهان/ترتیب/سورت/فیلتر)، پیکربندی ستون‌ها، pin/unpin پایدار و علاقه‌مندی‌ها در پالت، خروجی تک‌ردیفی از context menu.
- `8e584a4` رفع تکمیلی QC02: حذف ستون‌های بدون عنوان/PropertyName خودتولید GUID از پیکربندی ستون‌ها (یعنی ستون checkbox انتخاب در پنل ستون‌ها ظاهر نمی‌شود). تست regression قبل از اصلاح fail و بعد pass شد.
- `d79ef2d` رفع تکمیلی QC02: پس از اعمال نمای ذخیره‌شده، فیلدهای فیلتر لیست مقدار اعمال‌شده را نمایش می‌دهند (`StateHasChanged` در callback غیر EventCallback). این نقص در بازآزمون مرورگری همین جلسه کشف شد؛ تست regression قبل از اصلاح fail و بعد pass شد.
- کامیت مستندات: به‌روزرسانی `CURRENT_STATE.md` (رفع QC08: شاخه/HEAD/شمارش تست) و همین گزارش.

### Build و Test واقعی (اجرای همین جلسه)
- `dotnet build Erp.sln`: **0 Warning / 0 Error**.
- `dotnet test Erp.sln --no-build`: **243 Passed / 0 Failed / 1 Skipped**؛ تفکیک:
  - Application 18، Domain 23، App.Web 22، Infrastructure 25 (+1 skip تست SQL opt-in)، UI.Shared 121، Api 34.
- تست‌های UI شامل regressionهای جدید: اعمال نمای ذخیره‌شده مقدار فیلتر را در input نشان می‌دهد؛ پنل ستون‌ها ستون انتخاب بدون عنوان/GUID را نشان نمی‌دهد.

### بازآزمون مرورگری روی محیط ایزوله (Web `https://localhost:5188`، API `http://127.0.0.1:5195`، DB `ERP_QC_Fix_5371d35f26`)
- **QC01 (export 101+):** دیتابیس disposable دارای ۱۰۶ سفارش (۱۰۵ fixture با Notes=`QC-FIX-EXPORT-BULK` + ۱ سفارش موجود) است. کلیک Excel از لیست کامل، فایل واقعی `لیست سفارشات_20261219-104234.xlsx` را دانلود کرد؛ بررسی برنامه‌ای XLSX: `dimension A1:F107` و ۱۰۷ ردیف (header + ۱۰۶ داده)، بدون `[data-export-error]`. مسیر شاهد: `/home/mr/.hermes/profiles/erp-developer/cache/scratch/qc-downloads/`.
- **QC02 (نمای پایدار):** پس از reload کامل صفحه، نمای ذخیره‌شده `QC-Fix-Persist` از API/DB بارگذاری و دکمه‌اش نمایش داده شد. اعمال نما: فیلتر شماره `052740106` در input نمایش داده شد، گرید ۱ ردیف منطبق نشان داد، ستون «وضعیت» پنهان شد. ساخت نما با فیلتر+ستون پنهان، reload کامل، اعمال و سپس حذف نما همه پایدار بودند (پس از reload، نمای حذف‌شده برنگشت). API readback: view فعال `QC-Fix-Persist` ساخته/حذف شد و فقط نمای قبلی `نمای QC` باقی ماند.
- **QC07 (pin پایدار):** کلیک «پین» روی ردیف سفارش ۱۰۶، نمایش «حذف پین»، persist در `/api/ui/pins` (`sales-order`, `recordId=106`) و DB (`ui.UserPinnedRecord` فعال=۱) و بازیابی همان وضعیت پس از reload کامل.
- **Readback SQL:** `ui_tables=3`، `ui_fks=8`، `ui_indexes=8`؛ `orders=106`؛ `views_active=1` (`نمای QC`)؛ `pins_active=1` (`sales-order/106`). داده‌های تست در همین DB disposable باقی است.
- **محدودیت/ادعای تست‌نشده این جلسه:** QC03 با fault injection مرورگری و QC04/QC05/QC06 روی مرورگر در این جلسه دوباره اجرا نشدند؛ پوشش آن‌ها مستند به تست‌های خودکار commitهای مربوط و شواهد QC قبلی است. پوشش UI امنیت با `Security:Enabled=true`، autosave، AI و proforma همچنان خارج/معوق است. تغییر وضعیت گروهی عمداً بدون قرارداد مصوب سیم‌کشی نشد (تست `Bulk_status_is_not_wired_without_approved_transition_contract` آن را تأیید می‌کند).
- محیط ایزوله Web/API روی پورت‌های ۵۱۸۸/۵۱۹۵ روشن است؛ پورت‌های ۵۰۸۸/۵۰۹۱ دست‌نخورده ماندند.

## QC09 — فیلترهای مشتری و گروه لیست سفارشات — 2026-12-19

### علت واقعی
- در `SalesOrderListWindow.razor` فیلترهای مشتری و گروه هنوز `ErpSelect` بودند (select معمولی با input فقط‌خواندنی و بدون typeahead)، بنابراین تایپ نام/کد و جست‌وجوی واقعی وجود نداشت.
- علاوه بر آن، در shared autocomplete (`ErpLookupPicker`) انتخاب قبلی هنگام تایپ متن آزاد پاک نمی‌شد و Reset هم متن تایپ‌شدهٔ بدون انتخاب را پاک نمی‌کرد؛ هر دو در تست regression و بازآزمون مرورگری واقعی دیده و رفع شدند.

### اصلاح
- `SalesOrderListWindow.razor`: فیلترهای مشتری و گروه به `ErpLookupPicker<SalesLookup>` مشترک تبدیل شدند؛ `customerId`/`groupId` واقعی، `Search`، `Reset`، Capture/Apply نمای ذخیره‌شده و rehydration مقدار انتخابی حفظ شد. `Reset` و اعمال نمای ذخیره‌شده با revision key، متن تایپ‌شده/بدون‌انتخاب را هم پاک می‌کنند.
- `ErpLookupPicker.razor` و `ErpAutocomplete.razor`: کنترل متن نمایش/جست‌وجو، جست‌وجوی نام/کد با `SalesNumber.Normalize` (ارقام فارسی/لاتین)، پاک‌کردن انتخاب قبلی هنگام تایپ متن آزاد (عدم اعمال ID قدیمی)، پشتیبانی خروجی نمایش «نام — کد»، `Class` و `NoItemsTemplate`.
- `tests/Erp.UI.Shared.Tests/Qc09SalesOrderListFilterTests.cs`: ۵ تست regression شامل autocomplete/جست‌وجوی نام و کد و ارقام فارسی، انتخاب با تایپ و ارسال customerId/groupId، clear/reset، متن آزاد بدون ID قبلی، no-match و نوشتن/rehydrate نمای ذخیره‌شده. fixture گروه‌ها در `SalesOrderInteractionTests.cs` کد گرفت و کلیک popup در تست موجود پایدارتر شد.

### Regression (قبل از fix fail، بعد از fix pass)
- ۵ تست جدید QC09 قبل از اصلاح همگی fail شدند (RED)؛ پس از اصلاح pass شدند.
- مورد Reset متن آزاد بعداً در بازآزمون مرورگری کشف و ابتدا به‌صورت تست fail اضافه شد (`Actual: "ناموجود-xyz"` به‌جای خالی) و سپس با revision key اصلاح و pass شد.
- `dotnet build Erp.sln`: **0 Warning / 0 Error**.
- `dotnet test Erp.sln --no-build`: **248 Passed / 0 Failed / 1 Skipped**؛ تفکیک: Application 18، Domain 23، App.Web 22، Infrastructure 25 (+1 skip تست SQL opt-in)، UI.Shared 126 (شامل ۵ تست جدید QC09)، Api 34.

### بازآزمون مرورگری واقعی (Web `https://localhost:5188`، API `http://127.0.0.1:5195`، DB disposable `ERP_QC_Fix_5371d35f26`)
- سرویس‌های ایزوله پس از build نهایی ری‌استارت و با همان env قبلی تأیید شدند؛ پورت‌های اصلی ۵۰۸۸/۵۰۹۱ و config آن‌ها دست‌نخورده ماند. Erp2 و راهکاران هیچ mutation/schema/backend جدیدی نداشتند.
- **DOM:** هر دو فیلتر در `.sales-list-filters` ورودی تایپ‌پذیر با `aria-autocomplete="list"` و بدون `readonly` هستند؛ `ErpSelect` حذف شد.
- **جست‌وجو/انتخاب واقعی:** تایپ کد `41000` → نمایش «واریزی نامعلوم — ۴۱۰۰۰»، تایپ `41001` → «وکیوم قائم (امیر متوسلیان) — ۴۱۰۰۱»، تایپ `PVC` → «PVC — ۱»، تایپ `CLING` → «CLING — ۳»، و تایپ کد با ارقام فارسی `۴۱۰۰۱` همان نتیجه را داد.
- **اثبات فیلتر customerId/groupId:** انتخاب مشتری `41001` (id=7 بدون سفارش) + جستجو ⇒ گرید خالی («یافت نشد»)؛ clear واقعی دکمهٔ clear مشتری + جستجو ⇒ بازگشت ۲۰ ردیف صفحهٔ اول با حفظ گروه PVC؛ انتخاب مشتری `41000` (id=127) + گروه `CLING` (id=999 بی سفارش) + جستجو ⇒ گرید خالی؛ Reset ⇒ هر دو ورودی خالی و بازگشت ۱۰۶ رکورد. readback مستقیم API همین ترکیب‌ها را تأیید کرد: `customerId=7: 0`، `customerId=127: 106`، `customerId=127&headerProductGroupId=999: 0`، `customerId=127&headerProductGroupId=997: 106`.
- **کیبورد واقعی:** تایپ `41001` و سپس ArrowDown + Enter با رویداد واقعی CDP مقدار «وکیوم قائم (امیر متوسلیان) — ۴۱۰۰۱» را انتخاب کرد و جستجو گرید خالی (id=7) را نشان داد.
- **no-match:** تایپ `ناموجود-xyz` پیام «مشتری یافت نشد.» را در popover نشان داد و هیچ آیتمی نداشت.
- **متن آزاد:** پس از انتخاب مشتری id=7، تایپ متن آزاد `ناموجود-xyz` بدون انتخاب و جستجو ⇒ ID قبلی اعمال نشد و ۲۰ ردیف صفحهٔ اول (۱۰۶ کل) برگشت؛ سپس Reset متن آزاد را هم خالی کرد.
- **نمای ذخیره‌شده:** با مشتری `41000` و گروه `PVC` ذخیرهٔ نمای `QC09-View-Evidence` انجام شد؛ API readback فیلترهای `{"customerId":"127","groupId":"997"}` را برگرداند؛ پس از Reset و اعمال نما، هر دو ورودی دوباره مقدار انتخابی را نشان دادند. نمای شاهد سپس حذف شد و فقط نمای قبلی `نمای QC` باقی ماند.
- **شواهد:** اسکرین‌شات‌ها و DOM متنی/JSON در `/home/mr/.hermes/profiles/erp-developer/cache/scratch/qc09-evidence/` ذخیره شد: `01-initial-autocomplete.png`، `01-filters.json`، `02-selected-customer-group.png`، `03-customer-filter-empty.png`، `04-customer-clear.png`، `05-group-filter-empty.png`، `06-reset.png`، `07-keyboard-selected.png`، `08-nomatch.png`، `09-free-text-no-stale-id.png`، `10-view-saved.png`، `11-view-rehydrated.png`، `12-view-readback.json` و فایل‌های متنی متناظر.

## چک‌پوینت ۲ — بازآزمون پس از تصمیم معمار (2026-12-19)

### کامیت‌های افزوده
- `0126d36` — **QC02 (ترتیب ستون):** `ErpDataGrid` دیگر `Column.Order` را با reflection نمی‌نویسد (در MudDataGrid 9.15.0 بی‌اثر روی DOM بود)؛ ترتیب از مسیر پشتیبانی‌شدهٔ خود گرید (`Column<T>.Order` به‌صورت parameter با `SetParametersAsync` → `OnColumnOrderParameterChangedAsync` → نرمال‌سازی `RenderedColumns`) اعمال می‌شود. تست `Applying_saved_view_reorders_rendered_headers_and_cells` ترتیب واقعی `th` و `td` را بعد از apply و روی نمونهٔ تازهٔ گرید (refresh) بررسی می‌کند (قبل از اصلاح RED، بعد GREEN).
- `bee7615` — **خروجی مطابق نمای اعمال‌شده (تصمیم معمار):** خروجی عادی Excel/PDF فقط ستون‌های دادهٔ قابل‌نمایش را به ترتیب جاری گرید صادر می‌کند؛ ستون مخفی حذف می‌شود و checkbox/ستون اقدامات در خروجی نمی‌آید؛ فیلتر/سورت و خروجی همهٔ صفحات (chunk حداکثر ۱۰۰) حفظ شد. اگر خروجی ثابت رسمی لازم شد، گزینهٔ جدا و صریح است نه جایگزین خروجی مطابق نما (در این چک‌پوینت اضافه نشد). تست‌های regression واقعی: `Export_xlsx_follows_applied_view_hidden_columns_and_order_without_checkbox_or_actions` (خواندن واقعی XLSX با ClosedXML) و `Export_pdf_follows_applied_view_hidden_columns_and_order` (تولید PDF واقعی + استخراج متن با pdftotext)؛ هر دو قبل از اصلاح fail و بعد pass شدند.
- کامیت مستندات همین چک‌پوینت.

### Build/Test واقعی (این چک‌پوینت)
- `dotnet build Erp.sln`: **0 Warning / 0 Error**.
- `dotnet test Erp.sln --no-build`: **251 Passed / 0 Failed / 1 Skipped** (Application 18، Domain 23، App.Web 22، Infrastructure 25+1skip، UI.Shared 129، Api 34).
- `ERP_NUMBERING_TEST_CONNECTION` روی SQL محلی disposable: `SalesNumberingSqlTests` → **1 Passed / 0 Skipped** (DB موقت `ERP_Numbering_Test_*`؛ Erp2 لمس نشد).

### بازآزمون مرورگری (Web `https://localhost:5188`، API `http://127.0.0.1:5195`، DB `ERP_QC_Fix_5371d35f26`؛ برای تزریق خطا Web موقتاً به پروکسی disposable 5197 وصل شد)
- **QC02 export — نمای `نمای QC` (پنهان: وضعیت، ترتیب: مشتری اول، فیلتر 05274000، سورت صعودی):** DOM: `مشتری | شماره سفارش | گروه کالا | تاریخ سفارش | جمع مقدار | اقدامات` (بدون وضعیت). Excel واقعی = ۵ ستون `مشتری، شماره سفارش، گروه کالا، تاریخ سفارش، جمع مقدار`، ۱۰ ردیف (header + ۹ ردیف فیلترشده 001..009 صعودی)، بدون وضعیت/اقدامات. PDF واقعی = ۱ صفحه، همان ۵ ستون به همان ترتیب، بدون وضعیت/اقدامات.
- **خروجی پیش‌فرض (بدون نما):** Excel واقعی = ۱۰۷ ردیف (header + ۱۰۶ فعال)، ۶ ستون داده با وضعیت، بدون اقدامات/checkbox (`default-full.xlsx`).
- **پنهان‌کردن ستون «وضعیت» از پنل ستون‌ها (بدون نما):** Excel = ۱۰۷ ردیف و ۵ ستون (بدون وضعیت)؛ PDF = ۶ صفحه، بدون وضعیت/اقدامات (`hidetoggle.xlsx`، `hidetoggle.pdf`).
- **QC01 (تکمیل شواهد):** ۲۰۱ فعال → Excel ۲۰۲ ردیف/۲۰۱ یکتا، PDF ۱۱ صفحه/۲۰۱ یکتا؛ ۱۰۱ فعال → Excel ۱۰۲/۱۰۱، PDF ۶ صفحه/۱۰۱؛ خطای تزریقی صفحهٔ میانی (`page=2&pageSize=100` → 500): پیام فارسی «دریافت اطلاعات انجام نشد: خطای سرور؛ …» و **هیچ دانلودی ثبت نشد**؛ خروجی فیلتر+سورت نمای ذخیره‌شده مطابق API.
- **QC03 (fault injection واقعی روی BFF→API):** create 500 → پیام فارسی، dirty حفظ، بستن تأیید خواست؛ **POST 201 + GET readback 500** → سفارش `052740108` فقط یک‌بار ساخته شد (total 106→107)، پیام فارسی، dirty ماند، دکمهٔ ثبت disabled شد و کلیک مجدد/Ctrl+S هیچ POST دومی نکرد؛ update PUT 500 → پیام فارسی، dirty حفظ، DB تغییر نکرد؛ قطع اتصال (DROP) روی PUT → «زمان انتظار درخواست به پایان رسید.» + dirty حفظ؛ پس از رفع خطا ذخیرهٔ موفق و dirty پاک + snackbar؛ کپی inline: تغییر مقدار → dirty، بازگشت → تأیید، انصراف → داده حفظ، تأیید → خروج بدون ساخت سفارش.
- **QC04:** حذف موفق بدون خطای انگلیسی؛ حذف موفق + reload 500 → `[data-load-error]` فارسی و نبود متن English/cancel؛ حذف ناموفق (DELETE 500) → پیام فارسی و باقی‌ماندن رکورد.
- **QC05:** ظاهر شدن فوری تأیید حذف گروهی بدون رویداد اضافه؛ انصراف بدون mutation (۱۰۶ فعال)؛ تأیید → «۲ از ۲ حذف شد» و پاک‌شدن شمارنده/انتخاب؛ شکست میانی تزریقی (DELETE `101` → 500) → «حذف گروهی ناقص بود: ۱ از ۲ سفارش حذف شد؛ خطا برای ۰۵۲۷۴۰۱۰۱: …» (شناسه در پیام مشخص است) و شمارنده پاک.
- **QC06 (تکمیل):** تقویم: ارقام/عنوان «۱۴۰۵ آذر»/روزها ۱..۳۰ فارسی و ariaهای فارسی «ماه قبل/ماه بعد» و «۱۴۰۵ آذر …». انتخاب واقعی سال (۱۴۰۵ از year picker) → ماه (آذر) → روز (۲۸) ⇒ ورودی «۱۴۰۵/۰۹/۲۸»؛ «تا تاریخ» هم از طریق تقویم همان روز. جستجو ⇒ درخواست واقعی `…&dateFrom=2026-12-19&dateTo=2026-12-19` (میلادی ISO) و ۱۰۶ ردیف؛ بازهٔ ۱۴۰۵/۰۹/۲۷ تا ۲۷ ⇒ `dateFrom=2026-12-18&dateTo=2026-12-18`، empty state «یافت نشد»؛ readback مستقیم API: `2026-12-18` → 0، `2026-12-19` → 106. تبدیل DateOnly/PersianCalendar بدون تغییر معنایی.
- **QC07 (تکمیل):** پین/آن‌پین از منوی زمینه و از دکمهٔ اقدام ردیف؛ readback `/api/ui/pins` و persist پس از reload (هر دو جهت)؛ پالت (Ctrl+K) با رکورد پین‌شده «علاقه‌مندی‌ها: سفارش ۰۵۲۷۴۰۱۰۶ — واریزی نامعلوم» را نشان داد؛ منوی زمینه شامل «جزئیات/ویرایش/کپی/حذف/پین/خروجی ردیف»؛ **خروجی تک‌ردیف** = XLSX ۲ ردیف (header + ردیف 052740106، ۶ ستون داده بدون اقدامات)؛ سازگاری با انتخاب گروهی: پس از انتخاب ۲ ردیف، پین از منوی زمینه شمارنده را دست‌نخورده نگه داشت («۲ انتخاب‌شده») و Excel انتخاب‌شده ۳ ردیف (header+۲) داد.
- **فیلتر فرم نمونه:** تایپ واقعی «لوله» در «فیلتر نام» ⇒ گرید بدون دکمهٔ جستجو به ۱ ردیف («لوله پلیکا ۱۱۰ / ۶۰۸۰۱۳۰ / غیرفعال») reload شد؛ پاک‌کردن ورودی ⇒ ۵ ردیف؛ ارقام نمایشی فارسی ماندند.
- **پاک‌سازی fixture:** سفارش `052740108` (id=205، Notes=`QC03-FAULT-TEST EDIT`) فقط در DB ایزوله `ERP_QC_Fix_5371d35f26` با شرط‌های scoped (Id+OrderNumber+Notes) همراه آیتم‌هایش حذف فیزیکی شد؛ readback: `order_rows=0`، `item_rows=0`، `active_orders=106`؛ تنها رکورد trash باقی‌مانده `052740107` (`QC03-FAILED-CREATE`) از قبل موجود بود و دست‌نخورده ماند. fixtureهای ۱۰۰ ردیفی QC01 هم پس از تست حذف/بازگردانی شده بودند.

### ماتریس ۱۳ پنجرهٔ registry (این چک‌پوینت)
| # | پنجره (code) | اجرا/نتیجه این چک‌پوینت | شاهد |
|---|---|---|---|
| 1 | درباره سامانه (`about`) | باز شد؛ عنوان و متن، بدون خطا | اسموک مرورگری همین چک‌پوینت |
| 2 | فرم نمونه (`sample-form`) | باز شد؛ فیلدها و متن، بدون خطا | اسموک مرورگری همین چک‌پوینت |
| 3 | ترکیب کامپوننت‌ها (`composition-sample`) | باز شد؛ فیلتر تایپی و reload واقعی (QC07/composition) | اسموک + `08-composition-filter-typing.png` |
| 4 | ثبت سفارش مشتری (`sales-order`) | باز شد؛ create/update/readback/قطع اتصال/copy inline با fault injection (QC03) | شواهد بخش QC03 |
| 5 | لیست سفارشات (`sales-order-list`) | باز شد؛ QC01/02/04/05/06/07 روی همین پنجره اجرا و تأیید شد | شواهد بخش‌های مرتبط |
| 6 | سطل زباله (`sales-trash`) | باز شد؛ رکورد حذف‌شدهٔ از قبل موجود نمایش داده شد (اسموک)؛ بازیابی در این چک‌پوینت بازآزمون نشد | اسموک مرورگری |
| 7 | کاربران (`security-users`) | **BLOCKED** — نیاز به ورود واقعی با Security:Enabled=true (پایین) | علت: بخش «پیش‌نیازهای UI امنیت» |
| 8 | نقش‌ها (`security-roles`) | **BLOCKED** — همان علت | — |
| 9 | مجوزهای نقش (`security-role-permissions`) | **BLOCKED** — همان علت | — |
| 10 | درخت مجوزها (`security-nodes`) | **BLOCKED** — همان علت | — |
| 11 | نشست‌های من (`security-sessions`) | **BLOCKED** — همان علت | — |
| 12 | گزارش ورود (`security-audit`) | **BLOCKED** — همان علت | — |
| 13 | تنظیمات امنیت (`security-settings`) | **BLOCKED** — همان علت | — |

### پیش‌نیازهای UI امنیت (بررسی واقعی، نه حدس)
- DB ایزوله `ERP_QC_Fix_5371d35f26`: schema امنیت موجود است؛ `security.User` = ۱ رکورد (`admin`، فعال، **`MustChangePassword=1`**)، `security.Role` = ۱، `security.PermissionNode` = ۴۳، `security.LoginAudit` = ۰.
- سرویس‌های ایزوله با `Security__Enabled=false` اجرا می‌شوند؛ برای تست واقعی UI امنیت باید با `Security:Enabled=true` و یک DB ایزولهٔ امنیتی اجرا شوند و ورود/admin انجام شود.
- `browser_vault` (action=list) بررسی شد: ۷۹۵ آیتم ذخیره‌شده دارد ولی **هیچ ورودی برای `https://localhost:5188`، `http://127.0.0.1:5195`، `https://localhost:5088`، `http://127.0.0.1:5091` وجود ندارد**. ورود تعاملی مالک هم در این محیط فراهم نیست.
- طبق قید، رمز در ابزار تایپ نشد و auth جعل نشد؛ حتی با رمز اولیه، `MustChangePassword=1` نیازمند تعیین رمز جدید توسط مالک است. بنابراین ۷ پنجرهٔ امنیتی و جریان‌های login/change-password/cookie/session/permission/idle در مرورگر **blocked** هستند؛ پوشش قبلی این بخش‌ها فقط API+SQL ایزوله بوده و جای UI را نمی‌گیرد.

### شواهد این چک‌پوینت
ریشه: `/home/mr/.hermes/profiles/erp-developer/cache/scratch/qc-pkg3-evidence/` — `export-201.xlsx/.pdf`، `export-101.xlsx/.pdf`، `export-filtered-view.xlsx`، `view-filtered.xlsx/.pdf`، `default-full.xlsx`، `hidetoggle.xlsx/.pdf`، `row-export.xlsx`، `bulk-selected.xlsx`، `01-export-middle-page-failure.png`، `02-create-readback-failed.png`، `03-delete-success-no-english-error.png`، `04-delete-success-reload-failure-persian.png`، `05-bulk-partial-failure.png`، `06-calendar-range-filter.png`، `07-palette-favorites.png`، `08-composition-filter-typing.png`؛ ترتیب ستون: `../qc-order-evidence/01-view-applied-order.png`؛ QC09: `../qc09-evidence/`.
ابزار موقت: `scratch/qc-fault-proxy.py` (پروکسی fault-injection فقط در scratch؛ Web ایزوله موقتاً با `Api__BaseUrl=http://127.0.0.1:5197` اجرا شد). Erp2، راهکاران، 5088/5091 و config زنده لمس نشدند.

### موارد مانده / اعلام‌نشده به‌عنوان PASS
- UI امنیت (۷ پنجره + login/cookie/session/permission/idle) — blocked طبق پیش‌نیاز بالا.
- ماتریس کامل پوسته (light/dark، RTL، موبایل، ۸ جهت resize/snap، Ctrl+S/F/F2/Tab/arrow در همه پنجره‌ها، dialog/focus) — این چک‌پوینت اجرا نکرد؛ فقط شواهد قبلی QC موجود است و PASS کامل ادعا نمی‌شود.
- سطل زباله (restore) در این چک‌پوینت بازآزمون نشد.
- bulk status فاقد transition مصوب است و عمداً سیم‌کشی نشده؛ نیازمند تصمیم معمار.
- history از audit metadata فعلی است؛ event-log/diff بدون تأیید ساخته نشد.
- Autosave، AI، Excel import و proforma معوق‌اند.
- تأیید نهایی فقط پس از بازبینی مستقل معمار؛ این گزارش checkpoint شواهد است نه تأیید نهایی.
