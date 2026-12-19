# CURRENT STATE — ERP

آخرین به‌روزرسانی: 2026-12-19

## Git
- Branch: fix/qc-acceptance (base: main@bc4fe46)
- HEAD: شامل رفع QC01..QC07 و بازآزمون روی شاخه fix/qc-acceptance (جزئیات و هش‌ها در docs/qc-acceptance-remediation.md)
- Worktree: پاک (بدون تغییر commit‌نشده)
- Merge: انجام نشده | Push: انجام نشده (نیاز credential مالک)

## Build / Test (آخرین تأیید)
- Build: 0 خطا / 0 هشدار
- Test: 243 پاس / 0 شکست / 1 skip (تست SQL ایزوله)
  - Application 18, Domain 23, App.Web 22, Infrastructure 25 (+1 skip), UI.Shared 121, Api 34

## وضعیت تأییدشده ماژول‌ها
- Security: کامل (ERP-042..052)، merge‌شده روی main (70272bd)، فعلاً با flag غیرفعال (Security:Enabled=false). کد حذف نشده.
- Sales: فرم ثبت سفارش مشتری کامل (ERP-056 تا 070): گروه در هدر، شماره‌ساز ۹/۱۱ رقمی، واحد خودکار از راهکاران، لیست با فیلتر/سورت/پیجینگ، CRUD کامل.
- UI Shared (ERP-073/074): کامپوننت‌های مشترک (ErpDataGrid، ErpCrudPage، ErpWindowContent، ErpRowActionButtons، ...)، استاندارد UX/Design System، خروجی Excel/PDF/چاپ، کلیک راست گرید، انتخاب گروهی، نمای ذخیره‌شده، جستجوی سراسری، پالت فرمان، میان‌برها، سبد بازیافت، نوتیفیکیشن سراسری.

## Taskهای تکمیل‌شده (روی feature/ui-components)
- ERP-060..070 (Sales) — commitها: 27d3845 … 952cdcf
- ERP-071 (Orchestrator v2.0 / AGENTS.md / CURRENT_STATE) — 8446c27
- ERP-073 (کامپوننت‌های مشترک)
- ERP-074 (استاندارد Design System/UX؛ زیرکارها: ERP-074-6..15 از جمله ERP-074-12 fix context menu — 6947ec4، ERP-074-13 selection/bulk، ERP-074-14 recycle bin، ERP-074-15 palette/snackbar/tooltips)
- رفع QC تحویل‌گیری ERP-074 (QC01..QC08) روی fix/qc-acceptance — گزارش: docs/qc-acceptance-remediation.md

## Taskهای منسوخ / معوق
- ERP-072: منسوخ — فقط روی شاخهٔ bench-kimi است و به این شاخه/main منتقل نمی‌شود.
- ERP-075 (Autosave پیش‌نویس فرم‌های طولانی): معوق — در این مرحله پیاده‌سازی نمی‌شود.

## Taskهای مسدود
- push به GitHub: نیاز credential مالک (Repository not found).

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
- Migrationها روی Erp2 اعمال‌شده (Security: InitialSecurity+ERP052؛ Sales: InitialSales+Snapshots+HeaderGroupAndYearNumbering)

## قدم بعدی (پیشنهادی)
- Push main به GitHub (نیاز credential مالک)؛ سپس ERP-075 (Autosave) و بازگرداندن انحرافات موقت قبل از فعال‌سازی امنیت.
