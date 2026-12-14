# راه‌اندازی امن صفحه تنظیم یک‌باره گذرواژه مدیر

این راهنما برای انتشار صفحه `/Account/AdminPasswordSetup` در IIS روی سرور Portal است.
این عملیات گذرواژه را فقط از طریق ASP.NET Identity تغییر می‌دهد؛ جدول `AspNetUsers` و ستون `PasswordHash` را مستقیم ویرایش نکنید.

## پیش‌شرط امنیتی: HTTPS

**تا وقتی HTTPS معتبر روی سایت فعال و آزمایش نشده، این قابلیت را منتشر یا استفاده نکنید.**
در بررسی سرور Portal در ۷ دسامبر ۲۰۲۶ فقط Binding از نوع HTTP روی `192.168.10.10:8080` مشاهده شد و هیچ HTTPS binding ثبت‌شده‌ای برای سایت وجود نداشت. صفحه نیز درخواست‌های غیر HTTPS را رد می‌کند.
ابتدا برای نام میزبان مورد استفاده، گواهی TLS معتبر نصب و HTTPS binding در IIS ایجاد کنید؛ سپس زنجیره گواهی و دسترسی واقعی با مرورگر را آزمایش کنید. آدرس HTTP داخلی برای واردکردن کلید یا گذرواژه مجاز نیست.

## ۱. ساخت کلید یک‌بارمصرف

در PowerShell (سازگار با Windows PowerShell 5.1 و PowerShell 7) اجرا کنید. کلید در خروجی چاپ نمی‌شود:

```powershell
$bytes = New-Object byte[] 48
$rng = [Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$rng.Dispose()
$key = [Convert]::ToBase64String($bytes)
Set-Clipboard -Value $key
```

کلید ۴۸ بایتی Base64 در Clipboard قرار می‌گیرد. آن را فقط در فیلد تنظیمات اختصاصی App Pool وارد کنید؛ در Git، appsettings، تیکت، ایمیل، transcript یا خط فرمان قرار ندهید.

## ۲. ذخیره کلید فقط در App Pool اختصاصی

در IIS Manager:
1. به **Application Pools** بروید و `SabaWorkPortal` را انتخاب کنید.
2. در **Configuration Editor** بخش `system.applicationHost/applicationPools` را باز کنید.
3. مجموعه `environmentVariables` مربوط به همان App Pool را باز کنید و یک ورودی با نام `Bootstrap__PasswordResetKey` و مقدار کلید ایجاد کنید.
4. مقدار را در App Poolهای دیگر یا در سطح Machine تعریف نکنید.
5. دسترسی خواندن فایل `%windir%\System32\inetsrv\config\applicationHost.config` را به مدیران مجاز و هویت‌های سیستمی لازم محدود کنید؛ این فایل شامل تنظیمات حساس App Pool خواهد شد.
6. App Pool اختصاصی `SabaWorkPortal` را Recycle کنید.

اگر IIS شما امکان تنظیم environment variable در سطح App Pool را ندارد، متوقف شوید و از Secret Store سازمانی استفاده کنید؛ متغیر Machine را جایگزین نکنید.

## ۳. انتشار نسخه

از شاخه `fix/admin-password-setup-security` پس از تأیید PR، یک Release مستقل با `dotnet publish -c Release` بسازید. پیش از تغییر IIS کنترل کنید:
- فایل `SabaWorkPortal.dll` و `web.config` در خروجی Publish وجود داشته باشند.
- Razor Page کامپایل‌شده پس از استقرار با درخواست HTTPS به `/Account/AdminPasswordSetup` پاسخ دهد؛ فایل‌های منبع `.cshtml` لزوماً در خروجی Publish کپی نمی‌شوند.
- نسخه فعلی سایت و تنظیمات آن در مسیر پشتیبان مستقل نگهداری شوند و مسیر بازگشت آزمایش شده باشد.

تا پیش از تأیید HTTPS، پشتیبان و health checks، مسیر فیزیکی IIS را تغییر ندهید.

## ۴. تکمیل و بستن راه‌اندازی

- فقط از آدرس HTTPS با گواهی معتبر استفاده کنید.
- کلید یک‌بارمصرف را در فرم وارد کنید.
- گذرواژه جدید را دوبار وارد کنید؛ سیاست Identity حداقل ۱۰ نویسه، عدد، حرف بزرگ، حرف کوچک و نویسه غیرحرفی می‌خواهد.
- تغییر گذرواژه و Claim تکمیل عملیات در یک تراکنش پایگاه داده انجام می‌شوند؛ در صورت شکست هر مرحله، هر دو تغییر Rollback می‌شوند.
- پس از موفقیت، کلید را از مجموعه environmentVariables همان App Pool حذف و App Pool را Recycle کنید.
- دسترسی به فایل تنظیمات IIS را مطابق سیاست امنیتی سازمان نگه دارید.

## ۵. آزمون نهایی

- ورود به `/Account/Login` با حساب مدیر اصلی و گذرواژه جدید را آزمایش کنید.
- نقش `SuperAdmin` و دسترسی مدیریتی را بررسی کنید.
- صفحه راه‌اندازی را دوباره باز کنید؛ نباید اجازه تغییر مجدد بدهد.
- مطمئن شوید کلید از App Pool حذف شده و در خروجی CI، تاریخچه PowerShell یا گزارش استقرار ثبت نشده است.
