# نگاشت قابلیت‌های مالیاتی هلو به پورتال صبا

## دامنه و اصل انتقال
این نگاشت بر اساس ساختار جداول و ستون‌های دیتابیس هلو تهیه شده است. فقط ساختار و قواعد کاری منتقل می‌شوند؛ هیچ رکورد مشتری، صورتحساب، رمز، توکن یا گواهی از هلو به صبا کپی نمی‌شود. دیتابیس هلو در این فرایند فقط‌خواندنی باقی می‌ماند.

## نگاشت صورتحساب و پاسخ مالیاتی

| مبدأ هلو | مقصد صبا | قاعده |
|---|---|---|
| `FACTURE.FTaxId` | `MoadianInvoiceSubmission.TaxId` | شناسه یکتای صورتحساب در محدوده شرکت |
| `FACTURE.UId` | `ExternalUid` | شناسه دریافتی از سامانه |
| `FACTURE.RefNumber` | `ReferenceNumber` | شماره مرجع پاسخ |
| `FACTURE.StateTax` | `Status` / `ExternalStatus` | ابتدا وضعیت هلو به وضعیت استاندارد صبا تبدیل شود؛ مقدار خام بدون تبدیل پذیرفته نشود |
| `FACTURE.ErrorTax` | `LastErrorCode` / `LastErrorMessage` | کد و متن خطا جدا و ثبت شوند |
| `FACTURE.SendDateTax` | `SubmittedAtUtc` | تبدیل تاریخ به UTC |
| `FACTURE.FTaxIdLog`, `UIdLog`, `RefNumberLog` | رویدادهای `MoadianInvoiceEvent` | تاریخچه حفظ شود؛ مقدار قبلی بازنویسی نشود |
| `TaxLog` | `MoadianInvoiceEvent` | هر پاسخ/تلاش ارسال به‌صورت رویداد مستقل ثبت شود |

## نگاشت خریدار

| مبدأ هلو | مقصد صبا | قاعده |
|---|---|---|
| `CUSTOMER.Economic_Code` | `CrmCustomerProfile.EconomicCode` | کد اقتصادی |
| `CUSTOMER.National_Code` | `CrmCustomerProfile.BuyerNationalId` | شناسه ملی؛ فقط پس از کنترل طول و صحت |
| `CUSTOMER.Register_Code` | `CrmCustomerProfile.RegistrationCode` | شماره ثبت |
| `CUSTOMER.BranchCodeCust` | `CrmCustomerProfile.TaxBranchCode` | کد شعبه؛ پیش از انتقال انبوه با کدنامه تطبیق شود |
| `CUSTOMER.HkharidarType1code` | `CrmCustomerProfile.TaxMainTypeCode` | نگاشت مشروط به تأیید کدنامه رسمی |
| `CUSTOMER.NTejaryCode` | فیلد شناسه/کد تجاری خریدار | تا زمان تأیید معنای دقیق، به فیلد دیگری تبدیل نشود |

## نگاشت کالا و واحد

| مبدأ هلو | مقصد صبا | قاعده |
|---|---|---|
| `ARTICLE.A_codeIdTax` | `MoadianProductMapping.StandardProductServiceId` | شناسه کالا/خدمت استاندارد |
| `UNIT.TaxCode` | `MoadianProductMapping.MeasurementUnitCode` | کد واحد اندازه‌گیری |
| `FACTART.cutTax`, `exrTax`, `nwTax`, `ssrvTax`, `sscvTax` | اجزای مالیات و عوارض ردیف | پس از تطبیق با قرارداد رسمی API؛ بدون حدس یا جمع‌زدن خودکار |
| `ARTICLE.Include_Tax` | قاعده شمول مالیات ردیف | این پرچم به‌تنهایی معادل فعال/غیرفعال بودن نگاشت کالا نیست |

فیلدهای صورتحسابی `FACTURE.sclnTax`, `sccTax`, `cdcnTax`, `cdcdTax`, `crnTax`, `FtTax`, `bpnTax` و `bidTax` تا زمان تأیید معنای هر کدام در قرارداد رسمی، به‌صورت داده خامِ قابل ردیابی نگهداری می‌شوند و به فیلد حدسی تبدیل نمی‌شوند.

## کنترل‌های صبا
- تمام نگاشت‌ها و سوابق با `CompanyId` محدود می‌شوند.
- برای هر شرکت، شناسه صورتحساب و سفارش فروش از ارسال تکراری محافظت می‌شود.
- تغییر وضعیت‌ها و پاسخ‌های بیرونی در `MoadianInvoiceEvents` ثبت می‌شوند.
- ارسال واقعی فقط پس از تنظیم شناسه حافظه مالیاتی، کد اقتصادی فروشنده و گواهی امضای معتبر فعال می‌شود.
- در وضعیت فعلی، تنظیمات محرمانه خالی است؛ بنابراین امکان ارسال واقعی فعال نشده است.
