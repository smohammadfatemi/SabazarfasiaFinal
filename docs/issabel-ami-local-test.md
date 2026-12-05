# اجرای آزمون امن Issabel از PowerShell ویندوز

این راهنما فقط برای اجرای محلی و آزمون صریح صفحه اتصال AMI است. اتصال به‌صورت پیش‌فرض غیرفعال می‌ماند؛ هیچ پورت عمومی باز نکنید و TLS را غیرفعال نکنید.

## پیش‌نیازها

- .NET SDK سازگار با پروژه (نسخه 10).
- مخزن در کامپیوتر محلی دریافت شده باشد.
- Issabel از شبکه مورد اعتماد قابل دسترس باشد و AMI روی TLS تنظیم شده باشد.
- یک حساب AMI محدود و مخصوص آزمون در Issabel ایجاد شده باشد. رمز حساب را در چت، Git، فایل تنظیمات یا تصویر صفحه قرار ندهید.

## تنظیم متغیرها در همان پنجره PowerShell

از ریشه مخزن اجرا کنید. مقادیر نمونه را با مقادیر واقعی محیط خود جایگزین کنید:

```powershell
$env:Issabel__Enabled = "true"
$env:Issabel__RequireTls = "true"
$env:Issabel__Host = "192.168.10.11"
$env:Issabel__Port = "5039"
$env:Issabel__Username = "crm-readonly"
$secureSecret = Read-Host "AMI secret" -AsSecureString
$bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secureSecret)
try {
    $env:Issabel__Secret = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr)
}
finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
    Remove-Variable secureSecret, bstr
}
```

پورت 5039 در این نمونه صرفاً نمونه است؛ فقط پورتی را وارد کنید که مدیر Issabel واقعاً برای AMI روی TLS پیکربندی و تأیید کرده است. از پورت AMI بدون TLS استفاده نکنید.

این متغیرها فقط به همین پنجره PowerShell و فرایندهایی که از آن اجرا می‌شوند منتقل می‌شوند. از `setx` برای ذخیره رمز در پروفایل کاربر استفاده نکنید.

## اجرا

از ریشه مخزن:

```powershell
dotnet run --project .\portal\SabaWorkPortal\SabaWorkPortal.csproj
```

سپس با حساب SuperAdmin وارد پورتال شوید و صفحه `/CRM/IssabelConnection` را باز کنید. دکمه «آزمون اتصال امن» را فقط یک بار برای آزمون انتخاب کنید.

این آزمون فقط TLS و ورود AMI را بررسی می‌کند؛ هنوز CDR خودکار، دریافت رویداد تماس، click-to-call یا انتقال فایل ضبط تماس پیاده‌سازی نشده است.

## پایان آزمون

پس از توقف برنامه با Ctrl+C، متغیرهای حساس را از همان نشست پاک کنید:

```powershell
Remove-Item Env:Issabel__Secret -ErrorAction SilentlyContinue
$env:Issabel__Enabled = "false"
```

اگر گواهی TLS معتبر نیست، گواهی/نام میزبان را در سمت Issabel اصلاح کنید. اعتبارسنجی گواهی را در برنامه دور نزنید.
