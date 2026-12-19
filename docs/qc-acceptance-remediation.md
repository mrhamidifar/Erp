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
