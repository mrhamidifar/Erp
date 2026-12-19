# کاتالوگ کوتاه اجزای مشترک UI و دستور ساخت صفحهٔ بعدی (ERP)

آخرین به‌روزرسانی: 2026-12-19 (پس از پاک‌سازی معماری — کامیت‌های مرحله ۰ تا ۵ روی `main`)

## کاتالوگ اجزا (مسئولیت / محل / مصرف‌کنندگان واقعی)

| جزء | مسئولیت | محل (namespace حفظ‌شده) | مصرف‌کنندگان واقعی |
|---|---|---|---|
| `ErpDataGrid<T>` | گرید سمت سرور، صفحه‌بندی فارسی (`ErpGridPager`)، فیلتر سرستون، نمای ذخیره‌شده، انتخاب چندردیفی، خروجی | `src/Erp.UI.Shared/Components/Grid/ErpDataGrid.razor` (`Erp.UI.Shared.Components`) | SalesOrderListWindow، SalesTrashWindow، Users/Roles/Sessions/Audit Security، CompositionSampleWindow |
| `ErpGridToolbar` | نوار ابزار مشترک: Excel/PDF/چاپ، ستون‌ها، نما، انتخاب گروهی، chip فیلتر | `Components/Grid/ErpGridToolbar.razor` | ErpDataGrid |
| `ErpGridSettingsPanels` | پنل «تنظیمات ذخیره‌شدهٔ جدول» و پنل ستون‌ها (نمایش/ترتیب) | `Components/Grid/ErpGridSettingsPanels.razor` | ErpDataGrid |
| `ErpColumnHeader` | هدر ستون با آیکن فیلتر نوع‌دار و کنترل مرتب‌سازی | `Components/Grid/ErpColumnHeader.razor` | ErpDataGrid (فیلترهای سرستون) |
| `ErpGridColumnKeys` + `ErpGridColumnInfo` | کلید پایدار ستون (مستقل از عنوان فارسی) و mapping سازگار نماهای قدیمی بدون تخصیص اشتباه | `Components/Grid/ErpGridColumnKeys.cs`, `ErpGridColumnInfo.cs` | ErpDataGrid، SalesOrderListWindow (`ColumnKeys`)، تست‌های GridView |
| `MudDataGridAdapter` | adapter کوچک مستند برای محدودیت‌های غیرعمومی MudDataGrid v9 (لیست ستون‌های رندرشده/Hide/Order)؛ تمام reflection فقط اینجا | `Components/Grid/MudDataGridAdapter.cs` | ErpDataGrid |
| `ErpGridExportRunner` | ساخت فایل Excel/PDF/ردیفی/گروهی از ستون‌های مؤثر و ردیف‌ها (بدون UI/دانلود) | `src/Erp.UI.Shared/Export/ErpGridExportRunner.cs` | ErpDataGrid |
| `ErpCrudPage` | پوستهٔ فرم: هدر/بدنه/فوتر، Busy، Dirty Guard، چاپ/PDF، Ctrl+S، اعلان از `IErpNotifier` | `Components/Forms/ErpCrudPage.razor` | SalesOrderWindow، SalesTrashWindow، **RolesWindow (Security)**، CompositionSampleWindow |
| `ErpWindowContent` | پوستهٔ پنجره: عنوان/کپشن/Reload/چاپ/PDF/Busy/فوتر | `Components/Forms/ErpWindowContent.razor` | ErpCrudPage و فرم‌های مستقیم |
| `ErpRowActionButtons` | ستون اقدامات استاندارد (ویرایش/کپی/حذف/تاریخچه/پین) با حالت Compact و `ExtraActions` | `Components/Feedback/ErpRowActionButtons.razor` | SalesOrderListWindow (Compact)، CompositionSampleWindow، **RolesWindow و UsersWindow (Security)** |
| `IErpNotifier` / `MudErpNotifier` | اعلان سراسری یکدست موفق/خطا/هشدار/اطلاع (Snackbar) | `Components/Feedback/ErpNotifier.cs` | ErpCrudPage (از جمله RolesWindow)؛ UsersWindow؛ ثبت در `App.Web/Program.cs` |
| `ErpTextField` / `ErpSelect<T>` / `ErpAutocomplete<T>` | ورودی‌های استاندارد RTL با roundtrip کامل Value/ValueChanged/Immediate/Error | `Components/Inputs/*.razor` | SalesOrderWindow، Security (Settings/Users/Roles/Nodes/RolePermissions/Audit)، CompositionSampleWindow |
| `ErpLookupPicker<T>` | انتخاب نوع‌آمیز عمومی «نام — کد» با جست‌وجوی کامل، ارقام فارسی، Clear/no-match و حذف ID کهنه؛ **بدون وابستگی به Sales** | `Components/Inputs/ErpLookupPicker.razor` | SalesOrderWindow، CompositionSampleWindow |
| `ErpDatePicker` | انتخاب تاریخ شمسی | `Components/Forms`/`src/Erp.UI.Shared/Forms/ErpDatePicker.razor` | SalesOrderWindow، AuditWindow، ErpDataGrid (فیلتر تاریخ) |
| `ErpFilterWire` / `ErpColumnFilter` | قرارداد نوع‌دار فیلتر ستون (field/operator/value) و state واحد قابل ذخیره/خروجی | `Components/Grid/ErpColumnFilter.cs` | SalesOrderListWindow، ErpDataGrid، ErpGridExport |
| `ErpTextNormalizer` | normalization عمومی ارقام فارسی/عربی و جداکننده‌های عددی | `src/Erp.Contracts/Formatting/ErpTextNormalizer.cs` | SalesApiRoutes، SalesNumber (wrapper سازگار)، ErpLookupPicker، SalesOrderListWindow، ErpCommandPalette |
| `ISalesApi` + `SalesApiRoutes` + `BffSalesApi` | قرارداد تایپ‌دار خواندن سفارش/لیست/facet/lookups و ساخت واحد URL/query | `src/Erp.Contracts/Sales/*`, `src/Erp.App.Web/Sales/BffSalesApi.cs` | SalesOrderWindow، SalesOrderListWindow، ErpCommandPalette |
| `ISecurityApi` + `SecurityApiRoutes` + `BffSecurityApi` | قرارداد تایپ‌دار ماژول Security (users/roles/nodes/permissions/settings/audit/sessions) | `src/Erp.Contracts/Security/ISecurityApi.cs`, `BffSecurityApi.cs` | همهٔ پنجره‌های Security |

### نمونهٔ composition اجرایی
- پنجرهٔ `composition-sample` در registry (`InMemoryWindowRegistry`) → `Desktop/Content/CompositionSampleWindow.razor`: ترکیب واقعی `ErpCrudPage` + `ErpTextField` + `ErpSelect` + `ErpLookupPicker` + `ErpDataGrid` + `ErpRowActionButtons` + `IErpNotifier`.
- نمونهٔ دوم واقعی (غیر نمایشی): `Sales/SalesOrderWindow.razor` (فرم ثبت سفارش) و `Security/RolesWindow.razor` (پوستهٔ مشترک ErpCrudPage + گرید + ErpRowActionButtons + اعلان از طریق ErpCrudPage/IErpNotifier).

## دستور ساخت صفحهٔ بعدی (چک‌لیست اجرایی)
1. **قرارداد تایپ‌دار:** endpoint موجود یا جدید را ابتدا در `Erp.Contracts` با DTO و متد تایپ‌دار تعریف کن؛ URL/query فقط در `*ApiRoutes`/adapter (`Bff*Api`). اگر endpoint جدید یا تغییر معنای wire لازم است، قبل از پیاده‌سازی به معمار گزارش بده.
2. **قواعد کسب‌وکار:** فقط در Domain/Application (مرجع واحد)؛ UI و ورودی‌های آیندهٔ Excel/chat همان عملیات Application را صدا می‌زنند. Snapshot/soft-delete/audit/RBAC/شماره‌سازی موجود را تکرار یا بازنویسی نکن.
3. **Query state واحد:** فیلترها/سورت/صفحه/نمای انتخاب‌شده را در یک state canonical (مثل `ErpFilterWire`) نگه دار؛ Export و Saved View از همان state استفاده کنند؛ صفحه با تغییر فیلتر به 1 برگردد و پس از حذف ردیف آخر clamp شود.
4. **UI مشترک:** از کاتالوگ بالا استفاده کن؛ فرم با `ErpCrudPage`/`ErpWindowContent`، ورودی با `ErpTextField`/`ErpSelect`/`ErpLookupPicker`، جدول با `ErpDataGrid` (+ `ColumnKeys` پایدار برای ستون‌های template). UI عمومی در `Erp.UI.Shared` و قواعد فروش در `Sales` بماند.
5. **Permission:** کلید `Module.Page.Action` در registry `WindowDescriptor.PermissionKey` و `Can("action")` در صفحه؛ دکمه‌های نوشتن با نبود grant رندر نشوند؛ پنجره در `PermissionWindowRegistry` فیلتر شود؛ تست نبود دسترسی.
6. **Loading/Error/Empty/Retry:** Busy مشترک، خطای inline قابل‌فهم فارسی، Empty state استاندارد گرید، خطای مستقل قابلیت‌های اختیاری (نما/پین) با Retry و بدون شکستن گرید؛ خروجی ناقص نباید فایل بسازد.
7. **Validation و Dirty Guard:** اعتبارسنجی سمت سرور (Application) + نمایش `Error/ErrorText` در فیلد؛ `IsDirty` در ErpCrudPage برای جلوگیری از خروج بدون ذخیره؛ ثبت دوباره (double submit) با `busy` قفل شود.
8. **تست و gate:** تست واحد/کامپوننت برای mapping/state/cancellation/query serialization و رفتارهای استخراج‌شده؛ `dotnet build Erp.sln` 0/0؛ `dotnet test Erp.sln --no-build`؛ `node tests/bff-idle.test.mjs` و `node tests/shell-gridnav.test.mjs`؛ بررسی EF pending-model-changes برای هر سه DbContext؛ در پایان اسکن secret و `git diff --check` پیش از commit روی `main` (بدون شاخهٔ جدید — AGENTS §3.5.1).
