# راه‌اندازی امن صفحه تنظیم یک‌باره گذرواژه مدیر

این راهنما برای انتشار صفحه `/Account/AdminPasswordSetup` در IIS روی سرور Portal است.
این عملیات گذرواژه را فقط از طریق ASP.NET Identity تغییر می‌دهد؛ جدول `AspNetUsers` و ستون `PasswordHash` را مستقیم ویرایش نکنید.

## ۱. ساخت و ثبت کلید یک‌بارمصرف روی سرور

PowerShell را با دسترسی Administrator باز کنید و اجرا کنید:

```powershell
$key = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
[Environment]::SetEnvironmentVariable('Bootstrap__PasswordResetKey', $key, 'Machine')
Write-Host 'کلید یک‌بارمصرف (آن را فقط در اختیار مدیر مجاز نگه دارید):'
Write-Host $key
```

کلید نمایش‌داده‌شده را موقتاً در محل امن نگه دارید تا فرم را تکمیل کنید. آن را در Git، فایل تنظیمات عمومی، تیکت، ایمیل یا گفت‌وگو قرار ندهید. مقدار باید حداقل ۴۰ بایت UTF-8 باشد؛ خروجی این دستور ۶۴ نویسه Base64 است.

## ۲. انتشار نسخه دارای صفحه

از شاخه `feature/manual-admin-password-setup` یک Release مستقل با `dotnet publish -c Release` بسازید. پیش از تغییر IIS این موارد را کنترل کنید:

- فایل `Pages\Account\AdminPasswordSetup.cshtml` در خروجی Publish وجود داشته باشد.
- فایل `Pages\Account\AdminPasswordSetup.cshtml.cs` در خروجی Publish وجود داشته باشد.
- فایل `SabaWorkPortal.dll` و `web.config` وجود داشته باشند.
- نسخه فعلی سایت و تنظیمات آن در مسیر پشتیبان مستقل نگهداری شوند.

تا پیش از تأیید این موارد، مسیر فیزیکی IIS را تغییر ندهید.

## ۳. بارگذاری تنظیمات و فعال‌سازی

پس از قرارگرفتن خروجی تأییدشده در مسیر Release جدید، App Pool را بازیابی کنید تا متغیر محیطی جدید به پردازش برنامه برسد:

```powershell
Import-Module WebAdministration
Restart-WebAppPool -Name 'SabaWorkPortal'
```

صفحه را از آدرس داخلی سایت باز کنید:

`http://192.168.10.10:8080/Account/AdminPasswordSetup`

در صورت نمایش پیام «قابلیت تنظیم دستی در سرور فعال نشده است»، پردازش برنامه متغیر محیطی را دریافت نکرده است؛ مقدار کلید را چاپ یا در لاگ ثبت نکنید.

## ۴. تکمیل و بستن راه‌اندازی

- کلید یک‌بارمصرف را در فرم وارد کنید.
- گذرواژه جدید را دوبار وارد کنید؛ سیاست Identity حداقل ۱۰ نویسه، عدد، حرف بزرگ، حرف کوچک و نویسه غیرحرفی می‌خواهد.
- پس از موفقیت، برنامه با Identity گذرواژه را بازنشانی و Claim تکمیل عملیات را ثبت می‌کند.
- صفحه پس از تکمیل، برای استفاده مجدد بسته می‌شود.
- کلید محیطی را بلافاصله پس از موفقیت حذف کنید و App Pool را دوباره راه‌اندازی کنید:

```powershell
[Environment]::SetEnvironmentVariable('Bootstrap__PasswordResetKey', $null, 'Machine')
Restart-WebAppPool -Name 'SabaWorkPortal'
```

## ۵. آزمون نهایی

- ورود به `/Account/Login` با حساب مدیر اصلی و گذرواژه جدید را بررسی کنید.
- نقش `SuperAdmin` و دسترسی مدیریتی را بررسی کنید.
- صفحه راه‌اندازی را دوباره باز کنید؛ نباید اجازه تغییر مجدد بدهد.
- هیچ کلید یا گذرواژه‌ای را در خروجی CI، تاریخچه PowerShell یا گزارش استقرار ثبت نکنید.
