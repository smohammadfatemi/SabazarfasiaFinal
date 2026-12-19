$p='C:\SabaWorkPortal-umi-mom\portal\umi-mom-ui\src\app\app.component.html'
$s=[IO.File]::ReadAllText($p,[Text.Encoding]::UTF8)
$block=[IO.File]::ReadAllText('C:\SabaWorkPortal-umi-mom\auth_login_block.html',[Text.Encoding]::UTF8)
$replacement=[IO.File]::ReadAllText('C:\SabaWorkPortal-umi-mom\auth_user_chip.html',[Text.Encoding]::UTF8)
if(-not $s.StartsWith('@if(!authReady())')){$s=$block+$s+[Environment]::NewLine+'}'}
$s=[regex]::Replace($s,'<span class="user-chip">.*?</span>',$replacement,[System.Text.RegularExpressions.RegexOptions]::Singleline)
[IO.File]::WriteAllText($p,$s,[Text.UTF8Encoding]::new($false))
