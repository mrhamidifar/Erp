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

## چک‌پوینت ۳ — سطل زباله، ماتریس پوسته و باگ‌های واقعی اصلاح‌شده (2026-12-19)

### کامیت‌های افزوده
- `b6bfc4e` — **bug واقعی (resize از لبهٔ چپ/بالا):** `ErpWindow.CommitGeometry` قبلاً `Move` (با عرض قدیمی) و بعد `Resize` را جدا صدا می‌زد؛ `Move` مقدار X جدید را با عرض قبلی clamp می‌کرد و در نتیجه هنگام رسیدن لبهٔ راست پنجره به لبهٔ viewport، درگ هندل‌های `w/sw/nw` فقط عرض را کم می‌کرد و X جابه‌جا نمی‌شد. اصلاح: `DesktopState.CommitGeometry` اتمیک (clamp یک‌بار با عرض/ارتفاع جدید) و استفاده در `ErpWindow`. تست `West_edge_resize_at_right_boundary_commits_new_x_with_new_width`: ابتدا با توالی قدیمی RED (X=940 به‌جای 980)، بعد از اصلاح GREEN؛ سپس در مرورگر واقعی کل ۸ جهت + سناریوی لبهٔ راست دوباره اجرا و PASS شد.
- `0eda376` — **bug واقعی (پیمایش کیبورد گرید/F2):** `gridNav` سطرها را فقط بین فرزندان یک section (`thead` یا `tbody`) می‌گشت؛ با ArrowDown از هدر هیچ‌وقت به سطر داده نمی‌رفت (سه بار تست در مرورگر: TH/THEAD بدون تغییر) و در نتیجه `F2` (ویرایش ردیف فعال) روی ردیف داده غیرقابل‌استفاده بود. اصلاح: پیمایش سطرها روی `thead > tr, tbody > tr` جدول با clamp ستون. پس از اصلاح در مرورگر: ArrowDown از هدر → سطر اول TBODY → سطر دوم؛ ArrowUp برمی‌گردد؛ ArrowRight سلول را جلو می‌برد؛ `F2` پنجرهٔ ویرایش `sales-order` را با شمارهٔ ۰۵۲۷۴۰۱۰۶ و دکمهٔ «ذخیره تغییرات» باز کرد.
- `504d8bf` — تست JS (`tests/shell-gridnav.test.mjs`، اجرا با `node`) برای همان رفتار gridNav (قبل/بعد از اصلاح: با کد قبلی fail، با کد جدید pass). این تست جای شاهد مرورگری را نمی‌گیرد؛ هر دو ثبت شده‌اند.
- کامیت مستندات همین چک‌پوینت.

### Build/Test واقعی (چک‌پوینت ۳)
- `dotnet build Erp.sln`: **0 Warning / 0 Error**.
- `dotnet test Erp.sln --no-build`: **252 Passed / 0 Failed / 1 Skipped** (Application 18، Domain 23، App.Web 22، Infrastructure 25+1skip، UI.Shared 130، Api 34).
- `ERP_NUMBERING_TEST_CONNECTION` روی SQL محلی disposable → `SalesNumberingSqlTests`: **1 Passed / 0 Skipped**.
- `node tests/bff-idle.test.mjs` → PASS؛ `node tests/shell-gridnav.test.mjs` → PASS.

### بستهٔ A — بازیابی سطل زباله (DB ایزوله `ERP_QC_Fix_5371d35f26`، fixture خودم)
- fixture: سفارش id=206، شماره `052740109`، Notes=`QC-TRASH-RESTORE-7429`، دو آیتم با شماره‌های `05274010901` (qty 3.5) و `05274010902` (qty 1.25)، جمع 4.75؛ ایجاد از API (POST 201) و readback 200؛ سپس DELETE (204) → GET 404، در trash visible، فعال 106.
- مرورگر: لیست باز + سطل زباله از پالت کنار هم باز شد؛ ردیف `۰۵۲۷۴۰۱۰۹` در سطل زباله دیده شد؛ کلیک «بازیابی» → Snackbar «سفارش ۰۵۲۷۴۰۱۰۹ — بازیابی شد»، ردیف از گرید سطل زباله حذف شد و **لیست به‌صورت خودکار (notifier) رفرش شد** و ردیف `۰۵۲۷۴۰۱۰۹` با جمع مقدار ۴٫۷۵ در صدر لیست آمد. شواهد: `qc-pkg3-evidence/09-trash-window-with-fixture.png`، `10-trash-restored-list-refreshed.png`.
- readback مستقیم API بعد از بازیابی: `GET /api/sales/orders/206` = 200 با همان شماره و همان دو آیتم/مقادیر/واحدها؛ `/api/sales/orders/trash` فقط `052740107` (از قبل موجود)؛ لیست فعال 107 و ردیف اول `(206, 052740109, totalQuantity 4.75)`؛ history: «ایجاد»، «اصلاح».
- پاک‌سازی scoped: حذف فیزیکی id=206 با شرط Id+OrderNumber+Notes و آیتم‌هایش؛ readback: `order_rows=0`، `item_rows=0`، `active_orders=106`، `trash_orders=1` (فقط `052740107` از قبل موجود، دست‌نخورده).

### بستهٔ B — ماتریس پوسته (مرورگر واقعی، Web 5188، viewport 1440×900 مگر موبایل)
| مورد | نتیجه | شاهد/جزئیات |
|---|---|---|
| light/dark | PASS | دسکتاپ: bg `rgb(240,245,248)` → کلاس `dark` و bg `rgb(17,26,43)` → بازگشت؛ `qc-shell-evidence/01-light-desktop.png`، `02-dark-desktop.png` |
| ۵ پنجره هم‌زمان | PASS | about، sample-form، composition-sample، sales-order، sales-order-list هم‌زمان (light) و همان ۵ در dark، بدون خطای کنسول؛ `03-five-windows-light.png`، `07-five-windows-dark.png` |
| resize ۸ جهت | PASS (پس از رفع باگ `b6bfc4e`) | e: w+40؛ s: h+40؛ w: x+40,w−40؛ n: y+40,h−40؛ se/sw/ne/nw مطابق انتظار؛ هل دادن لبهٔ راست تا viewport و سپس درگ w: x=860→900 و w=580→540؛ `resize-8-directions.json` |
| snap چپ/راست/بالا | PASS (رفتار موجود) | درگ نوار عنوان به لبهٔ فیزیکی چپ → `data-mode=SnappedRight` با x=0,w=720,h=836؛ لبهٔ راست فیزیکی → `SnappedLeft` با x=720,w=720؛ لبهٔ بالا → `Maximized` (0,0,1440,836). نام‌ها منطقی/RTL هستند و سمت فیزیکی را آینه می‌کنند؛ حالت `SnappedTop` در enum وجود ندارد و بالا = Maximized است؛ `snap-evidence.json` |
| min/max/restore/close | PASS | Normal (500,200,540,446) → Maximized (0,0,1440,836) → بازگردانی دقیق به همان Normal؛ کوچک‌کردن → hidden/mode=Minimized؛ کلیک چیپ تسک‌بار → بازگشت دقیق به Normal؛ بستن → حذف پنجره و نمایش welcome؛ `min-max-restore-close.json` |
| Ctrl+K / Esc / arrows / Enter پالت | PASS | Ctrl+K باز، ArrowDown×۲ انتخاب را «ترکیب کامپوننت‌ها» کرد، Enter پنجره را باز کرد و پالت بسته شد؛ Ctrl+K سپس Esc بست؛ `shortcuts-palette.json` |
| Ctrl+F | PASS در محدودهٔ محتوای فرم/گرید | با فوکوس روی سلول گرید (یا داخل فرم ErpWindowContent) فوکوس به اولین input پنجره منتقل شد (نتیجه: «شماره سفارش»)؛ نکته: در پنجرهٔ لیست، فیلترها بیرون از `.erp-grid-shell` هستند و bindShortcuts فقط روی shell/فرم بسته می‌شود؛ از داخل input فیلتر Ctrl+F کاری نمی‌کند (محدودیت مشاهده‌شده، تغییر داده نشد) |
| F2 / arrows گرید | PASS (پس از رفع باگ `0eda376`) | ArrowDown×۲ → TD/TBODY ردیف 1، ArrowUp/ArrowRight درست؛ F2 → پنجرهٔ ویرایش با «ذخیره تغییرات» و شمارهٔ ۰۵۲۷۴۰۱۰۶؛ `keyboard-grid-f2.json` |
| Ctrl+S | PASS | فرم سفارش با تایپ واقعی پر و Ctrl+S زده شد → snackbar «سفارش ۰۵۲۷۴۰۱۱۰ — اطلاعات ثبت‌شده»، dirty پاک، شماره در فیلد ظاهر شد؛ fixture از DB ایزوله پاک شد (readback: order_rows=0، item_rows=0، active=106) |
| Tab در فرم | PASS | Tab از یادداشت → دکمه، سپس «کالا»، سپس «مقدار» (ترتیب فوکوس) |
| refresh/deep link | PASS | `/w/sales-order-list` باز و دو بار reload: پنجره حفظ، ۲۰ ردیف، `__errs=[]` |
| viewport موبایل 390×844 | PASS (اسموک) | خانه: بدون overflow افقی (scrollWidth=390)، تسک‌بار پایین (0,780,390,64)، welcome؛ لیست: پنجره 390×630 داخل viewport، ۲۰ ردیف، بدون خطا؛ `05-mobile-desktop.png`، `06-mobile-list.png` |
- جمع‌کنندهٔ خطای کنسول (`error`/`unhandledrejection`/`console.error`) در اجراهای دکستاپ، تغییر تم، ۵ پنجره (light/dark)، reload/deep link و موبایل: `[]`.
- مشاهده‌های ثبت‌شده بدون تغییر کد: (۱) کلیک روی سلول داده، کلیک ردیف است و پنجرهٔ داخلی جزئیات را باز می‌کند؛ پیمایش کیبورد گرید با فوکوس داخل shell (دکمهٔ نوار ابزار → سلول‌ها) کار می‌کند. (۲) درگ یک پنجرهٔ snapped، آن را شناور و نرمال می‌کند و هندل نرمال همان موقعیت را می‌گیرد (رفتار استاندارد درگ پنجرهٔ snapped)؛ دکمهٔ بازگردانی به همان هندل نرمال برمی‌گردد.

### bulk status — تحلیل قوانین موجود و پیشنهاد تصمیم (بدون پیاده‌سازی، بدون transition اختراعی)
- **قوانین موجود در کد/DB:** `sales.OrderStatus` فقط یک رکورد دارد: `Id=1, Code=registered, Title=ثبت شده` (migration `InitialSales`). `CreateAsync` همیشه `OrderStatusId=1` می‌گذارد؛ `UpdateAsync` وضعیت را تغییر نمی‌دهد؛ هیچ enum/جدول transition، هیچ endpoint تغییر وضعیت و هیچ مجوز جدیدی وجود ندارد. `ErpDataGrid` فقط وقتی `BulkStatusRequested` وصل باشد دکمهٔ «تغییر وضعیت گروهی» را نشان می‌دهد (در لیست سفارشات وصل نیست؛ فقط نمونهٔ ترکیب پیام نمایشی دارد).
- **پیشنهاد برای تصمیم معمار/مالک:** تا تعیین کاتالوگ وضعیت‌ها و قواعد گذار، bulk status سیم‌کشی نشود (وضع فعلی درست است). اگر بعداً مصوب شد: (الف) کاتالوگ وضعیت + ماتریس گذار مجاز (از/به) در Domain به‌صورت تست‌پذیر (بدون رشته‌های پراکنده)؛ (ب) قرارداد API تک‌رکوردی `POST /orders/{id}/status` با `expectedCurrentStatusId` برای هم‌زمانی، مجوز کلیدی (پیشنهاد `sales.orders.sales_order.change_status` در درخت مجوز) و audit؛ (ج) UI تغییر وضعیت گروهی همان سرویس را برای هر رکورد صدا بزند و نتیجهٔ جزئی (موفق/ناموفق با شناسه و علت) مثل حذف گروهی نمایش دهد؛ یا endpoint گروهی که دقیقاً همین قواعد را اعمال کند؛ (د) هیچ گذار نمایشی/ساختگی اضافه نشود.

### UI امنیت — همچنان BLOCKED (پیش‌نیاز واقعی)
- `browser_vault` (list) دوباره بررسی شد: **هیچ ورودی برای `https://localhost:5188` / `http://127.0.0.1:5195` / `https://localhost:5088` / `http://127.0.0.1:5091` وجود ندارد**؛ DB ایزوله یک کاربر `admin` با `MustChangePassword=1` دارد و سرویس‌ها با `Security__Enabled=false` اجرا می‌شوند؛ ورود تعاملی مالک در این محیط فراهم نیست و طبق قید، رمز با ابزار تایپ نشد و auth جعل نشد.
- **نیاز دقیق مالک:** یا (۱) یک ورود تعاملی مالک روی نمونهٔ ایزولهٔ `Security:Enabled=true` (همراه با تعیین رمز جدید چون MustChangePassword=1) فراهم شود، یا (۲) ورود `https://localhost:5188` به vault اضافه شود تا مرورگر خودش fill کند. تا آن زمان ۷ پنجرهٔ امنیتی و login/change-password/cookie/session/permission/idle در مرورگر blocked می‌مانند (پوشش قبلی فقط API+SQL ایزوله است و جای UI را نمی‌گیرد).

### شواهد این چک‌پوینت
- `scratch/qc-shell-evidence/`: `01-light-desktop.png`، `02-dark-desktop.png`، `03-five-windows-light.png`، `04-sample-form-window.png`، `05-mobile-desktop.png`، `06-mobile-list.png`، `07-five-windows-dark.png`، `resize-8-directions.json`، `snap-evidence.json`، `min-max-restore-close.json`، `shortcuts-palette.json`، `keyboard-grid-f2.json`.
- `scratch/qc-pkg3-evidence/`: `09-trash-window-with-fixture.png`، `10-trash-restored-list-refreshed.png` (و شواهد چک‌پوینت‌های قبل).
- cleanup fixtureها (همه scoped در DB ایزوله `ERP_QC_Fix_5371d35f26`): `052740109` (id 206، trash restore)، `052740110` (id 207، Ctrl+S) حذف فیزیکی + آیتم‌ها؛ readback نهایی: `active_orders=106`، `trash` فقط `052740107` (از قبل موجود)، pin فعال `106`، نمای فعال `نمای QC`. Erp2/راهکاران/5088/5091/config زنده لمس نشدند.

### موارد مانده / خارج از دامنه (صادقانه)
- UI امنیت (۷ پنجره + login/cookie/session/permission/idle) — blocked طبق بالا.
- event-log کامل/diff فیلدها، Autosave، AI، Excel import، proforma — معوق طبق تصمیم.
- bulk status — منتظر تصمیم کاتالوگ/transition.
- ماتریس کامل پوسته که در این چک‌پوینت انجام شد شامل light/dark، ۵ پنجره، ۸ جهت resize، snap سه لبه، min/max/restore/close، Ctrl+K/S/F، F2، Tab/arrows، refresh/deep link و اسموک موبایل است؛ Touch gestures، Screen Reader/کنتراست عددی، سایر مرورگرها و پرینتر واقعی تست نشده‌اند.

## بازگشایی ایراد مالک (کمبوهای لیست) و دامنهٔ فیلتر سرستون — 2026-12-19

### تشخیص runtime قابل‌مشاهدهٔ مالک (5088/5091)
- قبل از restart: Web pid 16759 و API pid 16740 از 09:35:14 با `dotnet run --no-build` اجرا شده بودند؛ HEAD شاخه در آن زمان پیش از commit `ebb48bd` (QC09، 11:18) بود، در حالی که dll های build روی دیسک 12:51 بازسازی شده بودند. یعنی اسمبلی‌های بارگذاری‌شدهٔ Web قدیمی بودند (استاتیک JS/CSS از دیسک سرو می‌شود و hash آن با 5188 یکی بود).
- DOM روی 5088 پیش از restart: فیلترهای مشتری/گروه `role=combobox` بدون `aria-autocomplete=list`، `readOnly=true`، placeholder خالی، toolbar «EXCEL | PDF | چاپ | ذخیرهٔ نما» — دقیقاً مشاهدهٔ مالک و ناشی از نسخهٔ قدیمی Erp.UI.Shared، نه خرابی ErpLookupPicker.
- restart هدفمند مجاز: فقط dev اصلی (Web 5088 / API 5091) با همان config و همان DB target (Erp2@192.168.11.82، Security.Enabled=false) و بدون هیچ mutation داده/ migration/ تغییر flag؛ API pid 130535 و Web pid جدید روی build همان HEAD (`1f50874`).
- پس از restart روی همان URL مالک: مشتری/گروه `role=combobox aria-autocomplete=list placeholder="نام یا کد مشتری…"`، toolbar «EXCEL | PDF | چاپ | ستون‌ها | ذخیرهٔ نما». آزمون واقعی 5088: کد «41001»، ارقام فارسی «۴۱۰۰۱»، نام «وکیوم»، ArrowDown+Enter، no-match («ناموجود-xyz» → پیام «مشتری یافت نشد.»)، clear با کلیک واقعی (مقدار خالی و لیست ۶ ردیف)، MDI (پنجرهٔ ثبت سفارش هم‌زمان): popup با z-index=1300، hit-test آیتم true و بیرون از clipping پنجره. نتیجه: ایراد کمبو ناشی از stale runtime بود؛ باگ فرضی اضافه ساخته نشد. نکتهٔ a11y باقی‌مانده: aria-label دکمهٔ Clear و دکمه‌های تقویم در DOM انگلیسی («Clear»/«Open») است (برچسب بصری/عملکرد سالم).

### قرارداد مصوب فیلتر ستونی (server-side) — پیاده‌شده در commit `c4bdfad`
- `filters` به‌صورت query-string تایپ‌دار: `field:op:value[|value2]` با `;` (AND بین ستون‌ها، حداکثر ۲۰ فیلتر، حداکثر ۲۰۰۰ کاراکتر). allowlist فیلدها/عملگرها: `orderNumber` (contains/equals، رشته با حفظ صفر اول، نرمال‌سازی ارقام فارسی)، `customerId`/`groupId`/`statusId` (equals)، `orderDate` (equals/lessOrEqual/greaterOrEqual/between با تاریخ date-only `yyyy-MM-dd`)، `totalQuantity` (equals/lessThan/lessOrEqual/greaterThan/greaterOrEqual/between اعشاری). خطای غیرمجاز/نامعتبر → `SalesValidationException` با پیام فارسی «فیلتر نامعتبر است: …» (400).
- پیاده‌سازی بدون SQL خام: switch روی allowlist در `SalesOrderStore.ApplyFilters`؛ `ISalesOrderStore.FacetsAsync` + endpoint `GET /api/sales/orders/facets?field=customer|group|status&search=&page=&pageSize=&filters=`؛ distinct سمت سرور از جدول سفارش‌های مجاز (soft-deleted حذف)، فیلتر خود ستون کنار گذاشته و سایر فیلترها اعمال، paging تا 50 و search؛ یکتایی برچسب مشتری از snapshot سفارش، وضعیت از OrderStatus؛ گروه با ID و برچسب از lookup سمت کلاینت.
- تست‌ها: `SalesOrderFilterContractTests` (۱۰) و `SalesOrderFilterStoreTests` با ۱۰۵ سفارش disposable روی SQLite (فیلتر همه ستون‌ها/ترکیب/صفر اول/بین/راستی‌آزمایی facet شامل paging/search/حذف soft-deleted/حذف فیلتر خود ستون) — سبز. build 0/0؛ full tests 264 passed + 1 skipped.
- **باقی‌مانده (هنوز پیاده نشده):** UI فیلتر داخل ردیف هدر ErpDataGrid (آیکن/popup به‌ازای هر نوع)، اتصال state واحد با فیلترهای بیرونی، saved-view capture/apply/version compatibility، export هم‌state، نشانگر فعال/clear، reset صفحه 1، تست‌های browser در light/dark/MDI و اسکرین‌شات‌ها. تا آن زمان و تایید روی نسخهٔ قابل‌مشاهدهٔ مالک، این مورد resolved اعلام نمی‌شود.

## فیلتر نوع‌دار ستون‌ها در ردیف هدر ErpDataGrid — تکمیل‌شده (2026-12-19)

### قرارداد و سرور (commit `c4bdfad` + اصلاح binding در `37d4cbe`)
- پارامتر `filters` در `GET /api/sales/orders` (پس از اصلاح به پارامتر موقعیتی رکورد تا `[AsParameters]` آن را bind کند): `field:op:value[|value2]` با `;` (AND، سقف ۲۰ فیلتر/۲۰۰۰ کاراکتر).
- allowlist: `orderNumber` (contains/equals؛ رشته با حفظ صفر اول، ارقام فارسی نرمال)، `customerId`/`groupId`/`statusId` (equals)، `orderDate` (equals/greaterOrEqual/lessOrEqual/between با date-only `yyyy-MM-dd`)، `totalQuantity` (equals/lessThan/lessOrEqual/greaterThan/greaterOrEqual/between).
- فیلد/عملگر/مقدار غیرمجاز → 400 با پیام فارسی؛ تأیید زنده: `GET /api/sales/orders?filters=rawSql:equals:1` → `400 {"code":"sales_validation","message":"فیلتر نامعتبر است: فیلد «rawSql» مجاز نیست."}` (5091 و 5195).
- `GET /api/sales/orders/facets?field=customer|group|status&search=&page=&pageSize=&filters=`: distinct سمت سرور از سفارش‌های مجاز (soft-deleted حذف)، فیلتر خود ستون حذف و سایر فیلترها اعمال، paging (UI تا ۳۰ در صفحه؛ سقف سرور ۵۰) و search. تست SQLite با ۱۰۵ سفارش disposable (`SalesOrderFilterStoreTests`).

### UI (commit `37d4cbe`)
- `ErpDataGrid<T>`: پارامترهای `ColumnFilters`، `FilterValues` (canonical)، `FilterApplied`، `ClearAllFiltersRequested`، `FacetLoader`؛ آیکن فیلتر داخل همان سلول هدر کنار عنوان/sort با `HeaderTemplate` (کلیک آیکن/popup با `stopPropagation` هرگز sort را عوض نمی‌کند)؛ ستون‌های checkbox/اقدامات فیلتر ندارند.
- انواع فیلتر: متن (contains/equals)، عدد اعشاری (۶ عملگر + between با دو ورودی)، تاریخ شمسی (ErpDatePicker، تبدیل به date-only؛ بین دو تاریخ/از تاریخ/تا تاریخ/برابر)، انتخاب facet (جستجو + بارگذاری صفحهٔ بعد + انتخاب ID پایدار). اعتبارسنجی سمت کلاینت با پیام فارسی و سپس اعتبارسنجی سمت سرور.
- popup با `position:fixed` نسبت به `.erp-window` (ریشهٔ transform) لنگر می‌شود؛ `filterAnchor` در `erp-desktop.js` مختصات را نسبت به پنجره می‌دهد، در صورت کمبود فضا ارتفاع را محدود و در صورت لازم بالا/پایین می‌چیند (clip نمی‌شود). z-index پاپ‌آپ ۱۲۰۰ و تقویم Mud ۱۳۰۰.
- state واحد در `SalesOrderListWindow`: `FilterValues` canonical از همان فیلدهای فیلتر بیرونی (شماره/مشتری/گروه/از-تا تاریخ) + فیلترهای ستونی (وضعیت/جمع مقدار)؛ اعمال از هدر، فیلتر بیرونی را هم به‌روز می‌کند و برعکس. تغییر فیلتر → `Page.First` + reload؛ sort مستقل؛ نشانگر فعال روی آیکن + چیپ «N فیلتر فعال» + «پاک‌کردن فیلترها»؛ پاک‌کردن تکی از داخل popup.
- facetها: مشتری/وضعیت با برچسب snapshot/عنوان از سرور (fallback: «مشتری <id>»/«وضعیت <id>»)؛ گروه: ID از facet سرور و برچسب از lookup گروه‌ها؛ در نبود نام در lookup → «گروه <id> — نام گروه در فهرست در دسترس نیست» (تست واحد `Group_facet_label_falls_back_honestly...`). جستجوی گروه: تطبیق نام/کد در lookup به ID و سپس facet سرور برای همان IDها (هرگز کل master به‌عنوان گزینه).
- saved view: `CaptureFilters` کلید جدید `filters` (سیم کامل canonical) را علاوه بر کلیدهای قدیمی ذخیره می‌کند؛ `ApplyListViewFilters` ابتدا `filters` و در نبود آن کلیدهای legacy را می‌خواند (سازگاری نسخه؛ تست واحد + اعمال زندهٔ نمای قدیمی «نمای QC» با ۹ ردیف).
- export: `Load` همان `filters` canonical را برای هر صفحه می‌فرستد؛ تست واحد `Export_loads_all_pages_with_the_same_canonical_filter_state` (pageSize=100 با همان فیلتر)؛ خروجی از همان ServerData/sort/view استفاده می‌کند.
- بومی‌سازی: فرهنگ درخواست App.Web به `fa-IR` pin شد تا MudBlazor v9 مسیر `MudLocalizer` را واقعاً به‌کار گیرد (قبلاً به‌خاطر UICulture انگلیسی، ترجمه‌ها نادیده گرفته می‌شد). حالا `MudInput_Clear=پاک‌کردن`، `MudBaseDatePicker_Open=باز کردن تقویم`، `MudDataGrid_ShowColumnOptions=گزینه‌های ستون`، `MudDataGrid_Sort=مرتب‌سازی`، `MudDataGridPager_*=صفحهٔ اول/قبل/بعد/آخر`؛ `ErpDatePicker` نیز `AdornmentAriaLabel="باز کردن تقویم"` دارد.

### تست‌ها (نهایی)
- `dotnet build Erp.sln`: 0 warning / 0 error.
- `dotnet test Erp.sln --no-build`: 272 passed, 1 skipped (Infrastructure SQL numbering وابسته به env) — شامل `SalesOrderFilterContractTests` (۱۰)، `SalesOrderFilterStoreTests` (۲ روی ۱۰۵ سفارش disposable)، `HeaderFilterTests` (۸؛ رندر آیکن‌ها، اعمال/پاک‌کردن/ترکیب با state بیرونی، اعتبارسنجی between، facet و برچسب گروه/fallback، saved view + legacy، export هم‌state) و ۱۳۰ تست قبلی UI.Shared.
- شمارش نهایی تست‌ها پس از افزودن بومی‌سازی صفحه‌بند: UI.Shared 138 (شامل ۸ تست جدید HeaderFilterTests)، کل **272 passed + 1 skipped**.

### شواهد مرورگر (نسخهٔ قابل‌مشاهدهٔ مالک https://localhost:5088، API 127.0.0.1:5091، build commit `37d4cbe`+localizer)
- runtime نهایی از کد `49ab97d`: API pid **171323** روی 127.0.0.1:5091 و Web pid **171432** روی https://localhost:5088 (فرایندهای wrapper: 171275/171383)؛ ایزوله: API pid 171166 (5195) و Web pid 171196 (5188). `/api/sales/configuration`=200 و `/`=200. تأیید نهایی روی 5088 پس از restart: ۶ آیکن فیلتر، facet وضعیت «ثبت شده ۶»، اعمال → chip «۱ فیلتر فعال»، clear-all → ۶ ردیف؛ همهٔ aria-labelها فارسی (از جمله «صفحهٔ اول/قبل/بعد/آخر» و «گزینه‌های ستون»؛ هیچ «Open/Clear/Column options/First page» انگلیسی نماند).
- light/نرمال (پنجره 1008×630): آیکن‌های ۶ ستون داده، بدون آیکن برای اقدامات؛ popup شماره سفارش: `gapTop=6px`، hit-test داخل popup true؛ اعمال `orderNumber:contains:05274` → ۱ ردیف، chip «۱ فیلتر فعال»، مقدار فیلتر بیرونی همگام؛ sort با کلیک عنوان (aria-sort=ascending) بدون حذف فیلتر.
- ترکیب: شماره ۰۵۲۷۴ + facet وضعیت «ثبت شده» → chip «۲ فیلتر فعال»، active روی هر دو آیکن؛ facet مشتری با فیلتر شماره فعال فقط «آقای منطقی ۱» را نشان داد (اعمال سایر فیلترها، حذف فیلتر خود ستون).
- facet مشتری جستجوی «توچال» → «فنی و مهندسی توچال تهویه ایرانیان ۳» → اعمال → ۳ ردیف، مقدار کمبوی بیرونی «فنی و مهندسی توچال تهویه ایرانیان — ۴۱۴۹۲».
- جمع مقدار: between با ۲۰ و ۵ → خطای «ابتدای بازه نباید بعد از انتهای آن باشد.»؛ با ۵ و ۲۰ → ۴ ردیف (۸،۲۰،۵،۸٫۵).
- تاریخ: تقویم شمسی (z-index=1300 بالای popup با z=1200)، انتخاب ۲۸ آذر ۱۴۰۵ → مقدار «۱۴۰۵/۰۹/۲۸»؛ greaterOrEqual → ۱ ردیف (۰۵۲۷۴۰۰۱۳، ۱۴۰۵/۰۹/۲۸). بدون تاریخ → «تاریخ را انتخاب کنید.».
- clear تکی (chip از ۲ به ۱) و clear-all (chip حذف، ۶ ردیف).
- MDI: پنجرهٔ دوم «ثبت سفارش مشتری» باز؛ پس از drag پنجرهٔ لیست به `translate(228px,84px)` popup با gap=6 نسبت به همان پنجره و hit-test true؛ maximized (۰,۰ ۱۴۴۰×۸۳۶) gap=6، facetها با برچسب/تعداد.
- dark: کلاس `.erp-shell.dark`، popup با `bg=rgb(39,52,73)`/`color=rgb(232,237,246)`/`border=rgb(53,68,92)`، اعمال facet مشتری «آقای منطقی» → ۱ ردیف؛ بازگشت به light.
- aria فارسی روی 5088: «پاک‌کردن»، «باز کردن تقویم»، «مرتب‌سازی»، «گزینه‌های ستون»، «صفحهٔ اول/قبل/بعد/آخر» (به‌جز «Column options» که ترجمه شد؛ تأیید نهایی پس از restart نهایی در همین گزارش).
- ماندگاری: refresh صفحه → فیلترها ریست (state در حافظه)؛ saved view باقی می‌ماند.
- ایزولهٔ 5188 (DB `ERP_QC_Fix_5371d35f26`): facet گروه «PVC — ۱ (۱۰۶)»؛ facet وضعیت «ثبت شده ۱۰۶»؛ ذخیرهٔ نمای «Header QC View» → پاک‌کردن همه → اعمال نما → chip=۱ و active وضعیت؛ refresh → فیلتر ریست و نما باقی؛ اعمال نمای قدیمی «نمای QC» → orderNumber active و ۹ ردیف؛ حذف نمای تست → فقط «نمای QC» ماند (cleanup).
- اسکرین‌شات‌ها در `scratch/header-filter-evidence/`: `light-normal-header-row.png`، `light-normal-facet-popup.png`، `light-normal-orderNumber.png`، `light-normal-combined.png`، `light-normal-datefilter.png`، `light-mdi-normal-popup.png`، `light-maximized-popup.png`، `light-moved-window-popup.png`، `dark-popup.png`، `dark-filtered.png`، `isolated-saved-view-applied.png`، `final-light-owner-url.png`.

### وضعیت
- این بسته (backend facets + UI هدر + state واحد + saved view/version + export + بومی‌سازی + ماتریس مرورگر) **انجام و روی نسخهٔ قابل‌مشاهدهٔ مالک (5088) مستقر و اثبات شد**؛ بدون merge/push و بدون هیچ mutation روی Erp2/راهکاران (فقط خواندن؛ ذخیره/حذف نما فقط روی DB ایزوله انجام شد).
- موارد خارج از این بسته همچنان باز است: UI امنیت (نیاز ورود تعاملی/vault مالک)، push (credential مالک)، تصمیم‌های باز bulk-status و autosave (معوق).

## بازخورد مالک پس از header filters: خطای نماهای ذخیره‌شده روی Erp2 و ساده‌سازی پنل فیلتر — 2026-12-19

### ریشه‌یابی واقعی (فقط read-only)
- پیامUI: «دریافت نماهای ذخیره‌شده انجام نشد: خطای سرور؛ لطفاً دوباره تلاش کنید.» از `GET /api/ui/grid-views?gridKey=sales-order-list` (BFF → API 5091) روی Erp2 می‌آید.
- لاگ API (`scratch/main-api-restart.log`): `Microsoft.Data.SqlClient.SqlException … Invalid object name 'ui.UserGridView'` برای GET/POST `/api/ui/grid-views` و `Invalid object name 'ui.UserPinnedRecord'` برای `/api/ui/pins`. لاگ Web: `GET/POST http://127.0.0.1:5091/api/ui/grid-views`.
- schema واقعی Erp2 (probe فقط‌خواندنی `scratch/ui-schema-probe`): schemas موجود فقط `sales`، `security`؛ **schema `ui` وجود ندارد**؛ `ui.__EFMigrationsHistory` وجود ندارد؛ `ui.UserGridView` ستون/جدول ندارد؛ تاریخچهٔ `dbo.__EFMigrationsHistory` فقط دو migration امنیت (آخرین `20261213055042_ERP052IntegerKeysAndAudit`) را دارد.
- کد: migration موردنیاز `src/Erp.Infrastructure/Migrations/UiPreferencesDb/20261219065158_CreateUiPreferences.cs` (context `UiPreferencesDbContext`، history table `ui.__EFMigrationsHistory`) است اما هیچ‌جا Apply خودکار نمی‌شود (`Security:ApplyMigrationsOnStartup` فقط bootstrapper امنیت را صدا می‌زند) و روی Erp2 اعمال نشده است.
- **Blocker واقعی:** برای کارکرد نماها روی Erp2 اعمال migration `UiPreferencesDbContext` روی Erp2 لازم است. طبق قید، هیچ migration روی Erp2 اجرا نشد و اجرای remote برای approval متوقف شد. دستور پیشنهادی پس از تأیید (بدون secret در سند):
  `dotnet ef database update --project src/Erp.Infrastructure --startup-project src/Erp.Api --context UiPreferencesDbContext`
- خطا swallow/جعل لیست خالی نشد؛ API همچنان 500 صادق برمی‌گرداند و UI خطا را تنها در همان بخش نشان می‌دهد.

### تغییرات UI طبق تصمیم مالک (commit `81b0bce` — «feat(ui): header-only list filters and contained compact saved-views tool (ERP-074)»)
- پنل فیلتر بیرونی لیست (شماره/مشتری/گروه/از تاریخ/تا تاریخ/جستجو/پاک‌کردن) **حذف شد**؛ تنها منبع فیلتر، آیکن‌های سرستون (state واحد canonical) + چیپ «N فیلتر فعال» و «پاک‌کردن فیلترها» در toolbar است. این تصمیم همگامی external controls brief قبلی را supersede می‌کند.
- سازگاری saved view حفظ شد: کلید `filters` + کلیدهای legacy (`orderNumber`/`customerId`/`groupId`/`dateFrom`/`dateTo`) همچنان خوانده/نوشته می‌شوند و Load همان پارامترهای legacy را نیز می‌فرستد (سازگاری با نماها/تست‌های قدیمی).
- قابلیت نما تبدیل شد به ابزار اختیاری جمع‌وجور: دکمهٔ toolbar با عنوان «تنظیمات ذخیره‌شدهٔ جدول» (data-grid-save-view) که پنل `data-saved-views-panel` را باز/بسته می‌کند (پیش‌فرض بسته). داخل پنل: عنوان روشن + توضیح، فهرست نماها (اعمال/حذف)، فرم ذخیرهٔ نما، و در صورت خطا **فقط همان‌جا** `data-views-error` + دکمهٔ «تلاش دوباره» (`data-views-retry`).
- بنر دائمی `data-view-error` بالای گرید حذف شد؛ خطای بارگذاری نما (GET) نه reload گرید را مختل می‌کند نه فیلتر/خروجی؛ با بستن پنل هیچ خطای نامرتبطی روی جدول نمی‌ماند.
- نکته: `/api/ui/pins` نیز روی Erp2 به علت نبود `ui.UserPinnedRecord` خطا می‌دهد؛ بارگذاری پین‌ها silent است ولی عمل Pin/Unpin هم همچنان به همان migration نیاز دارد (جزو همین blocker).

### آزمون‌ها و شواهد
- build 0 warning/0 error؛ `dotnet test Erp.sln --no-build`: **269 passed + 1 skipped** (UI.Shared 135).
- تست‌های جدید/به‌روزرسانی‌شده: `Outer_duplicate_filter_panel_is_removed_and_clear_all_lives_in_toolbar_only`، `Saved_views_tool_is_closed_by_default_and_its_failure_stays_inside_the_tool_with_retry` (store خطا‌دهنده → گرید/فیلتر سالم، خطا+retry داخل پنل)، به‌روزرسانی تست‌های saved-view/legacy/export برای باز کردن پنل جمع‌وجور؛ `Qc09SalesOrderListFilterTests` (مربوط به پنل بیرونی حذف‌شده) حذف شد.
- مرورگر روی نسخهٔ مالک 5088 (build جدید، API pid 179764 / Web pid 179897): `.sales-list-filters`=0 و هیچ فیلد بیرونی؛ toolbar «EXCEL | PDF | چاپ | ستون‌ها | تنظیمات ذخیره‌شدهٔ جدول»؛ ۶ آیکن هدر؛ بدون هیچ بنر خطا؛ اعمال facet مشتری → ۳ ردیف و chip=۱؛ باز کردن «تنظیمات ذخیره‌شدهٔ جدول» → `data-views-error` «دریافت نماهای ذخیره‌شده انجام نشد: خطای سرور؛ لطفاً دوباره تلاش کنید.» + «تلاش دوباره»؛ retry همچنان صادقانه خطا (schema مفقود) ولی گرید/فیلتر سالم (۳ ردیف، chip=۱)؛ بستن پنل → صفر بنر؛ clear-all → ۷ ردیف. اسکرین‌شات‌ها: `main-no-outer-panel.png`، `main-views-error-contained.png`.
- مرورگر روی ایزولهٔ 5188: پنل نماها پیش‌فرض بسته، خطا=0؛ اعمال نمای legacy «نمای QC» → orderNumber active، ۹ ردیف (و ستون وضعیت مخفی طبق نما)؛ فیلتر facet مشتری، ذخیرهٔ «Saved Tool QC» → اعمال → chip=۱ و active؛ حذف → فقط «نمای QC» ماند؛ بستن پنل → ۰ خطا. اسکرین‌شات: `isolated-views-tool.png`.

### وضعیت
- رفع ظاهری/UX طبق تصمیم مالک انجام و روی 5088/5188 اثبات شد؛ **خطای نماها روی Erp2 تا اجرای migration با تأیید مالک/معمار باز است** (بدون migration روی Erp2). بدون merge/push؛ فقط commit محلی.

## پیگیری دستور مالک: رفع ریشه‌ای خطای نماهای ذخیره‌شده روی Erp2 — preflight و درخواست مجوز migration (2026-12-19)
- **تکرار تشخیص read-only (بدون تغییر):** schema `ui` در Erp2 نیست؛ `ui.__EFMigrationsHistory`/`ui.UserGridView`/`ui.UserPinnedRecord` وجود ندارند؛ `dbo.__EFMigrationsHistory` فقط `InitialSecurity` و `ERP052IntegerKeysAndAudit`؛ خطای زندهٔ API: `Invalid object name 'ui.UserGridView'` (و `ui.UserPinnedRecord` برای pins). این خطای واقعی سرور است و با مخفی‌کردن پیام رفع نمی‌شود؛ تنها راه ریشه‌ای، اعمال migration جامانده روی Erp2 است.
- **preflight فقط‌خواندنی (scratch/ui-schema-probe):** هدف `192.168.11.82 / Erp2`؛ principal `security.User.Id` از نوع `int NOT NULL PK` با یک ردیف (`admin`)؛ هیچ جدول/شمای مشابه `ui` در هیچ schema وجود ندارد؛ login برنامه مجوزهای `CREATE SCHEMA=1` و `CREATE TABLE=1` (نقش `db_owner`) را دارد؛ `dotnet ef migrations has-pending-model-changes --context UiPreferencesDbContext` → «No changes have been made to the model since the last migration».
- **اسکریپت تولیدشده (بدون اجرا):** `docs/ui-preferences-migration.sql` (۷۹ خط) — فقط DDL افزاینی: `CREATE SCHEMA [ui]`، `ui.__EFMigrationsHistory`، `ui.UserGridView` و `ui.UserPinnedRecord` با ایندکس‌های یکتا/معمولی و FK به `security.User(Id)`، سپس یک INSERT در `ui.__EFMigrationsHistory` برای `20261219065158_CreateUiPreferences`. هیچ DROP/ALTER/UPDATE/DELETE روی جداول موجود (sales/security) ندارد؛ کاربر یا نمای موجودی در Erp2 برای از دست رفتن وجود ندارد (schema اصلاً نبوده).
- **دستور اعمال (پس از مجوز صریح):**
  `dotnet ef database update --project src/Erp.Infrastructure --startup-project src/Erp.Infrastructure --context UiPreferencesDbContext` (یا اجرای اسکریپت `docs/ui-preferences-migration.sql` روی Erp2).
- **وضعیت:** تا این لحظه **هیچ migration یا تغییری روی Erp2 اجرا نشده** و اجرای remote متوقف و منتظر approval است.
- **تست‌های افزوده در همین پیگیری:** «جدول مستقل از preference» (در تست failure+retry علاوه بر ردیف/فیلتر، export هم با همان state و pageSize=100 هنگام خطای store انجام می‌شود) و `Saved_view_save_failure_stays_inside_the_tool_and_grid_stays_usable` (خطای ذخیره فقط داخل پنل، بدون بنر، گرید و فیلتر سالم). build 0/0؛ تست‌ها **270 passed + 1 skipped** (UI.Shared 136).
- پنل فیلتر بیرونی حذف‌شده و ابزار جمع‌وجور «تنظیمات ذخیره‌شدهٔ جدول»/سازگاری legacy از commit `81b0bce` بدون تغییر و روی 5088 فعال است.

## بستهٔ نهایی مالک: صفحه‌بندی همیشه‌قابل‌مشاهده، حذف اسکرول افقی، اقدامات compact و پیام خطای مرتبط با blocker (2026-12-19)
- **ریشهٔ خطای نما/پین (تأییدشده):** schema `ui` و جدول‌های `ui.UserGridView` / `ui.UserPinnedRecord` روی Erp2 ساخته نشده‌اند. API در `UiPreferencesEndpoints` اکنون خطای SQL 208 مربوط به `ui.*` را به `503` با کد `ui_preferences_unavailable` و پیام عملیاتی ترجمه می‌کند: «تنظیمات ذخیره‌شدهٔ کاربران در پایگاه داده آماده نیست: schema «ui» یا جدول‌های ui.UserGridView / ui.UserPinnedRecord ساخته نشده‌اند؛ اعمال migration تنظیمات کاربران لازم است.» BFF این کد را با پیام فارسی و عمل («پین کردن رکورد انجام نشد: …» / «دریافت نماهای ذخیره‌شده انجام نشد: …») نگه می‌دارد؛ خطا swallow یا لیست خالی موفق جعل نمی‌شود. روی Erp2 هیچ migration یا داده‌ای تغییر نکرد.
- **اسکریپت افزایشی برای بازبینی/اجرا پس از مجوز:** `docs/ui-preferences-migration.sql` (فقط `CREATE SCHEMA [ui]`، `ui.__EFMigrationsHistory`، دو جدول `ui.*` با ایندکس‌های فیلترشده و FK به `security.User(Id)`، سپس INSERT تاریخچه؛ بدون DROP/ALTER/UPDATE/DELETE روی sales/security). **پیش‌نیازها:** قبل از اجرا backup کامل Erp2 (یا snapshot قابل‌بازیابی) گرفته شود؛ اسکریپت تک‌تراکنشی است و در صورت خطا ROLLBACK می‌شود؛ rollback پس از اعمال موفق = حذف فقط `ui.UserGridView`، `ui.UserPinnedRecord`، `ui.__EFMigrationsHistory` و `DROP SCHEMA [ui]` (داده‌ای از sales/security حذف نمی‌شود). اجرای remote همچنان **متوقف و منتظر approval مستقل** است.
- **UI صفحه‌بندی:** کامپوننت جدید `ErpGridPager.razor` جای پوینتر خالی Mud را گرفت و همیشه داخل `.mud-table-pagination` قابل مشاهده است: «صفحهٔ X از Y»، «A تا B از N مورد»، دکمه‌های شماره صفحه با ellipsis (صفحات زیاد)، قبلی/بعدی غیرفعال در مرزها، انتخاب pageSize (۱۰/۲۰/۵۰/۱۰۰)، حالت صفر نتیجه «صفحهٔ ۰ از ۰ / ۰ مورد»، تک‌صفحه «صفحهٔ ۱ از ۱». فیلتر جدید صفحه را به ۱ برمی‌گرداند؛ پس از حذف آخرین ردیف آخرین صفحه، `HandleServerData` صفحه را clamp و reload می‌کند (`RequestClampOnNextLoad`/`SetGridPage`).
- **چیدمان بدون اسکرول افقی:** `ErpDataGrid` با `FillHeight` ستون `flex` می‌شود (`.erp-fill-height`) و زنجیرهٔ `.window-content > .window-content-inner > .mud-application-layout-rtl > .sales-list-page > .erp-grid-shell` ارتفاع را محدود می‌کند تا جدول داخل `.mud-table-container` اسکرول عمودی کند و فوتر پایین ثابت بماند. `Breakpoint="Breakpoint.None"` روی `MudDataGrid` از تبدیل ریسپانسیو/چیدمان عمودی Mud در موبایل جلوگیری می‌کند. CSS: `table-layout:fixed`، عرض‌های درصدی ستون‌های لیست سفارشات، `white-space:normal`+`overflow-wrap:anywhere` برای نام‌های بلند، بدون `overflow:hidden` برای بریدن داده. دکمه‌های فیلتر/مرتب‌سازی سرستون در همهٔ ستون‌ها داخل محدودهٔ th می‌مانند.
- **اقدامات ردیف:** `ErpRowActionButtons` حالت `Compact` گرفت: یک دکمهٔ ⋮ با منوی `position:fixed` لنگردار به دکمه درون پنجره (JS `rowMenuAnchor`) شامل همهٔ اقدامات قبلی (ویرایش، کپی، حذف، تاریخچه، پین/حذف پین)؛ backdrop برای بستن با کلیک بیرون؛ تست‌های موجود اقدامات از منو همچنان سبزند.
- **خطای مستقل و اعلان‌ها:** خطای پین در `pinError` جدا از `error` نمایش داده می‌شود (بستن مستقل)؛ پنل «تنظیمات ذخیره‌شدهٔ جدول» خطای خودش را با «تلاش دوباره» نگه می‌دارد و گرید/فیلتر/خروجی مستقل کار می‌کنند. اعلان موفقیت حذف گروهی با دکمهٔ بستن و انقضای خودکار ۸ ثانیه‌ای پاک می‌شود و خطای پین مستقل را پاک/پنهان نمی‌کند.
- **تست‌ها:** `SalesPaginationAndLayoutTests` (۸ تست): حالت تک‌صفحه/صفر/ellipsis، ناوبری و pageSize با fixture ۱۰۵ ردیفی disposable، ریست صفحه با فیلتر و صفر نتیجه، clamp پس از حذف تنها ردیف صفحهٔ آخر با fixture ۱۰۱ ردیفی، منوی compact با پنج اقدام، پیادهٔ خطای پین با blocker `ui.UserPinnedRecord`/`migration` و استقلال از موفقیت حذف گروهی/بستن اعلان، انقضای خودکار اعلان. کل: `dotnet build Erp.sln` → **0 Warning / 0 Error**؛ `dotnet test Erp.sln --no-build` → **278 passed + 1 skipped** (Application 28، Domain 23، App.Web 22، Infrastructure 27+1 skip، UI.Shared 144، Api 34).
- **Browser روی نسخهٔ مالک 5088 (build جدید؛ Web pid 206310/بعد 207154، API pid 206195/بعد 207126):**
  - دسکتاپ ۱۴۴۰×۹۰۰، پنجرهٔ Normal (1008×630): `.mud-table-container` clientWidth/scrollWidth = **970/970**؛ فوتر داخل پنجره؛ «صفحهٔ ۱ از ۱ / ۱ تا ۵ از ۵ مورد» (تعداد زندهٔ Erp2 در این لحظه ۵ سفارش بود)؛ prev/next غیرفعال؛ هر ۶ ستون دادهٔ دارای F/S داخل th؛ کلیک واقعی sort → ascending/descending و ردیف اول تغییر کرد؛ کلیک واقعی ⋮ → منوی «ویرایش | کپی | حذف | تاریخچه | پین» در محدودهٔ پنجره؛ کلیک واقعی تاریخچه → باز شدن پنل و بستن با Escape.
  - Maximized (1440×836): فوتر داخل پنجره، tc **1164/1164**، «صفحهٔ ۱ از ۱».
  - Dark: فوتر (bg `rgb(39,52,73)`) و منوی اقدامات و popup فیلتر در پنجره و قابل render؛ پس از بستن منو با کلیک واقعی، popup فیلتر hit-test داخل خود popup شد (`z=1200`).
  - موبایل ۳۹۰×۸۴۴ (mobile emulation): پنجره 390×630؛ `.sales-list-page` ارتفاع 584 (محدود)، فوتر داخل پنجره `[11,606..645]`؛ tc عرض **368/368** (بدون اسکرول افقی) و اسکرول عمودی داخلی 378/1209؛ ستون‌ها جمع‌شده (22,52,99,44,48,33,40,29)؛ دکمه‌های F/S داخل th؛ popup فیلتر `[83,295,300,151]` داخل پنجره و viewport و hit داخل popup؛ منوی ⋮ `[9,201,170,158]` داخل پنجره.
  - خطاها روی 5088: کلیک واقعی پین در منو → `[data-pin-error]` با متن «پین کردن رکورد انجام نشد: تنظیمات ذخیره‌شدهٔ کاربران … ui.UserGridView / ui.UserPinnedRecord … migration …» و نبود `[data-list-error]`؛ باز کردن «تنظیمات ذخیره‌شدهٔ جدول» → همین متن با پیشوند «دریافت نماهای ذخیره‌شده انجام نشد: …» + «تلاش دوباره» و گرید همچنان ۵ ردیف؛ خطای پین بعد از باز/بستن پنل نما باقی ماند و با × بسته شد. `GET http://127.0.0.1:5091/api/ui/grid-views?gridKey=sales-order-list` → HTTP **503** با JSON کد `ui_preferences_unavailable` و همان پیام (قبلاً 500/SqlException).
  - سایر پنجره‌ها: پنجرهٔ سطل زباله با CSS جدید باز شد؛ tc **890/890**، ۱۰ ردیف، بدون overflow افقی.
- **Browser روی ایزوله 5188 (DB disposable، ۱۰۶ ردیف):** صفحهٔ ۱: «صفحهٔ ۱ از ۶ / ۱ تا 20 از ۱۰۶ مورد» (فارسی: «۱ تا ۲۰ از ۱۰۶ مورد»)، ۲۰ ردیف، فوتر داخل پنجره، tc **960/960** و اسکرول داخلی 425/712؛ صفحهٔ ۲ («۲۱ تا ۴۰ از ۱۰۶ مورد»)، صفحهٔ ۶ («۱۰۱ تا ۱۰۶ از ۱۰۶ مورد»، ۶ ردیف، next غیرفعال)؛ pageSize=50 → «صفحهٔ ۱ از ۳ / ۱ تا ۵۰ از ۱۰۶ مورد»، ۵۰ ردیف؛ pageSize=10 → «صفحهٔ ۱ از ۱۱ / ۱ تا ۱۰ از ۱۰۶ مورد» با دکمه‌های `۱,۲,۳,…,۱۱` (ellipsis=1)؛ رفتن به صفحهٔ ۳ («۲۱ تا ۳۰») سپس اعمال فیلتر وضعیت → بازگشت به «صفحهٔ ۱ از ۱۱ / ۱ تا ۱۰ از ۱۰۶ مورد» با chip «۱ فیلتر فعال»؛ clear-all سالم. **حذف/clamp واقعی روی دادهٔ Erp2 انجام نشد (ممنوع)؛ روی fixture disposable ۱۰۱ ردیفی در تست خودکار پوشش داده شد.** fixture ایزولهٔ ۱۰۶ ردیفی هم دست‌نخورده ماند.
- **شواهد تصویری (scratch/header-filter-evidence):** `after-layout-normal.png`، `after-layout-maximized.png`، `after-layout-rowmenu.png`، `mobile-list-fixed.png`، `mobile-filter-popup.png`، `desktop-list-fixed.png`، `pin-error-linked.png`، `row-menu-history-real.png`، `real-filter-applied.png`، `dark-list-footer.png`، `dark-row-menu.png`، `dark-filter-popup.png`، `trash-grid-after-css.png`، `isolated-page1.png`، `isolated-last-page.png`، `isolated-filter-page1.png`، `isolated-ellipsis.png`.
- **Blocker باز:** خطای نماها/پین روی Erp2 تا اجرای migration `CreateUiPreferences` (اسکریپت بالا) با مجوز مستقل مالک/معمار باقی است؛ بدون آن فقط پیام صادقانه/قابل‌اقدام و استقلال گرید فراهم شده است. بدون merge/push؛ سایر blockerهای قبلی (ورود تعاملی/vault برای UI امنیت، credential push، تصمیمات bulk-status، Autosave/Eventlog/AI/proforma معوق) بدون تغییرند.

## اجرای مجاز migration `ui` روی Erp2، اثبات رفع 500 و وضعیت sync گیت‌هاب (2026-12-19)
- **مجوز:** مالک صریحاً اجرای migration افزایشی `20261219065158_CreateUiPreferences` با `UiPreferencesDbContext` روی `Erp2@192.168.11.82` را مجاز کرد (محدودیت انتظار مجوز supersede شد)؛ هیچ migration/تغییر دیگری روی sales/security/Rahkaran انجام نشد.
- **preflight دوباره (read-only):** مقصد `192.168.11.82 / Erp2` (config `src/Erp.Api/appsettings.Development.json`، بدون چاپ secret)؛ login نقش `db_owner` و `sysadmin`؛ schemaهای موجود فقط `sales`,`security`؛ `ui.__EFMigrationsHistory` و جداول `ui.*` غایب؛ `security.User.Id` از نوع `int NOT NULL IDENTITY`؛ `dbo.__EFMigrationsHistory` دو ردیف و `sales.__EFMigrationsHistory` سه ردیف (بدون تغییر پس از اجرا).
- **backup (قبل از اجرا):** `BACKUP DATABASE [Erp2] TO DISK = '/var/opt/mssql/data/Erp2_ui_pre_20261219_120634.bak' WITH COPY_ONLY, INIT, CHECKSUM` → `BackupType=1 (Full)`, `BackupSize=13,721,600 bytes`, `BackupStart=12/19/2026 12:06:35 PM`, `damaged=False`, `has_backup_checksums=True`؛ `RESTORE VERIFYONLY FROM DISK = ... WITH CHECKSUM` موفق («backup set on file 1 is valid»)؛ رکورد در `scratch/erp2-ui-backup-handle.txt`. مسیر روی SQL Server همان میزبان است و برای بازیابی در دسترس (`RESTORE DATABASE Erp2 FROM DISK = '/var/opt/mssql/data/Erp2_ui_pre_20261219_120634.bak' WITH REPLACE, ...` پس از مجوز). recovery model پیش از اجرا `FULL`.
- **اجرای EF (هدفمند، فقط همین context/شناسه؛ بدون secret در آرگومان/لاگ):** `ERP_DESIGN_CONNECTION` از config خوانده شد (نه چاپ) و `dotnet ef database update 20261219065158_CreateUiPreferences --project src/Erp.Infrastructure --startup-project src/Erp.Infrastructure --context UiPreferencesDbContext` → exit 0، «Applying migration '20261219065158_CreateUiPreferences'. Done.»؛ لاگ در `scratch/erp2-migration-apply.log`. اسکریپت دستی ۷۹ خطی اجرا **نشد** (non-idempotent).
- **readback پس از اجرا:** `ui.__EFMigrationsHistory` = `20261219065158_CreateUiPreferences | 10.0.16`؛ جداول `ui.UserGridView` و `ui.UserPinnedRecord` با `Id int IDENTITY` و شش فیلد audit (`CreatedBy/CreatedAt`, `ModifiedBy/ModifiedAt`, `DeletedBy/DeletedAt`)؛ ۸ FK به `security.User(Id)`؛ ایندکس‌ها شامل PK کلاستری، ایندکس‌های FK و دو ایندکس یکتای فیلترشده `IX_UserGridView_UserId_GridKey_Name` (`DeletedAt IS NULL`) و `IX_UserPinnedRecord_UserId_RecordType_RecordId` (`DeletedAt IS NULL`)؛ پیش از fixture هر دو جدول خالی. شمارش‌های business قبل/بعد یکسان: `SalesOrderAll=15`, `SalesOrderActive=5`, `Users=1`, `SalesOrder range: count=15/minId=1/maxId=15/maxOrderNumber=ERP060-UI-20261213-1349` (هیچ سفارش واقعی تغییر نکرد).
- **API مستقیم (5091):** `GET /api/ui/grid-views?gridKey=sales-order-list` → **200** `[]`؛ `GET /api/ui/pins` → **200** `[]` (قبلاً 503/500). fixture برچسب‌دار `QC-074-Migration-Probe-20261219`: POST view → 200 `id=1`، GET مجدد آن را برگرداند؛ POST pin → 200 `id=1`، GET مجدد برگرداند؛ reload سالم؛ DELETE هر دو → 204؛ GETهای بعدی `[]`.
- **BFF/UI روی 5088 (version 780d851):** باز کردن «تنظیمات ذخیره‌شدهٔ جدول» بدون خطا (پنل خالی «هنوز نمای ذخیره‌شده‌ای…»)، ذخیرهٔ نمای `QC-074-Probe-20261219` از UI، reload کامل صفحه و مشاهدهٔ همان نما از DB؛ بازگشت به حالت اولیه. Pin با کلیک واقعی از منوی ⋮ ثبت شد (`حذف پین` پس از reload هم باقی ماند)؛ unpin و حذف نما از UI انجام شد؛ هیچ `data-views-error`/`data-pin-error`/`data-list-error` ندید. cleanup فیزیکی فقط ردیف‌های fixture برچسب‌دار در `ui.UserGridView` و `ui.UserPinnedRecord` انجام شد؛ readback نهایی: `views_total=0`, `pins_total=0` و شمارش‌های business همچنان `15/5/1`.
- **بازبینی UI پس از migration روی URL مالک (5088):** پنجره با geometry ذخیره‌شدهٔ مالک (780×316) — «صفحهٔ ۱ از ۱ / ۱ تا ۵ از ۵ مورد»، فوتر داخل پنجره، `.mud-table-container` `clientWidth/scrollWidth=732/732`، ۵ ردیف، صفر خطای preference. شواهد: `post-migration-owner-list.png`, `post-migration-view-saved.png`, `post-migration-pin.png` در `scratch/header-filter-evidence/`؛ لاگ readback: `scratch/erp2-migration-readback.txt` و `scratch/erp2-ui-cleanup-readback.txt`.
- **وضعیت GitHub (blocker auth):** remote `origin` = `https://github.com/mrhamidifar/Erp.git`؛ `git fetch origin` و `git ls-remote` و `gh api repos/mrhamidifar/Erp` همه با «Repository not found / HTTP 404» پاسخ دادند. حساب احرازشدهٔ محیط `sanagitadmin` است و فقط `sanagitadmin/Erp` (private) را می‌بیند که مخزن دیگری است (main=`0106feb66e3a`، شاخه‌ها: WebOs/cypress-comte/feature/*/main؛ بدون `fix/qc-acceptance` و بدون تاریخچهٔ این پروژه؛ `pushed_at=2026-12-13`). طبق قید، remote/credential تغییر داده نشد و push به مخزن دیگر انجام نشد؛ همگام‌سازی GitHub تا تأمین دسترسی درست به `mrhamidifar/Erp` یا اعلام remote صحیح **blocked** است. commit محلی `780d851` (+ به‌روزرسانی همین سند) آمادهٔ push؛ `git status` تمیز؛ build 0/0 و تست‌ها **278 passed + 1 skipped**.
