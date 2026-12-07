# راه‌اندازی محیط آزمایشی مستقل

این راهنما و گردش‌کار فقط برای محیط غیرعملیاتی است. گردش‌کار Staging روی شاخه `feature/payamgostar-crm-parity` بسته را می‌سازد و فقط با اجرای دستی، ورودی تأیید Staging، Environment محافظت‌شده و Runner اختصاصی با برچسب `saba-staging` استقرار می‌دهد. Runner فعلی `Saba-Dev-PC` آفلاین است و این گردش‌کار عمداً از آن استفاده نمی‌کند.

## منابع ثابت و جداسازی
- مسیر برنامه: `C:\SabaWorkPortal-Staging`
- IIS Site و App Pool: `SabaWorkPortal-Staging`
- HTTPS: پورت `8081`؛ هیچ binding یا قانون Firewall برای Production تغییر نمی‌کند.
- دیتابیس: `SabaWorkPortal_Staging`؛ اسکریپت فقط یک دیتابیس تازه می‌سازد و هرگز دیتابیس موجود را جایگزین نمی‌کند.
- کلیدهای Data Protection: `C:\ProgramData\SabaWorkPortal-Staging\DataProtectionKeys`
- رشته اتصال runtime فقط از secret محیط Staging خوانده و در web.config همان سایت با ACL محدود ذخیره می‌شود؛ مقدار آن چاپ یا در Git ثبت نمی‌شود.

## موارد لازم پیش از اجرا
1. سرور Windows آزمایشی باید آنلاین باشد و IIS، .NET 10 Hosting Bundle، گواهی TLS معتبر، SQL Server آزمایشی و فضای خالی کافی داشته باشد.
2. یک GitHub Actions self-hosted runner اختصاصی روی **سرور آزمایشی** باید آنلاین و دارای label `saba-staging` باشد. `Saba-Dev-PC` تا زمانی که مالک آن را آنلاین و صریحاً برای همین کار مجاز نکرده، استفاده نمی‌شود.
3. GitHub Environment با نام `SabaWorkPortal-Staging` بسازید و دسترسی deployment آن را محدود کنید. Secrets موردنیاز: `ConnectionStrings__Portal_Staging` (حساب runtime با حداقل مجوز) و `ConnectionStrings__Portal_StagingMigration` (حساب مهاجرت). هر دو باید فقط به همان SQL Server آزمایشی و دیتابیس `SabaWorkPortal_Staging` اشاره کنند. Variables لازم: `STAGING_SQL_SERVER` و `PRODUCTION_SQL_SERVER` باید متفاوت باشند؛ `STAGING_IIS_HOST` و `PRODUCTION_IIS_HOST` نیز باید متفاوت باشند.
4. Environment variables: `STAGING_HOST_NAME`، `STAGING_CERTIFICATE_THUMBPRINT`، `STAGING_IIS_HOST`، `PRODUCTION_IIS_HOST`، `STAGING_SQL_SERVER` و `PRODUCTION_SQL_SERVER`. گواهی باید در `LocalMachine\My` با کلید خصوصی نصب شده باشد.
5. دسترسی شبکه و SQL را از همان runner آزمایشی تأیید کنید. هیچ secret یا connection string را در issue، commit، log یا چت قرار ندهید.

## اجرا و حفاظ‌ها
- Push فقط بسته را می‌سازد، تست‌های پروژه را اجرا می‌کند، migration bundle با EF Core CLI نسخه `10.0.15` می‌سازد و syntax اسکریپت‌ها را بررسی می‌کند.
- Deploy فقط از `workflow_dispatch` با `deploy_staging=true` روی شاخه مشخص اجرا می‌شود و به runner دارای label `saba-staging` نیاز دارد.
- پیش از هر تغییر، اسکریپت IIS در حالت `-WhatIf` وجود IIS، آزادبودن پورت 8081، گواهی، فضای دیسک، مسیر و اتصال رشته staging را بررسی می‌کند. سپس initializer فقط وقتی نام دیتابیس موجود نیست آن را ایجاد و migrationها را اعمال می‌کند. در صورت وجود DB/site/path، اجرای اولیه متوقف می‌شود؛ هیچ حذف یا overwrite خودکاری وجود ندارد.
- پایگاه داده از schema/migrationهای repository به‌صورت تازه و خالی ساخته می‌شود؛ هیچ backup یا داده عملیاتی خوانده یا restore نمی‌شود. اطلاعات نمایشی باید بعداً با داده ساختگی از رابط برنامه وارد شود.
- نصب‌کننده هیچ قانون Firewall نمی‌سازد. URL ورود بعد از استقرار `https://<STAGING_HOST_NAME>:8081/Account/Login` خواهد بود.

## محدودیت فعلی
در بررسی GitHub، تنها runner ثبت‌شده `Saba-Dev-PC` و وضعیت آن `offline` بود. Environment با نام `SabaWorkPortal-Staging` ساخته و فقط به شاخه `feature/payamgostar-crm-parity` محدود شده است؛ هنوز secretها و variableهای استقرار، runner اختصاصی Staging و deployment وجود ندارد. گردش‌کار تطبیق نام میزبان IIS و SQL آزمایشی با میزبان‌های Production را نیز الزامی می‌کند. بنابراین هنوز نمی‌توان آنلاین‌بودن IIS/SQL سرور، امکان backup، فضای دیسک، ورود واقعی یا URL قابل دسترس را تأیید کرد. گردش‌کار و اسکریپت‌ها آماده‌اند، اما استقرار نیازمند آنلاین‌شدن runner اختصاصی staging و تنظیم Environment/Secrets/Variables بالاست. حساب `review.admin` تا زمانی که مسیر خصوصی و امن تحویل رمز یا لینک فعال‌سازی فراهم نشود، ساخته یا رمز آن تولید نمی‌شود.