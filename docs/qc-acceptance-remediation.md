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
