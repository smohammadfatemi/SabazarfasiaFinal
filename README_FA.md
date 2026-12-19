# SABA ZARF ASIA Backup Utility

**سازنده: Sayed Mohammad Fatemi**

این پروژه برنامه بکاپ ویندوزی C# WinForms است. ساخت EXE روی GitHub Actions و Windows Runner انجام می‌شود.

## ویژگی‌ها
- راهنمای تنظیم اولیه برای انتخاب پوشه Tadbir، SQL و مقصد.
- ذخیره تنظیمات در `%AppData%\SabaZarfAsiaBackup\settings.json`.
- اجرای خودکار بکاپ هنگام باز شدن برنامه (قابل خاموش کردن از تنظیمات).
- کپی جدیدترین فایل هر پوشه مبدأ به پوشه مقصد مربوط.
- بکاپ‌های قبلی حذف نمی‌شوند. اگر نام مقصد تکراری باشد، ابتدا Hash مقایسه می‌شود؛ در صورت تفاوت، نام timestamp می‌گیرد.
- بررسی صحت کپی با اندازه فایل.
- ثبت گزارش در `%AppData%\SabaZarfAsiaBackup\backup-log.txt`.

> **محدودیت نسخه اولیه:** پیشرفت در رابط به‌صورت حالت فعالیت (Marquee) است، نه درصد دقیق انتقال. نسخه فعلی فقط جدیدترین فایل در هر پوشه را کپی می‌کند، نه کل محتویات یا زیرپوشه‌ها. قفل بودن فایل یا دسترسی‌نداشتن به مسیر در گزارش ثبت می‌شود و ممکن است اجرای همان منبع را متوقف کند. برنامه در این محیط Linux کامپایل/اجرا نشده؛ خروجی EXE باید از Workflow ویندوزی ساخته شود و روی Windows آزمایش شود.

## ساخت EXE رایگان با GitHub Actions
1. در GitHub یک repository جدید بسازید.
2. فایل‌های این پوشه را در repository آپلود کنید (از جمله `.github/workflows/build-windows.yml`).
3. در شاخه `main`، Workflow به‌طور خودکار شروع می‌شود؛ یا از تب **Actions**، workflow را انتخاب و **Run workflow** بزنید.
4. پس از اتمام، در صفحه اجرای workflow بخش **Artifacts**، فایل `SabaZarfAsiaBackup-Windows-x64` را دانلود کنید.
5. ZIP را استخراج کنید و `SabaZarfAsiaBackup.exe` را اجرا کنید.

## ساخت محلی در Windows (در صورت نصب .NET 8 SDK)
از داخل پوشه پروژه اجرا کنید:
```powershell
dotnet publish .\SabaZarfAsiaBackup.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```
EXE در `publish` قرار می‌گیرد.

## Tax calculation behavior
- Period tax paid supplied explicitly is used as entered and reported as `manual`.
- If tax paid is omitted, the project tax rate is used: project NPV tax = `max(0, revenue - variable operating cost - fixed operating cost - depreciation) * tax rate`; equity cash tax = `max(0, EBIT - interest) * tax rate` when interest is explicitly available. Depreciation must be explicit for automatic operating tax; interest is additionally required for the equity-tax calculation. Unknown values are never silently treated as zero.
- The calculation trace is returned per period with operating and equity taxable income, rate, both tax amounts and method.
- This is a transparent baseline tax model, not a jurisdiction-specific tax engine: loss carryforwards, tax depreciation rules, tax credits, deferred tax, non-deductible interest and VAT are not yet modeled. Validate the applicable tax policy before using outputs for a real investment decision.
