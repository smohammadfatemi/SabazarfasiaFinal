$ErrorActionPreference='Stop'
$path='C:\SabaWorkPortal-work\canonical-source\portal\SabaWorkPortal\wwwroot\release-notes.json'
$x=Get-Content $path -Raw -Encoding UTF8 | ConvertFrom-Json
foreach($e in $x){
  if($e.version -eq '2026.12.12.2'){
    $e | Add-Member -Force NoteProperty title 'اصلاح متن گزارش نسخه و بازیابی نمایش فارسی'
    $e | Add-Member -Force NoteProperty summary 'متن آرشیوی این نسخه در فایل قبلی به علت خرابی رمزگذاری ناخوانا بود. شماره و زمان انتشار حفظ شده و متن غیرقابل‌بازیابی با توضیح شفاف جایگزین شد.'
    $e | Add-Member -Force NoteProperty added @('ثبت توضیح فارسی درباره وضعیت آرشیو نسخه')
    $e | Add-Member -Force NoteProperty fixed @('حذف متن‌های ناخوانا و علامت‌های جایگزین از شرح این نسخه')
    $e | Add-Member -Force NoteProperty changed @('نمایش تاریخچه نسخه‌ها با زمان شمسی و ساعت تهران')
  } elseif($e.title -match '\?' -or $e.summary -match '\?' -or -not [regex]::IsMatch([string]$e.title,'[آ-ی]')){
    $e | Add-Member -Force NoteProperty title 'به‌روزرسانی سامانه و اصلاحات ثبت‌شده'
    $e | Add-Member -Force NoteProperty summary 'متن آرشیوی این نسخه در فایل قبلی به علت خرابی رمزگذاری قابل بازیابی نبود. شماره نسخه و زمان انتشار حفظ شده است.'
    $e | Add-Member -Force NoteProperty added @('شرح دقیق این نسخه در آرشیو قبلی قابل بازیابی نبود.')
    $e | Add-Member -Force NoteProperty fixed @('متن ناخوانا با توضیح فارسی و شفاف جایگزین شد.')
    $e | Add-Member -Force NoteProperty changed @('از نسخه‌های جدید، شرح تغییرات با متن فارسی استاندارد و زمان دقیق ثبت می‌شود.')
  }
}
$new=[pscustomobject]@{
  version='2026.12.13.11'
  releasedAtUtc=[DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ss.fffZ')
  title='ایجاد آرشیو مستقل مالی و آماده‌سازی انتقال یک‌باره تدبیر'
  summary='ساختار آرشیو مستقل مالی، صفحه جست‌وجوی اسناد تاریخی، کنترل اثر انگشت داده‌ها و مسیر انتقال فقط‌خواندنی ایجاد شد. این نسخه انتقال داده را به‌عنوان کار انجام‌شده اعلام نمی‌کند؛ اجرای انتقال پس از اعمال مهاجرت و کنترل مقصد انجام می‌شود.'
  added=@('ایجاد ساختار آرشیو تغییرناپذیر برای نسخه‌های داده مالی تدبیر در محدوده شرکت فعال.','ایجاد صفحه مستقل برای مشاهده، جست‌وجو و بررسی ردیف‌های اسناد حسابداری منتقل‌شده.','افزودن اسکریپت انتقال یک‌باره با حفظ شناسه مبدأ، دوره مالی، ارتباط سند و اثر انگشت SHA-256.','ثبت راهنمای فارسی انتقال، کنترل تعداد رکوردها و معیارهای پذیرش در مستندات مالی.')
  fixed=@('حذف وابستگی زمان اجرا به سرویس‌های مالی، پرسنلی و حقوق تدبیر از پورتال.','بازنویسی متن داشبورد مالی، ثبت سند و گزارش نسخه‌ها با رمزگذاری استاندارد UTF-8.')
  changed=@('تفکیک آرشیو تاریخی تدبیر از دفتر عملیاتی پورتال؛ اسناد تاریخی بدون تطبیق وارد مانده‌های جاری نمی‌شوند.','گزارش نسخه‌ها عنوان، شرح، اصلاحات و زمان را به فارسی و با تاریخ شمسی نمایش می‌دهد.')
}
$all=@($new)+@($x)
$json=ConvertTo-Json -InputObject $all -Depth 20
[IO.File]::WriteAllText($path,$json,[Text.UTF8Encoding]::new($false))
Write-Output ('RELEASES=' + @($all).Count)
Write-Output ('VERSION=' + $new.version)
Write-Output ('UTC=' + $new.releasedAtUtc)
