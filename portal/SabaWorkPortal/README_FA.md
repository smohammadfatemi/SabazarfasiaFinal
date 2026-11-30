# راهنمای نصب و بهره‌برداری پورتال کاری صبا ظرف آسیا

این راهنما برای نسخه فعلی ASP.NET Core 10 LTS و SQL Server است. قبل از نصب عملیاتی، ابتدا در محیط آزمایشی اجرا شود.

## پیش‌نیازها

- چارچوب اجرا و ابزار ساخت پروژه: **.NET 10 LTS**؛ نسخه .NET 8 از ۱۰ نوامبر ۲۰۲۶ از پشتیبانی خارج شده و برای استقرار جدید استفاده نشود.
- نسخه SDK در CI برابر `10.0.x` و بسته‌های EF Core برابر `10.0.15` تنظیم شده‌اند.
- .NET 10 Hosting Bundle روی سرور IIS (در صورت استقرار با IIS)
- SQL Server پشتیبانی‌شده و دسترسی ایجاد/مدیریت دیتابیس
- گواهی TLS معتبر و نام دامنه داخلی/عمومی
- دسترسی نوشتن محدودشده برنامه به پوشه‌های داده خصوصی موردنیاز

## ایجاد دیتابیس خالی

1. در SQL Server یک دیتابیس خالی با نام دلخواه، مثلاً `SabaWorkPortal` بسازید.
2. از شاخه انتشار، اسکریپت `Database/InitialPortal.sql` را دریافت کنید.
3. قبل از اجرا، مطمئن شوید دیتابیس مقصد خالی است و دیتابیس موجود حاوی جدول‌های پورتال نیست.
4. اسکریپت را با SSMS روی همان دیتابیس خالی اجرا کنید. این اسکریپت از Migration ثبت‌شده EF Core تولید شده و جدول‌های Identity و ماژول‌های فعلی را می‌سازد.
5. پس از اجرا، وجود جدول `__EFMigrationsHistory` و رکورد `20261130084651_InitialPortal` را کنترل کنید.

روش جایگزین برای محیط توسعه که ابزار EF Core 10.0.15 نصب است:
```powershell
dotnet tool install --global dotnet-ef --version 10.0.15
dotnet ef database update --project portal/SabaWorkPortal/SabaWorkPortal.csproj --startup-project portal/SabaWorkPortal/SabaWorkPortal.csproj
```

**مهم:** اسکریپت `InitialPortal.sql` برای دیتابیس خالی است. آن را روی دیتابیسی که قبلاً جدول‌های پورتال را دارد اجرا نکنید؛ برای ارتقای دیتابیس قدیمی ابتدا باید ساختار و داده‌های موجود بررسی و Migration ارتقا به‌صورت جداگانه طراحی شود. اجرای مجدد اسکریپت فقط برای دیتابیسی که تاریخچه Migration آن درست ثبت شده است، idempotent است.

## کنترل پس از نصب دیتابیس

پس از اجرای موفق اسکریپت، در همان دیتابیس این بررسی‌ها را انجام دهید:

```sql
SELECT MigrationId, ProductVersion
FROM dbo.__EFMigrationsHistory
ORDER BY MigrationId;

SELECT name
FROM sys.tables
WHERE name IN
(
    N'AspNetUsers', N'AspNetRoles', N'Companies',
    N'CompanyMemberships', N'ServiceRequests', N'Projects',
    N'ProjectMembers', N'ProjectTasks', N'DirectMessages',
    N'MessageAttachments', N'Notifications', N'ActivityLogs'
)
ORDER BY name;

DBCC CHECKCONSTRAINTS WITH ALL_CONSTRAINTS;
```

باید Migration با شناسه `20261130084651_InitialPortal` ثبت شده باشد، جدول‌های فهرست‌شده وجود داشته باشند و دستور کنترل قیود خطایی گزارش نکند. این کنترل‌ها جایگزین آزمون اتصال برنامه و گردش‌های واقعی نیستند.

## اسکریپت‌های SQL قدیمی

Migration اولیه فعلی شامل جدول‌های پروژه، اعضای پروژه، وظایف، پیام‌ها، پیوست‌ها، اعلان‌ها، تاریخچه فعالیت و ستون عکس پروفایل است. بنابراین برای نصب تازه **اسکریپت‌های قدیمی** زیر را جداگانه اجرا نکنید؛ آن‌ها پیش از یکپارچه‌شدن شِما با Migration تولید شده‌اند و نام‌گذاری جدول‌هایشان با مدل فعلی متفاوت است:
- `Database/20261130_ProjectMembers.sql`
- `Database/20261130_ActivityHistory.sql`
- `Database/20261130_InternalMessaging.sql`
- `Database/20261130_ProfileNotifications.sql`

این فایل‌ها صرفاً برای بررسی سناریوهای قدیمی نگه داشته شده‌اند و مسیر نصب نسخه فعلی نیستند. برای دیتابیس قدیمی/دارای داده، قبل از هر تغییری از نسخه پشتیبان استفاده و طرح ارتقا را جداگانه بررسی کنید.

## تنظیمات محیطی

مقادیر حساس را در مخزن قرار ندهید. از Environment Variables یا Secret Store استفاده کنید. نمونه نام تنظیمات:

```text
ConnectionStrings__Portal
PublicBaseUrl
Bootstrap__EnableSuperAdmin
Bootstrap__SuperAdminEmail
ActiveDirectory__Enabled
ActiveDirectory__Server
ActiveDirectory__Port
ActiveDirectory__BaseDn
ActiveDirectory__UserPrincipalSuffix
```

- `ConnectionStrings__Portal`: رشته اتصال SQL Server سازمان. در محیط عملیاتی گواهی SQL Server را معتبر نصب کنید و از `TrustServerCertificate=True` استفاده نکنید، مگر در محیط آزمایشی کنترل‌شده.
- `PublicBaseUrl`: مبدأ عمومی معتبر HTTPS برای پیوندهای بازیابی گذرواژه؛ برای نمونه `https://office.example.com`.
- `Bootstrap__EnableSuperAdmin`: به‌صورت پیش‌فرض خاموش بماند. فقط پس از ایجاد حساب موردنظر و تأیید ایمیل آن، با تنظیم `Bootstrap__SuperAdminEmail` برای راه‌اندازی اولیه فعال شود و سپس خاموش گردد.
- Active Directory اختیاری است و پیش‌فرض خاموش می‌ماند. در صورت استفاده، فقط LDAPS و حساب سرویس کم‌دسترسی مجاز است.

## پیامک و بازیابی گذرواژه

در نسخه فعلی `LoggingSmsSender` فقط ثبت لاگ انجام می‌دهد و پیامک واقعی ارسال نمی‌کند. پیش از فعال‌سازی بازیابی پیامکی، سرویس‌دهنده پیامک سازمان، API و اعتبارنامه امن باید به پیاده‌سازی واقعی متصل و با شماره آزمایشی آزموده شوند. هیچ OTP واقعی را در لاگ تولیدی ثبت نکنید.

## Backup و Restore

قبل از هر Migration یا تغییر ساختار:
1. از دیتابیس نسخه کامل پشتیبان تهیه کنید.
2. فایل Backup را در مسیر امن خارج از سرور برنامه نگه دارید.
3. روی دیتابیس آزمایشی جداگانه Restore انجام دهید.
4. پس از Restore، ورود، عضویت شرکت، ثبت درخواست، پروژه، پیام‌ها و فایل‌های پیوست را بررسی کنید.
5. تاریخ، اندازه فایل، نتیجه Restore و زمان بازیابی را ثبت کنید.

نمونه T-SQL برای پشتیبان‌گیری (مسیر باید روی سرور SQL قابل دسترس و مجاز باشد):
```sql
BACKUP DATABASE [SabaWorkPortal]
TO DISK = N'D:\SqlBackups\SabaWorkPortal_full.bak'
WITH INIT, CHECKSUM, COMPRESSION, STATS = 10;
RESTORE VERIFYONLY
FROM DISK = N'D:\SqlBackups\SabaWorkPortal_full.bak'
WITH CHECKSUM;
```

برای آزمون بازیابی واقعی، فایل را به یک دیتابیس آزمایشی با نام دیگر Restore کنید؛ `RESTORE VERIFYONLY` به‌تنهایی جایگزین Restore آزمایشی نیست. مسیر فایل و دسترسی حساب سرویس SQL Server باید با محیط واقعی تطبیق داده شود.

## استقرار IIS

1. بسته انتشار ویندوز را از GitHub Actions با اجرای دستی Workflow با نام `Build Windows IIS deployment package` بسازید. پس از موفقیت Workflow، فایل `SabaWorkPortal-win-x64.zip` را از بخش Artifacts همان اجرا دریافت و روی سرور استخراج کنید. این بسته framework-dependent است و به .NET 10 Hosting Bundle نیاز دارد.
2. **.NET 10 Hosting Bundle** (نسخه متناسب با معماری x64) را نصب و سپس سرور IIS را راه‌اندازی مجدد کنید. Application Pool اختصاصی با هویت کم‌دسترسی بسازید؛ برای برنامه ASP.NET Core، مقدار `No Managed Code` برای .NET CLR انتخاب شود.
3. سایت را به دامنه HTTPS و گواهی معتبر متصل کنید.
4. Connection String و سایر تنظیمات را در محیط اجرا تنظیم کنید.
5. فقط دسترسی نوشتن لازم به پوشه‌های خصوصی داده را به هویت Application Pool بدهید؛ پوشه‌های داده را زیر `wwwroot` قرار ندهید.
6. لاگ خطا، فضای دیسک، وضعیت SQL و انقضای گواهی را پایش کنید.

## وضعیت سرویس‌های بیرونی

- SMTP هنوز باید با ایمیل سازمانی واقعی پیکربندی و آزموده شود.
- SMS واقعی هنوز متصل نشده است؛ LoggingSmsSender سرویس ارسال نیست.
- Active Directory اختیاری و پیش‌فرض غیرفعال است.
- اتصال واقعی SQL Server، استقرار IIS و آزمون Backup/Restore باید در محیط سازمان تأیید شوند.

## توسعه محلی

```powershell
dotnet restore portal/SabaWorkPortal/SabaWorkPortal.csproj
dotnet build portal/SabaWorkPortal/SabaWorkPortal.csproj --configuration Release
dotnet test portal/SabaWorkPortal.Tests/SabaWorkPortal.Tests.csproj --configuration Release
```


## بررسی پیش‌نیازهای IIS پیش از راه‌اندازی

در مخزن، اسکریپت فقط‌خواندنی زیر اضافه شده است:

`portal/deploy/Test-PortalIisPrerequisites.ps1`

آن را روی خود Windows Server، در PowerShell با دسترسی مدیریتی اجرا کنید. برای نمونه:

```powershell
Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass
.\Test-PortalIisPrerequisites.ps1 `
  -AppPath 'D:\Sites\SabaWorkPortal' `
  -AppPoolName 'SabaWorkPortal' `
  -SqlHost 'SQLSERVER01' `
  -SqlPort 1433 `
  -PublicBaseUrl 'https://office.example.com'
```

مسیر اسکریپت را متناسب با محل دریافت مخزن تنظیم کنید؛ اگر فقط فایل اسکریپت را کپی کرده‌اید، آن را از همان مسیر اجرا کنید. پارامترهای `AppPoolName`، `SqlHost` و `PublicBaseUrl` اختیاری‌اند. اسکریپت وضعیت Windows، فایل‌های انتشار، Runtime دات‌نت ۱۰، ماژول IIS، تنظیمات پایه Application Pool و دسترسی TCP به SQL را بررسی می‌کند. این ابزار هیچ تغییری در IIS یا SQL ایجاد نمی‌کند و مقدار رشته اتصال یا رمزها را چاپ نمی‌کند.

هشدار مربوط به پیدا نشدن `ConnectionStrings__Portal` در متغیرهای Machine/Process لزوماً به معنی نبود تنظیمات نیست؛ ممکن است مقدار از طریق `web.config` یا Secret Store تزریق شود. در این حالت پیکربندی مؤثر را جداگانه بررسی کنید. موفقیت آزمون TCP نیز فقط ارتباط شبکه را تأیید می‌کند، نه اعتبارنامه یا مجوز دیتابیس.

این پیش‌بررسی جایگزین آزمون واقعی ورود، عضویت چندشرکتی، ثبت درخواست، پیام و پیوست، ارسال ایمیل/پیامک و Restore پشتیبان نیست.
