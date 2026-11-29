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


## خروجی‌های ویندوز

فرایند CI نسخه قابل حمل (Portable) و نصب‌کننده ویندوز (Setup) را جداگانه می‌سازد. نصب‌کننده با Inno Setup در مسیر Program Files نصب می‌شود، میانبر Start Menu ایجاد می‌کند، گزینه میانبر دسکتاپ دارد و حذف نرم‌افزار را از Windows Uninstall ثبت می‌کند.
