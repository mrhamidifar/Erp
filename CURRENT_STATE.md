# CURRENT STATE — ERP

آخرین به‌روزرسانی: 2026-12-19 (پایان بستهٔ ERP-074، merge به main، اجرای migration ui و policy کار مستقیم روی main)

## Git
- **Branch policy (مالک، 2026-12-19): کار مستقیم روی `main` مجاز و پیش‌فرض است؛ ساخت هیچ شاخهٔ جدید محلی/remote ممنوع (no new branches).** جزئیات در `AGENTS.md` بخش 3.5.1.
- Current Branch: `main`
- HEAD: merge commit `bf5d6c51573a05f461f29441b45cb4cc17b67b5d` — پیام `feat(qc): merge acceptance remediation (ERP-074)`؛ والدها: `bc4fe46acc1d40f7793cb8704c590ec3a1db11f7` (main) + `83705fef8d23649c438517253eb8583ec5e19a78` (fix/qc-acceptance)؛ سپس commit مستندات policy همین فایل‌ها روی `main`.
- شاخهٔ `fix/qc-acceptance`: remote = `83705fef8d23649c438517253eb8583ec5e19a78`، محلی هنوز موجود (حذف فقط پس از موفقیت push main طبق دستور مالک).
- Worktree: پاک (بدون تغییر commit‌نشده)
- Merge: انجام‌شده روی main لوکال | Push main: BLOCKED (403 — توکن fine-grained حساب sanagitadmin فاقد Contents: Read and write است؛ remote main هنوز `a1d554ccaf9b960444b98e843ba6cd4e60755f72`).

## Build / Test (آخرین تأیید — بعد از merge `bf5d6c5`)
- Build: 0 خطا / 0 هشدار (`dotnet build Erp.sln`)
- Test: 278 پاس / 0 شکست / 1 skip (تست SQL opt-in): Application 28, Domain 23, App.Web 22, Infrastructure 27 (+1 skip), UI.Shared 144, Api 34
- JS tests: `node tests/bff-idle.test.mjs` PASS؛ `node tests/shell-gridnav.test.mjs` PASS
- Secret scan خروجی public: صفر تطابق مقادیر حساس واقعی config؛ فقط placeholder/identifierهای کد (گزارش در scratch، بدون مقدار).

## وضعیت تأییدشده ماژول‌ها
- Security: کامل (ERP-042..052)، merge‌شده روی main (70272bd)، فعلاً با flag غیرفعال (Security:Enabled=false). کد حذف نشده.
- Sales: فرم ثبت سفارش مشتری کامل (ERP-056 تا 070): گروه در هدر، شماره‌ساز ۹/۱۱ رقمی، واحد خودکار از راهکاران، لیست با فیلتر/سورت/پیجینگ، CRUD کامل.
- UI Shared (ERP-073/074): کامپوننت‌های مشترک (ErpDataGrid، ErpCrudPage، ErpWindowContent، ErpRowActionButtons، ...)، استاندارد UX/Design System، خروجی Excel/PDF/چاپ، کلیک راست گرید، انتخاب گروهی، نمای ذخیره‌شده، جستجوی سراسری، پالت فرمان، میان‌برها، سبد بازیافت، نوتیفیکیشن سراسری.

## Taskهای تکمیل‌شده (روی feature/ui-components)
- ERP-060..070 (Sales) — commitها: 27d3845 … 952cdcf
- ERP-071 (Orchestrator v2.0 / AGENTS.md / CURRENT_STATE) — 8446c27
- ERP-073 (کامپوننت‌های مشترک)
- ERP-074 (استاندارد Design System/UX؛ زیرکارها: ERP-074-6..15 از جمله ERP-074-12 fix context menu — 6947ec4، ERP-074-13 selection/bulk، ERP-074-14 recycle bin، ERP-074-15 palette/snackbar/tooltips)
- رفع QC تحویل‌گیری ERP-074 (QC01..QC09) روی fix/qc-acceptance — گزارش: docs/qc-acceptance-remediation.md
- چک‌پوینت ۲: QC02 ترتیب ستون ذخیره‌شده (`0126d36`) + خروجی Excel/PDF مطابق نمای اعمال‌شده/ستون مخفی/بدون checkbox-actions (`bee7615`) با regression واقعی XLSX و PDF؛ بازآزمون مرورگری QC01/03/04/05/06/07 و فیلتر نمونه؛ ماتریس ۱۳ پنجره ثبت شد. UI امنیت (۷ پنجره + login/cookie/session) blocked: نیاز به ورود واقعی مالک/vault با Security:Enabled=true (vault ورودی localhost:5188/5195/5088/5091 ندارد؛ admin ایزوله MustChangePassword=1).
- چک‌پوینت ۳: بازیابی سطل زباله با fixture خودم (شماره/آیتم‌ها/لیست/اعلان) و cleanup readback؛ ماتریس پوسته (light/dark، ۵ پنجره، ۸ جهت resize، snap چپ/راست/بالا=Maximized، min/max/restore/close، Ctrl+K/S/F، F2، Tab/arrows، refresh/deeplink، موبایل 390×844) با شواهد؛ دو باگ واقعی کشف و رفع شد: clamp اشتباه resize لبهٔ چپ/بالا (`b6bfc4e`) و گیر کردن پیمایش کیبورد در thead که F2 را غیرقابل‌استفاده می‌کرد (`0eda376` + تست JS `504d8bf`). bulk status فقط تحلیل+پیشنهاد (transition مصوب وجود ندارد: تنها وضعیت `registered/ثبت شده`). UI امنیت همچنان blocked (بدون ورود امن مالک/vault).

## Taskهای منسوخ / معوق
- ERP-072: منسوخ — فقط روی شاخهٔ bench-kimi است و به این شاخه/main منتقل نمی‌شود.
- ERP-075 (Autosave پیش‌نویس فرم‌های طولانی): معوق — در این مرحله پیاده‌سازی نمی‌شود.

## Taskهای مسدود
- push به GitHub: `main` لوکال `bf5d6c5` آماده است، اما `git push origin main` با 403 `Permission to mrhamidifar/Erp.git denied to sanagitadmin` رد می‌شود؛ نیاز به توکن دارای Contents: Read and write یا push توسط مالک. (fetch/ls-remote روی مخزن public کار می‌کند؛ remote main=a1d554c).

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
- پس از تأمین write access (توکن با Contents: Read and write برای sanagitadmin یا push مالک): `git push origin main`؛ سپس تأیید `ls-remote refs/heads/main == main` و upstream 0/0؛ سپس حذف `fix/qc-acceptance` (محلی با `-d` و remote با `push --delete`) و readback نبود آن — فقط طبق دستور مالک و پس از تایید sync.
- پس از sync موفق: ادامهٔ کار مستقیماً روی `main` با رعایت policy بخش 3.5.1 `AGENTS.md` (بدون شاخهٔ جدید).
- باقی‌مانده‌های معلق: ورود امن مالک/vault برای UI امنیت، تصمیم کاتالوگ وضعیت/transition bulk status، و موارد معوق ERP-075 (Autosave)، event-log کامل، AI/proforma.
