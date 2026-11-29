using System.Diagnostics;
using System.Drawing;
using System.Text.Json;
using System.Windows.Forms;
namespace SabaZarfAsiaBackup;
public sealed class MainForm:Form
{
 string configDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"SabaZarfAsiaBackup");
 string ConfigFile=>Path.Combine(configDir,"settings.json"); string LogFile=>Path.Combine(configDir,"backup-log.txt");
 AppSettings settings=new(); ListBox jobs=new(); TextBox logs=new(); Label storage=new(),status=new(); Button run=new(); bool busy; NotifyIcon tray=new();
 public MainForm(){Text="صبا ظرف آسیا | پشتیبان‌گیری";Width=1050;Height=700;MinimumSize=new Size(900,580);StartPosition=FormStartPosition.CenterScreen;BackColor=Color.FromArgb(18,29,47);ForeColor=Color.White;RightToLeft=RightToLeft.Yes;Font=new Font("B Nazanin",12);Build();tray.Icon=SystemIcons.Application;tray.Text="صبا ظرف آسیا";var menu=new ContextMenuStrip();menu.Items.Add("نمایش برنامه",null,(_,_)=>RestoreFromTray());menu.Items.Add("خروج",null,(_,_)=>{tray.Visible=false;Application.Exit();});tray.ContextMenuStrip=menu;tray.DoubleClick+=(_,_)=>RestoreFromTray();Resize+=(_,_)=>{if(WindowState==FormWindowState.Minimized){ShowInTaskbar=false;tray.Visible=true;tray.ShowBalloonTip(800,"صبا ظرف آسیا","برنامه در نوار اعلان فعال است.",ToolTipIcon.Info);}};Load+=(_,_)=>{settings=LoadConfig();RefreshJobs();RefreshLogs();UpdateStorage();};FormClosing+=(_,_)=>tray.Dispose();}
 void RestoreFromTray(){ShowInTaskbar=true;tray.Visible=false;WindowState=FormWindowState.Normal;Show();Activate();}
 void Build(){
 var head=new Panel{Dock=DockStyle.Top,Height=100,BackColor=Color.FromArgb(26,44,66)};
 head.Controls.Add(new Label{Text="صبا ظرف آسیا | مدیریت پشتیبان‌گیری",Font=new Font("B Nazanin",22,FontStyle.Bold),ForeColor=Color.FromArgb(255,155,42),AutoSize=true,Location=new Point(18,10)});
 head.Controls.Add(new Label{Text="نسخه ۲.۰.۰ | پشتیبان‌گیری چندمبدأ | زمان‌بندی خودکار",ForeColor=Color.Gainsboro,AutoSize=true,Location=new Point(22,60)});Controls.Add(head);
 var side=new Panel{Dock=DockStyle.Right,Width=340,Padding=new Padding(12)};
 jobs.Dock=DockStyle.Fill;jobs.BackColor=Color.FromArgb(28,43,63);jobs.ForeColor=Color.White;
 var bpanel=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=140};
 var add=Btn("وظیفه جدید");var edit=Btn("ویرایش");var del=Btn("حذف");var sched=Btn("زمان‌بندی");
 add.Click+=(_,_)=>Add();edit.Click+=(_,_)=>Edit();del.Click+=(_,_)=>Delete();sched.Click+=(_,_)=>Schedule();
 bpanel.Controls.AddRange(new Control[]{add,edit,del,sched});side.Controls.Add(jobs);side.Controls.Add(bpanel);Controls.Add(side);
 var body=new Panel{Dock=DockStyle.Fill,Padding=new Padding(12)};
 var actions=new FlowLayoutPanel{Dock=DockStyle.Top,Height=50};run=Btn("اجرای همه وظایف");run.BackColor=Color.FromArgb(255,155,42);run.ForeColor=Color.Black;run.Click+=async(_,_)=>await RunAll();
 var refresh=Btn("تازه‌سازی فضای دیسک");refresh.Click+=(_,_)=>UpdateStorage();var open=Btn("بازکردن گزارش");open.Click+=(_,_)=>{Directory.CreateDirectory(configDir);Process.Start("explorer.exe",configDir);};actions.Controls.AddRange(new Control[]{run,refresh,open});
 storage.Dock=DockStyle.Top;storage.Height=65;storage.ForeColor=Color.LightSkyBlue;storage.Font=new Font("B Nazanin",13);
 status.Dock=DockStyle.Top;status.Height=32;
 logs.Dock=DockStyle.Fill;logs.Multiline=true;logs.ReadOnly=true;logs.ScrollBars=ScrollBars.Vertical;logs.BackColor=Color.FromArgb(10,17,29);logs.ForeColor=Color.Gainsboro;logs.Font=new Font("Consolas",9);
 body.Controls.Add(logs);body.Controls.Add(status);body.Controls.Add(storage);body.Controls.Add(actions);Controls.Add(body);
 var foot=new Label{Dock=DockStyle.Bottom,Height=32,Text="توسعه و طراحی سامانه مدیریت فناوری اطلاعات صبا ظرف آسیا | سید محمد فاطمی | www.vip-chef.com",TextAlign=ContentAlignment.MiddleCenter,ForeColor=Color.Silver,Cursor=Cursors.Hand};
 foot.Click+=(_,_)=>Process.Start(new ProcessStartInfo("https://www.vip-chef.com"){UseShellExecute=true});Controls.Add(foot);
 }
 Button Btn(string t)=>new(){Text=t,AutoSize=true,Height=36,Padding=new Padding(9),BackColor=Color.FromArgb(40,58,82),ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Font=new Font("B Nazanin",11)};
 AppSettings LoadConfig(){try{if(File.Exists(ConfigFile))return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(ConfigFile))??new();}catch{}return new();}
 void Save(){Directory.CreateDirectory(configDir);File.WriteAllText(ConfigFile,JsonSerializer.Serialize(settings,new JsonSerializerOptions{WriteIndented=true}));}
 BackupJob? Selected()=>jobs.SelectedIndex>=0&&jobs.SelectedIndex<settings.Jobs.Count?settings.Jobs[jobs.SelectedIndex]:null;
 void RefreshJobs(){jobs.Items.Clear();foreach(var j in settings.Jobs)jobs.Items.Add($"{(j.Enabled?"●":"○")} {j.Name} ({j.Sources.Count} مبدأ)");if(jobs.Items.Count>0)jobs.SelectedIndex=0;}
 void Add(){using var d=new JobEditor();if(d.ShowDialog(this)==DialogResult.OK){settings.Jobs.Add(d.Result);Save();RefreshJobs();}}
 void Edit(){var j=Selected();if(j==null)return;using var d=new JobEditor(j);if(d.ShowDialog(this)==DialogResult.OK){settings.Jobs[jobs.SelectedIndex]=d.Result;Save();try{TaskSchedule.Apply(d.Result);}catch(Exception ex){MessageBox.Show(ex.Message);}RefreshJobs();}}
 void Delete(){var j=Selected();if(j!=null&&MessageBox.Show($"حذف وظیفه {j.Name}؟","تأیید",MessageBoxButtons.YesNo)==DialogResult.Yes){TaskSchedule.Remove(j);settings.Jobs.Remove(j);Save();RefreshJobs();}}
 void Schedule(){var j=Selected();if(j==null)return;using var d=new ScheduleEditor(j);if(d.ShowDialog(this)==DialogResult.OK){j.ScheduleEnabled=d.ScheduleOn;j.ScheduleTime=d.At;Save();try{TaskSchedule.Apply(j);Write($"زمان‌بندی ثبت شد: {j.Name}");}catch(Exception ex){MessageBox.Show(ex.Message);}}}
 async Task RunAll(){if(busy)return;busy=true;run.Enabled=false;try{foreach(var j in settings.Jobs.Where(x=>x.Enabled)){status.Text="در حال پشتیبان‌گیری: "+j.Name;var r=await Task.Run(()=>BackupEngine.Run(j,Write));Write($"{r.JobName} | {(r.Success?"موفق":"ناموفق")} | {r.FilesCopied} فایل | {r.Duration}");}status.Text="پایان اجرای وظایف";}finally{busy=false;run.Enabled=true;UpdateStorage();RefreshLogs();}}
 void UpdateStorage(){try{storage.Text=string.Join("     ",DriveInfo.GetDrives().Where(x=>x.IsReady).Select(d=>d.Name+" | آزاد "+(d.AvailableFreeSpace/1024/1024).ToString("N0")+" MB | کل "+(d.TotalSize/1024/1024).ToString("N0")+" MB"));}catch{storage.Text="دریافت ظرفیت درایوها ناموفق";}}
 void Write(string s){string entry="["+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+"] "+s+Environment.NewLine;try{Directory.CreateDirectory(configDir);File.AppendAllText(LogFile,entry);}catch{}if(IsHandleCreated&&!IsDisposed)BeginInvoke(new Action(()=>logs.AppendText("["+DateTime.Now.ToString("HH:mm:ss")+"] "+s+Environment.NewLine)));}
 void RefreshLogs(){try{logs.Text=File.Exists(LogFile)?string.Join(Environment.NewLine,File.ReadLines(LogFile).TakeLast(400)):"هنوز گزارشی ثبت نشده";}catch{}}
}
public sealed class JobEditor:Form
{
 public BackupJob Result;TextBox nm=new(),src=new(),dst=new();CheckBox enabled=new(){Text="وظیفه فعال باشد",Checked=true,AutoSize=true};
 public JobEditor(BackupJob? job=null){Result=job==null?new BackupJob():new BackupJob{Id=job.Id,Name=job.Name,Sources=new(job.Sources),Destination=job.Destination,Enabled=job.Enabled,ScheduleEnabled=job.ScheduleEnabled,ScheduleTime=job.ScheduleTime,ScheduleDays=job.ScheduleDays};Text="تعریف وظیفه";Width=720;Height=460;StartPosition=FormStartPosition.CenterParent;BackColor=Color.FromArgb(18,29,47);ForeColor=Color.White;RightToLeft=RightToLeft.Yes;
 var g=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(15),ColumnCount=2,RowCount=5};g.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,130));g.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
 nm.Text=Result.Name;src.Multiline=true;src.ScrollBars=ScrollBars.Vertical;src.Text=string.Join(Environment.NewLine,Result.Sources);dst.Text=Result.Destination;enabled.Checked=Result.Enabled;Row(g,0,"نام",nm);Row(g,1,"مبدأها (هر خط)",src);Row(g,2,"مقصد",dst);g.Controls.Add(enabled,1,3);
 var pick=new Button{Text="انتخاب پوشه مقصد"};pick.Click+=(_,_)=>{using var f=new FolderBrowserDialog();if(f.ShowDialog()==DialogResult.OK)dst.Text=f.SelectedPath;};g.Controls.Add(pick,0,3);
 var ok=new Button{Text="ذخیره",Dock=DockStyle.Right};ok.Click+=(_,_)=>{var paths=src.Text.Split(new[]{Environment.NewLine},StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).ToList();if(string.IsNullOrWhiteSpace(nm.Text)||paths.Count==0||string.IsNullOrWhiteSpace(dst.Text)){MessageBox.Show("نام، مبدأ و مقصد لازم است.");return;}Result.Name=nm.Text.Trim();Result.Sources=paths;Result.Destination=dst.Text.Trim();Result.Enabled=enabled.Checked;DialogResult=DialogResult.OK;Close();};g.Controls.Add(ok,1,4);Controls.Add(g);}
 void Row(TableLayoutPanel g,int r,string t,Control c){g.Controls.Add(new Label{Text=t,AutoSize=true,ForeColor=Color.White,Anchor=AnchorStyles.Left},0,r);c.Dock=DockStyle.Fill;g.Controls.Add(c,1,r);}
}
public sealed class ScheduleEditor:Form
{
 public bool ScheduleOn;public string At;
 public ScheduleEditor(BackupJob j){ScheduleOn=j.ScheduleEnabled;At=j.ScheduleTime;Text="زمان‌بندی روزانه";Width=370;Height=220;StartPosition=FormStartPosition.CenterParent;BackColor=Color.FromArgb(18,29,47);ForeColor=Color.White;RightToLeft=RightToLeft.Yes;
 var c=new CheckBox{Text="زمان‌بندی فعال",Checked=ScheduleOn,AutoSize=true,Location=new Point(20,20)};var t=new TextBox{Text=At,Location=new Point(20,60),Width=120};var ok=new Button{Text="ذخیره",Location=new Point(230,110)};ok.Click+=(_,_)=>{if(!TimeOnly.TryParse(t.Text,out _)){MessageBox.Show("زمان را HH:mm وارد کنید.");return;}ScheduleOn=c.Checked;At=t.Text;DialogResult=DialogResult.OK;Close();};Controls.AddRange(new Control[]{c,t,ok});}
}