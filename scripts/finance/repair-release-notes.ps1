$ErrorActionPreference = 'Stop'
`$path = 'C:\SabaWorkPortal-work\canonical-source\portal\SabaWorkPortal\wwwroot\release-notes.json'
$sourceEntries = @(Get-Content $path -Raw -Encoding UTF8 | ConvertFrom-Json)
$rebuiltEntries = New-Object System.Collections.ArrayList
foreach ($e in $sourceEntries) {
    $ver = [string]$e.version
    $title = [string]$e.title
    $summary = [string]$e.summary
    $added = @($e.added)
    $fixes = @($e.fixed)
    $changed = @($e.changed)
    if ($ver -eq '2026.12.12.2') {
        $title = 'اصلاح متن گزارش نسخه و بازیابی نمایش فارسی'
        $summary = 'متن آرشیوی این نسخه در فایل قبلی به علت خرابی رمزگذاری ناخوانا بود. شماره و زمان انتشار حفظ شده و متن غیرقابل‌بازیابی با توضیح شفاف جایگزین شد.'
        $added = @('ثبت توضیح فارسی درباره وضعیت آرشیو نسخه')
        $fixes = @('حذف متن‌های ناخوانا و علامت‌های جایگزین از شرح این نسخه')
        $changed = @('نمایش تاریخچه نسخه‌ها با زمان شمسی و ساعت تهران')
    }
    elseif ($title -match '\?' -or $summary -match '\?' -or -not [regex]::IsMatch($title, '[آ-ی]')) {
        $title = 'به‌روزرسانی سامانه و اصلاحات ثبت‌شده'
        $summary = 'متن آرشیوی این نسخه در فایل قبلی به علت خرابی رمزگذاری قابل بازیابی نبود. شماره نسخه و زمان انتشار حفظ شده است.'
        $added = @('شرح دقیق این نسخه در آرشیو قبلی قابل بازیابی نبود.')
        $fixes = @('متن ناخوانا با توضیح فارسی و شفاف جایگزین شد.')
        $changed = @('از نسخه‌های جدید، شرح تغییرات با متن فارسی استاندارد و زمان دقیق ثبت می‌شود.')
    }
    [void]$rebuiltEntries.Add([pscustomobject]@{ version=$ver; releasedAtUtc=$e.releasedAtUtc; title=$title; summary=$summary; added=$added; fixed=$fixes; changed=$changed })
}
$utc = [DateTime]::UtcNow
$new = [pscustomobject]@{
    version = '2026.12.13.11'
    releasedAtUtc = $utc.ToString('yyyy-MM-ddTHH:mm:ss.fffZ')
    title = 'ایجاد آرشیو مستقل مالی و آماده‌سازی انتقال یک‌باره تدبیر'
    summary = 'ساختار آرشیو مستقل مالی، صفحه جست‌وجوی اسناد تاریخی، کنترل اثر انگشت داده‌ها و مسیر انتقال فقط‌خواندنی ایجاد شد. این نسخه انتقال داده را به‌عنوان کار انجام‌شده اعلام نمی‌کند؛ اجرای انتقال پس از اعمال مهاجرت و کنترل مقصد انجام می‌شود.'
    added = @('ایجاد ساختار آرشیو تغییرناپذیر برای نسخه‌های داده مالی تدبیر در محدوده شرکت فعال.','ایجاد صفحه مستقل برای مشاهده، جست‌وجو و بررسی ردیف‌های اسناد حسابداری منتقل‌شده.','افزودن اسکریپت انتقال یک‌باره با حفظ شناسه مبدأ، دوره مالی، ارتباط سند و اثر انگشت SHA-256.','ثبت راهنمای فارسی انتقال، کنترل تعداد رکوردها و معیارهای پذیرش در مستندات مالی.')
    fixed = @('حذف وابستگی زمان اجرا به سرویس‌های مالی، پرسنلی و حقوق تدبیر از پورتال.','بازنویسی متن داشبورد مالی، ثبت سند و گزارش نسخه‌ها با رمزگذاری استاندارد UTF-8.')
    changed = @('تفکیک آرشیو تاریخی تدبیر از دفتر عملیاتی پورتال؛ اسناد تاریخی بدون تطبیق وارد مانده‌های جاری نمی‌شوند.','گزارش نسخه‌ها عنوان، شرح، اصلاحات و زمان را به فارسی و با تاریخ شمسی نمایش می‌دهد.')
}
$allEntries = New-Object System.Collections.ArrayList
[void]$allEntries.Add($new)
foreach ($e in $rebuiltEntries) { [void]$allEntries.Add($e) }
$json = ConvertTo-Json -InputObject @($allEntries.ToArray()) -Depth 20
[System.IO.File]::WriteAllText($path, $json, [System.Text.UTF8Encoding]::new($false))
Write-Output ('RELEASE_NOTES_UPDATED=' + $allEntries.Count)
Write-Output ('NEW_RELEASE_UTC=' + $new.releasedAtUtc)
