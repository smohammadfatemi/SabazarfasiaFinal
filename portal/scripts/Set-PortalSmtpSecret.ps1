# Run this script as Administrator on the Portal server.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Security
$secretDir = 'C:\ProgramData\SabaWorkPortal\Secrets'
$secretFile = Join-Path $secretDir 'smtp-password.dpapi'
New-Item -ItemType Directory -Path $secretDir -Force | Out-Null
$secure = Read-Host 'رمز صندوق info@vip-chef.com را وارد کنید' -AsSecureString
if ($secure.Length -lt 1) { throw 'رمز خالی است؛ تغییری ذخیره نشد.' }
$pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
try {
    $plain = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)
    $bytes = [Text.Encoding]::UTF8.GetBytes($plain)
    $protected = [Security.Cryptography.ProtectedData]::Protect(
        $bytes, $null, [Security.Cryptography.DataProtectionScope]::LocalMachine)
    [IO.File]::WriteAllBytes($secretFile, $protected)
}
finally {
    if ($pointer -ne [IntPtr]::Zero) { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer) }
    $plain = $null
    if ($bytes) { [Array]::Clear($bytes, 0, $bytes.Length) }
}
$poolIdentity = 'IIS AppPool\SabaWorkPortal'
icacls $secretDir /inheritance:r /grant:r 'SYSTEM:(OI)(CI)F' 'BUILTIN\Administrators:(OI)(CI)F' ($poolIdentity + ':(OI)(CI)RX') /T | Out-Null
Write-Host 'رمز SMTP به‌صورت DPAPI و فقط برای همین سرور ذخیره شد.' -ForegroundColor Green