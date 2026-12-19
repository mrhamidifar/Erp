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
