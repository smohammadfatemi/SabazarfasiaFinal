$p='C:\SabaWorkPortal-umi-mom\portal\umi-mom-ui\src\app\app.component.ts'
$s=[IO.File]::ReadAllText($p,[Text.Encoding]::UTF8)
$props=@'
 readonly authReady=signal(false); readonly authenticated=signal(false); readonly authUserName=signal('');
 readonly authPassword=signal(''); readonly authRoles=signal<string[]>([]); readonly authError=signal('');
'@
$needle=' readonly health=signal<Health|null>(null);'
if(-not $s.Contains($needle)){throw 'Auth signal insertion point missing'}
if(-not $s.Contains('readonly authReady=')){$s=$s.Replace($needle,$props+[Environment]::NewLine+$needle)}
$start=$s.IndexOf(' ngOnInit():void{')
$end=$s.IndexOf(' loadProjects():void{',$start)
if($start -lt 0 -or $end -lt 0){throw 'ngOnInit replacement boundaries missing'}
$methods=@'
 ngOnInit():void{
  this.http.get('/api/auth/csrf').pipe(catchError(()=>of(null))).subscribe(()=>this.refreshAuth());
  this.http.get<Health>('/api/umi-mom/health').pipe(catchError(()=>of(null))).subscribe(x=>{
   this.health.set(x);this.apiOnline.set(!!x&&x.status==='ok');
   if(!x)this.notice.set('\u062e\u062f\u0645\u062a API \u062f\u0631 \u062f\u0633\u062a\u0631\u0633 \u0646\u06cc\u0633\u062a.');
  });
 }
 refreshAuth():void{
  this.http.get<any>('/api/auth/me').subscribe({next:r=>{
   this.authenticated.set(true);this.authUserName.set(r.userName??'');this.authRoles.set(r.roles??[]);
   this.authReady.set(true);this.loadProjects();
  },error:()=>{this.authenticated.set(false);this.authRoles.set([]);this.authReady.set(true);}});
 }
 login():void{
  this.authError.set('');
  this.http.post<any>('/api/auth/login',{userName:this.authUserName(),password:this.authPassword(),rememberMe:true}).subscribe({next:r=>{
   this.authenticated.set(true);this.authUserName.set(r.userName??this.authUserName());this.authRoles.set(r.roles??[]);
   this.authPassword.set('');this.authReady.set(true);this.loadProjects();
  },error:()=>this.authError.set('\u0648\u0631\u0648\u062f \u0646\u0627\u0645\u0648\u0641\u0642 \u0628\u0648\u062f. \u0646\u0627\u0645 \u06a9\u0627\u0631\u0628\u0631\u06cc/\u0631\u0645\u0632 \u0631\u0627 \u0628\u0631\u0631\u0633\u06cc\u062f \u06cc\u0627 \u0628\u0627 \u0645\u062f\u06cc\u0631 \u0633\u0627\u0645\u0627\u0646\u0647 \u062a\u0645\u0627\u0633 \u0628\u06af\u06cc\u0631\u06cc\u062f.')});
 }
 logout():void{
  this.http.post('/api/auth/logout',{}).subscribe({next:()=>{this.authenticated.set(false);this.authRoles.set([]);this.authPassword.set('');this.authReady.set(true);},error:()=>{this.authenticated.set(false);this.authRoles.set([]);}});
 }
'@
$s=$s.Substring(0,$start)+$methods+$s.Substring($end)
[IO.File]::WriteAllText($p,$s,[Text.UTF8Encoding]::new($false))
