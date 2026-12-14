# CURRENT STATE — ERP

آخرین به‌روزرسانی: 2026-12-21

## Git
- Branch: feature/sales
- HEAD: 952cdcf (fix(sales): read rahkaran customerId and name fields — ERP-070)
- Worktree: پاک (بدون تغییر commit‌نشده)
- Merge به main: انجام‌نشده | Push: انجام‌نشده (credential مالک لازم)

## Build / Test (آخرین تأیید معمار)
- Build: 0 خطا / 0 هشدار
- Test: 172 پاس / 0 شکست / 1 skip (تست SQL ایزوله)
  - Application 18, Domain 23, App.Web 22, Infrastructure 22, UI.Shared 57, Api 30

## وضعیت تأییدشده ماژول‌ها
- Security: کامل، merge‌شده روی main (70272bd)، فعلاً با flag غیرفعال (Security:Enabled=false). کد حذف نشده.
- Sales: فرم ثبت سفارش مشتری کامل (ERP-056 تا 070): گروه در هدر، شماره‌ساز ۹/۱۱ رقمی، واحد خودکار از راهکاران، لیست با فیلتر/سورت/پیجینگ، CRUD کامل.

## Taskهای فعال
- ERP-070: تکمیل‌شده (commit 952cdcf؛ باگ contract مشتریان رفع و زنده تأیید شد — gateway 200 با ۴۸۸ مشتری).

## Taskهای تکمیل‌شده (روی feature/sales)
ERP-060, 061, 062, 063, 064, 065, 066(a/b), 067, 068, 069, 070 — commitها: 27d3845 … 952cdcf.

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
- Merge feature/sales به main (نیاز تأیید مالک) + سپس push (نیاز credential مالک).
