using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text.Json;
using System.Windows.Forms;

namespace SabaZarfAsiaBackup;

public sealed class MainForm : Form
{
    private readonly string configDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SabaZarfAsiaBackup");
    private string ConfigFile => Path.Combine(configDir, "settings.json");
    private string LogFile => Path.Combine(configDir, "backup-log.txt");
    private AppSettings settings = new();
    private readonly ListBox jobs = new();
    private readonly TextBox logs = new();
    private readonly Label status = new();
    private readonly FlowLayoutPanel storageCards = new();
    private Button run = new();
    private Label jobsCountLabel = new(); private Label activeCountLabel = new(); private Label scheduledCountLabel = new();
    private bool busy;
    private readonly NotifyIcon tray = new();

    public MainForm()
    {
        Text = "صبا ظرف آسیا | سامانه مدیریت پشتیبان‌گیری";
        Width = 1180; Height = 780; MinimumSize = new Size(1000, 650);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(14, 24, 39); ForeColor = Color.White;
        RightToLeft = RightToLeft.Yes; Font = PersianFont(12);
        Icon = CreateBrandIcon();
        Build();
        tray.Icon = CreateBrandIcon(); tray.Text = "سامانه پشتیبان‌گیری صبا ظرف آسیا";
        var menu = new ContextMenuStrip();
        menu.Items.Add("نمایش پنجره", null, (_, _) => RestoreFromTray());
        menu.Items.Add("خروج", null, (_, _) => { tray.Visible = false; Application.Exit(); });
        tray.ContextMenuStrip = menu; tray.DoubleClick += (_, _) => RestoreFromTray();
        Resize += (_, _) => { if (WindowState == FormWindowState.Minimized) { ShowInTaskbar = false; tray.Visible = true; tray.ShowBalloonTip(900, "صبا ظرف آسیا", "سامانه پشتیبان‌گیری در پس‌زمینه فعال است.", ToolTipIcon.Info); } };
        Load += (_, _) => { settings = LoadConfig(); RefreshJobs(); RefreshLogs(); UpdateStorage(); };
        FormClosing += (_, _) => tray.Dispose();
    }

    private static Font PersianFont(float size, FontStyle style = FontStyle.Regular)
    {
        try { return new Font("B Nazanin", size, style); } catch { return new Font("Tahoma", size, style); }
    }
    private void RestoreFromTray() { ShowInTaskbar = true; tray.Visible = false; WindowState = FormWindowState.Normal; Show(); Activate(); }

    private void Build()
    {
        var shell = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20), BackColor = Color.FromArgb(11, 18, 32) };
        var header = new Panel { Dock = DockStyle.Top, Height = 112, BackColor = Color.FromArgb(23, 36, 56), Padding = new Padding(18) };\n        header.Paint += (_, e) => { using var brush = new LinearGradientBrush(header.ClientRectangle, Color.FromArgb(28, 47, 72), Color.FromArgb(15, 25, 40), 0f); e.Graphics.FillRectangle(brush, header.ClientRectangle); using var pen = new Pen(Color.FromArgb(255, 158, 58), 3); e.Graphics.DrawLine(pen, 0, header.Height - 2, header.Width, header.Height - 2); };
        var logoPlate = new Panel { Dock = DockStyle.Right, Width = 255, BackColor = Color.White, Padding = new Padding(8), Margin = new Padding(8) };
        var logoPicture = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.White, Image = LoadBrandLogo() };
        logoPlate.Controls.Add(logoPicture);
        header.Controls.Add(logoPlate);
        header.Controls.Add(new Label { Text = "داشبورد مدیریت پشتیبان‌گیری", Dock = DockStyle.Top, Height = 54, Font = PersianFont(26, FontStyle.Bold), ForeColor = Color.White, TextAlign = ContentAlignment.MiddleRight });
        header.Controls.Add(new Label { Text = "صبا ظرف آسیا  |  مرکز کنترل و پایش نسخه‌های پشتیبان", Dock = DockStyle.Top, Height = 36, Font = PersianFont(15), ForeColor = Color.FromArgb(255, 170, 68), TextAlign = ContentAlignment.MiddleRight });
        shell.Controls.Add(header);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 38, BackColor = Color.FromArgb(17, 29, 45) };
        var foot = new LinkLabel { Text = "توسعه و طراحی سامانه مدیریت فناوری اطلاعات صبا ظرف آسیا  •  سید محمد فاطمی  •  www.vip-chef.com", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, LinkColor = Color.FromArgb(255, 177, 75), Font = PersianFont(12), BackColor = footer.BackColor };
        foot.LinkClicked += (_, _) => Process.Start(new ProcessStartInfo("https://www.vip-chef.com") { UseShellExecute = true });
        footer.Controls.Add(foot); shell.Controls.Add(footer);

        var dashboard = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 12, 0, 0), BackColor = Color.FromArgb(11, 18, 32) };
        var topBar = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = Color.Transparent };
        run = Btn("▶  شروع پشتیبان‌گیری"); run.BackColor = Color.FromArgb(255, 164, 56); run.ForeColor = Color.FromArgb(20, 25, 30); run.Font = PersianFont(14, FontStyle.Bold); run.Height = 42; run.Click += async (_, _) => await RunAll(); run.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        var refresh = Btn("⟳  بررسی فضای دیسک"); refresh.Height = 42; refresh.Click += (_, _) => UpdateStorage();
        var open = Btn("📄  گزارش‌ها"); open.Height = 42; open.Click += (_, _) => { Directory.CreateDirectory(configDir); Process.Start("explorer.exe", configDir); };
        var actions = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 470, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        actions.Controls.AddRange(new Control[] { run, refresh, open }); topBar.Controls.Add(actions);
        topBar.Controls.Add(new Label { Text = "نمای کلی سیستم", Dock = DockStyle.Right, Width = 250, Font = PersianFont(18, FontStyle.Bold), ForeColor = Color.FromArgb(255, 167, 61), TextAlign = ContentAlignment.MiddleRight });
        dashboard.Controls.Add(topBar);

        var stats = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 112, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Padding = new Padding(0, 3, 0, 8), BackColor = Color.Transparent };
        stats.Controls.Add(StatCard("وظایف تعریف‌شده", () => settings.Jobs.Count.ToString(), "پیکربندی شده", Color.FromArgb(69, 159, 222)));
        stats.Controls.Add(StatCard("وظایف فعال", () => settings.Jobs.Count(x => x.Enabled).ToString(), "آماده اجرا", Color.FromArgb(68, 193, 142)));
        stats.Controls.Add(StatCard("زمان‌بندی خودکار", () => settings.Jobs.Count(x => x.ScheduleEnabled).ToString(), "دارای برنامه زمانی", Color.FromArgb(255, 170, 68)));
        dashboard.Controls.Add(stats);

        var diskHeader = new Panel { Dock = DockStyle.Top, Height = 42, BackColor = Color.FromArgb(23, 36, 56) };
        diskHeader.Controls.Add(new Label { Text = "فضای ذخیره‌سازی", Dock = DockStyle.Right, Width = 260, TextAlign = ContentAlignment.MiddleRight, Font = PersianFont(16, FontStyle.Bold), ForeColor = Color.White });
        diskHeader.Controls.Add(new Label { Text = "نمایش ظرفیت، فضای اشغال‌شده و فضای آزاد", Dock = DockStyle.Left, Width = 420, TextAlign = ContentAlignment.MiddleLeft, Font = PersianFont(11), ForeColor = Color.Silver });
        storageCards.Dock = DockStyle.Fill; storageCards.AutoScroll = true; storageCards.FlowDirection = FlowDirection.RightToLeft; storageCards.WrapContents = true; storageCards.Padding = new Padding(8); storageCards.BackColor = Color.FromArgb(14, 23, 37);
        var diskPanel = new Panel { Dock = DockStyle.Top, Height = 152, BackColor = Color.FromArgb(14, 23, 37), Padding = new Padding(1) };
        diskPanel.Controls.Add(storageCards); diskPanel.Controls.Add(diskHeader);
        dashboard.Controls.Add(diskPanel);

        var lower = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 0), BackColor = Color.FromArgb(11, 18, 32) };
        var jobPanel = new Panel { Dock = DockStyle.Right, Width = 392, BackColor = Color.FromArgb(23, 36, 56), Padding = new Padding(14) };
        var jobTitle = new Label { Text = "مدیریت وظایف", Dock = DockStyle.Top, Height = 42, Font = PersianFont(18, FontStyle.Bold), ForeColor = Color.FromArgb(255, 170, 68), TextAlign = ContentAlignment.MiddleRight };
        jobs.Dock = DockStyle.Fill; jobs.BackColor = Color.FromArgb(17, 28, 43); jobs.ForeColor = Color.FromArgb(231, 239, 248); jobs.Font = PersianFont(14); jobs.BorderStyle = BorderStyle.FixedSingle;
        var jobButtons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 102, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(2), WrapContents = true };
        var add = Btn("＋  وظیفه جدید"); var edit = Btn("✎  ویرایش"); var delete = Btn("🗑  حذف"); var sched = Btn("◷  زمان‌بندی");
        add.Click += (_, _) => AddJob(); edit.Click += (_, _) => EditJob(); delete.Click += (_, _) => DeleteJob(); sched.Click += (_, _) => EditSchedule();
        jobButtons.Controls.AddRange(new Control[] { add, edit, delete, sched });
        jobPanel.Controls.Add(jobs); jobPanel.Controls.Add(jobButtons); jobPanel.Controls.Add(jobTitle); lower.Controls.Add(jobPanel);

        var logPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(23, 36, 56), Padding = new Padding(14) };
        logPanel.Controls.Add(new Label { Text = "گزارش اجرای عملیات", Dock = DockStyle.Top, Height = 40, Font = PersianFont(17, FontStyle.Bold), ForeColor = Color.White, TextAlign = ContentAlignment.MiddleRight });
        status.Dock = DockStyle.Top; status.Height = 32; status.Font = PersianFont(12); status.ForeColor = Color.LightSkyBlue; status.TextAlign = ContentAlignment.MiddleRight;
        logs.Dock = DockStyle.Fill; logs.Multiline = true; logs.ReadOnly = true; logs.ScrollBars = ScrollBars.Vertical; logs.BackColor = Color.FromArgb(10, 17, 29); logs.ForeColor = Color.FromArgb(193, 213, 230); logs.BorderStyle = BorderStyle.FixedSingle; logs.Font = new Font("Consolas", 9);
        logPanel.Controls.Add(logs); logPanel.Controls.Add(status); lower.Controls.Add(logPanel);
        dashboard.Controls.Add(lower);
        shell.Controls.Add(dashboard);
        Controls.Add(shell);
    }

    private Panel StatCard(string title, Func<string> value, string caption, Color accent)
    {
        var card = new Panel { Width = 236, Height = 96, Margin = new Padding(6), BackColor = Color.FromArgb(23, 36, 56), Padding = new Padding(12) };
        card.Paint += (_, e) => { using var p = new Pen(accent, 3); e.Graphics.DrawLine(p, 0, 0, 0, card.Height - 1); };
        card.Controls.Add(new Label { Text = title, Dock = DockStyle.Top, Height = 25, Font = PersianFont(12), ForeColor = Color.Silver, TextAlign = ContentAlignment.MiddleRight });
        var valueLabel = new Label { Text = value(), Dock = DockStyle.Top, Height = 35, Font = PersianFont(24, FontStyle.Bold), ForeColor = accent, TextAlign = ContentAlignment.MiddleRight }; card.Controls.Add(valueLabel); if (title == "وظایف تعریف‌شده") jobsCountLabel = valueLabel; else if (title == "وظایف فعال") activeCountLabel = valueLabel; else if (title == "زمان‌بندی خودکار") scheduledCountLabel = valueLabel;
        card.Controls.Add(new Label { Text = caption, Dock = DockStyle.Bottom, Height = 20, Font = PersianFont(10), ForeColor = Color.Silver, TextAlign = ContentAlignment.MiddleRight });
        return card;
    }

    private Button Btn(string text) { var b = new Button { Text = text, AutoSize = true, Height = 42, Padding = new Padding(14, 5, 14, 5), BackColor = Color.FromArgb(34, 51, 72), ForeColor = Color.FromArgb(239, 245, 252), FlatStyle = FlatStyle.Flat, Font = PersianFont(13), Margin = new Padding(5), Cursor = Cursors.Hand }; b.FlatAppearance.BorderSize = 0; b.FlatAppearance.MouseOverBackColor = Color.FromArgb(49, 72, 98); b.FlatAppearance.MouseDownBackColor = Color.FromArgb(255, 145, 35); return b; }
    private AppSettings LoadConfig() { try { if (File.Exists(ConfigFile)) return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(ConfigFile)) ?? new(); } catch { } return new(); }
    private void Save() { Directory.CreateDirectory(configDir); File.WriteAllText(ConfigFile, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true })); }
    private BackupJob? Selected() => jobs.SelectedIndex >= 0 && jobs.SelectedIndex < settings.Jobs.Count ? settings.Jobs[jobs.SelectedIndex] : null;
    private void RefreshJobs() { jobs.Items.Clear(); foreach (var j in settings.Jobs) jobs.Items.Add($"{(j.Enabled ? "●" : "○")}  {j.Name}  |  {j.Sources.Count} پوشه  |  نگهداری: {(j.RetentionDays<=0?"نامحدود":j.RetentionDays+" روز")}"); if (jobs.Items.Count > 0) jobs.SelectedIndex = 0; if (jobsCountLabel != null) jobsCountLabel.Text = settings.Jobs.Count.ToString(); if (activeCountLabel != null) activeCountLabel.Text = settings.Jobs.Count(x => x.Enabled).ToString(); if (scheduledCountLabel != null) scheduledCountLabel.Text = settings.Jobs.Count(x => x.ScheduleEnabled).ToString(); }
    private void AddJob() { using var d = new JobEditor(); if (d.ShowDialog(this) == DialogResult.OK) { settings.Jobs.Add(d.Result); Save(); RefreshJobs(); } }
    private void EditJob() { var j = Selected(); if (j == null) { MessageBox.Show("ابتدا یک وظیفه را انتخاب کنید."); return; } using var d = new JobEditor(j); if (d.ShowDialog(this) == DialogResult.OK) { settings.Jobs[jobs.SelectedIndex] = d.Result; Save(); try { TaskSchedule.Apply(d.Result); } catch (Exception ex) { MessageBox.Show(ex.Message); } RefreshJobs(); } }
    private void DeleteJob() { var j = Selected(); if (j == null) { MessageBox.Show("ابتدا وظیفه‌ای را برای حذف انتخاب کنید."); return; } if (MessageBox.Show($"وظیفه «{j.Name}» حذف شود؟\nتنها تنظیمات این وظیفه حذف می‌شود؛ فایل‌های بکاپ قبلی دست‌نخورده باقی می‌مانند.", "تأیید حذف", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes) { TaskSchedule.Remove(j); settings.Jobs.Remove(j); Save(); RefreshJobs(); Write("وظیفه حذف شد: " + j.Name); } }
    private void EditSchedule() { var j = Selected(); if (j == null) return; using var d = new ScheduleEditor(j); if (d.ShowDialog(this) == DialogResult.OK) { j.ScheduleEnabled = d.ScheduleOn; j.ScheduleTime = d.At; j.ScheduleDays = d.Days; Save(); try { TaskSchedule.Apply(j); Write("زمان‌بندی ثبت شد: " + j.Name); } catch (Exception ex) { MessageBox.Show(ex.Message); } } }

    private async Task RunAll() {
        if (busy) return; busy = true; run.Enabled = false;
        try {
            var enabledJobs = settings.Jobs.Where(x => x.Enabled).ToList();
            if (enabledJobs.Count == 0) { status.Text = "هیچ وظیفه فعالی برای اجرا وجود ندارد."; return; }
            int jobIndex = 0;
            foreach (var j in enabledJobs) {
                jobIndex++; status.Text = $"وظیفه {jobIndex} از {enabledJobs.Count} | آماده‌سازی: {j.Name}";
                var r = await Task.Run(() => BackupEngine.Run(j, Write, message => {
                    if (!IsHandleCreated || IsDisposed) return;
                    try { BeginInvoke(new Action(() => status.Text = $"{j.Name} | {message}")); } catch { }
                }));
                Write($"{r.JobName} | {(r.Success ? "موفق" : "ناموفق")} | {r.FilesCopied:N0} فایل | {r.Duration} | {r.Message}");
            }
            status.Text = "اجرای تمام وظایف به پایان رسید.";
        } finally { busy = false; run.Enabled = true; UpdateStorage(); RefreshLogs(); }
    }
    private void UpdateStorage() {
        storageCards.Controls.Clear();
        try {
            foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady)) {
                long total = drive.TotalSize, free = drive.AvailableFreeSpace, used = total - free;
                var card = new DiskCard(drive.Name, drive.DriveType.ToString(), total, used, free) { Width = 300, Height = 102, Margin = new Padding(4) };
                storageCards.Controls.Add(card);
            }
            if (storageCards.Controls.Count == 0) storageCards.Controls.Add(new Label { Text = "درایو آماده‌ای برای نمایش پیدا نشد.", ForeColor = Color.Silver, AutoSize = true });
        } catch (Exception ex) { storageCards.Controls.Add(new Label { Text = "خواندن ظرفیت دیسک ناموفق: " + ex.Message, ForeColor = Color.Salmon, AutoSize = true }); }
    }
    private void Write(string message) { string entry = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + message + Environment.NewLine; try { Directory.CreateDirectory(configDir); File.AppendAllText(LogFile, entry); } catch { } if (IsHandleCreated && !IsDisposed) BeginInvoke(new Action(() => logs.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message + Environment.NewLine))); }
    private void RefreshLogs() { try { logs.Text = File.Exists(LogFile) ? string.Join(Environment.NewLine, File.ReadLines(LogFile).TakeLast(400)) : "گزارشی ثبت نشده است."; } catch { } }

    private static Image? LoadBrandLogo() { try { using var s = typeof(MainForm).Assembly.GetManifestResourceStream("SabaZarfAsiaBackup.assets.vipchef-logo.png"); if (s == null) return null; using var temporary = new Bitmap(s); return new Bitmap(temporary); } catch { return null; } }
    private static Icon CreateBrandIcon() {
        using var bmp = new Bitmap(64, 64); using var g = Graphics.FromImage(bmp); g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Color.White);
        using var logo = LoadBrandLogo(); if (logo != null) { var fit = new Rectangle(3, 17, 58, 30); g.DrawImage(logo, fit); }
        else { using var orange = new SolidBrush(Color.FromArgb(255, 163, 54)); g.FillEllipse(orange, 5, 5, 54, 54); using var white = new SolidBrush(Color.White); g.DrawString("SA", new Font("Arial", 13, FontStyle.Bold), white, 17, 25); }
        return Icon.FromHandle(bmp.GetHicon());
    }
}

public sealed class BrandMark : Panel {
    public BrandMark() { DoubleBuffered = true; }
    protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; var r = ClientRectangle; using var o = new SolidBrush(Color.FromArgb(255, 163, 54)); e.Graphics.FillRoundedRect(o, new Rectangle(2, 2, r.Width - 4, r.Height - 4), 16); using var dark = new SolidBrush(Color.FromArgb(18, 30, 47)); e.Graphics.FillRoundedRect(dark, new Rectangle(15, 29, r.Width - 30, 29), 8); using var white = new SolidBrush(Color.White); e.Graphics.FillRectangle(white, 20, 24, r.Width - 40, 4); e.Graphics.FillRoundedRect(white, new Rectangle(25, 15, r.Width - 50, 6), 3); using var f = new Font("Arial", 12, FontStyle.Bold); e.Graphics.DrawString("SA", f, white, new PointF(19, 35)); }
}
public sealed class DiskCard : Panel {
    private readonly long total, used, free; private readonly string drive, type;
    public DiskCard(string drive, string type, long total, long used, long free) { this.drive=drive; this.type=type; this.total=total; this.used=used; this.free=free; BackColor=Color.FromArgb(23,36,56); }
    protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); e.Graphics.SmoothingMode=SmoothingMode.AntiAlias; var f=new Font("B Nazanin",11); using var white=new SolidBrush(Color.White); using var gray=new SolidBrush(Color.Silver); using var orange=new SolidBrush(Color.FromArgb(255,158,58)); using var track=new SolidBrush(Color.FromArgb(48,64,83)); e.Graphics.DrawString($"{drive}   {type}", new Font("B Nazanin",13,FontStyle.Bold), orange, 8, 6); e.Graphics.DrawString($"اشغال: {Format(used)}   آزاد: {Format(free)}", f, white, 8, 31); e.Graphics.DrawString($"کل ظرفیت: {Format(total)}", f, gray, 8, 52); var bar=new Rectangle(8,78,Width-16,14); e.Graphics.FillRoundedRect(track,bar,6); if(total>0){int w=(int)Math.Max(0,Math.Min(bar.Width,(double)used/total*bar.Width)); if(w>0)e.Graphics.FillRoundedRect(orange,new Rectangle(bar.X,bar.Y,w,bar.Height),6);}}
    private static string Format(long b) { string[] units={"B","KB","MB","GB","TB"}; double v=b; int i=0; while(v>=1024&&i<units.Length-1){v/=1024;i++;}return $"{v:N1} {units[i]}"; }
}
internal static class GraphicsRoundedExtensions {
    public static void FillRoundedRect(this Graphics g, Brush brush, Rectangle r, int radius) { using var p=new GraphicsPath(); int d=radius*2; p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();g.FillPath(brush,p); }
}

public sealed class JobEditor : Form {
    public BackupJob Result; private readonly TextBox name=new(); private readonly TextBox destination=new(); private readonly ListBox sourceList=new(); private readonly CheckBox enabled=new(){Text="این وظیفه فعال باشد",Checked=true,AutoSize=true};
    public JobEditor(BackupJob? job=null) {
        Result=job==null?new BackupJob():new BackupJob{Id=job.Id,Name=job.Name,Sources=new(job.Sources),Destination=job.Destination,Enabled=job.Enabled,ScheduleEnabled=job.ScheduleEnabled,ScheduleTime=job.ScheduleTime,ScheduleDays=job.ScheduleDays,RetentionDays=job.RetentionDays};
        Text="تنظیم وظیفه پشتیبان‌گیری"; Width=760;Height=560;MinimumSize=new Size(680,500);StartPosition=FormStartPosition.CenterParent;BackColor=Color.FromArgb(14,24,39);ForeColor=Color.White;RightToLeft=RightToLeft.Yes;Font=new Font("B Nazanin",12);
        var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(14),ColumnCount=2,RowCount=6};layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,150));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,46));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,52));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,60));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,42));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,54));
        name.Text=Result.Name; AddRow(layout,0,"نام وظیفه",name);
        var sourcePanel=new Panel{Dock=DockStyle.Fill}; sourceList.Dock=DockStyle.Fill; sourceList.BackColor=Color.FromArgb(27,43,62);sourceList.ForeColor=Color.White;sourceList.Font=new Font("B Nazanin",12);sourceList.Items.AddRange(Result.Sources.ToArray()); sourcePanel.Controls.Add(sourceList);
        var sourceBtns=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=48,FlowDirection=FlowDirection.RightToLeft};var choose=Btn("📂 انتخاب پوشه");var remove=Btn("− حذف پوشه انتخاب‌شده");choose.Click+=(_,_)=>PickSource();remove.Click+=(_,_)=>{if(sourceList.SelectedIndex>=0)sourceList.Items.RemoveAt(sourceList.SelectedIndex);};sourceBtns.Controls.AddRange(new Control[]{choose,remove});sourcePanel.Controls.Add(sourceBtns);layout.Controls.Add(new Label{Text="پوشه‌های مورد پشتیبان",AutoSize=true,ForeColor=Color.White,Anchor=AnchorStyles.Left},0,1);layout.Controls.Add(sourcePanel,1,1);
        var destPanel=new Panel{Dock=DockStyle.Fill};destination.Text=Result.Destination;destination.Dock=DockStyle.Fill;destination.ReadOnly=true;destPanel.Controls.Add(destination);var pickDest=Btn("📁 انتخاب محل ذخیره بکاپ");pickDest.Dock=DockStyle.Left;pickDest.Click+=(_,_)=>{using var dlg=new FolderBrowserDialog{Description="محل ذخیره نسخه‌های پشتیبان را انتخاب کنید"};if(dlg.ShowDialog()==DialogResult.OK)destination.Text=dlg.SelectedPath;};destPanel.Controls.Add(pickDest);AddRow(layout,2,"محل ذخیره بکاپ",destPanel);
        var retentionPanel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft,WrapContents=false};
        var retention=new NumericUpDown{Minimum=0,Maximum=3650,Value=Math.Clamp(Result.RetentionDays,0,3650),Width=100,Font=new Font("Tahoma",10),Dock=DockStyle.Right};
        retentionPanel.Controls.Add(retention);
        retentionPanel.Controls.Add(new Label{Text="روز (۰ = نگهداری نامحدود)",AutoSize=true,ForeColor=Color.FromArgb(255,170,68),Font=new Font("B Nazanin",12),Padding=new Padding(6,4,0,0)});
        AddRow(layout,3,"مدت نگهداری",retentionPanel);
        layout.Controls.Add(enabled,1,4);
        var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.LeftToRight};var save=Btn("ذخیره تنظیمات");var cancel=Btn("انصراف");save.Click+=(_,_)=>{var sources=sourceList.Items.Cast<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();if(string.IsNullOrWhiteSpace(name.Text)||sources.Count==0||string.IsNullOrWhiteSpace(destination.Text)){MessageBox.Show("نام وظیفه، حداقل یک پوشه و محل ذخیره لازم است.");return;}Result.Name=name.Text.Trim();Result.Sources=sources;Result.Destination=destination.Text.Trim();Result.Enabled=enabled.Checked;Result.RetentionDays=(int)retention.Value;DialogResult=DialogResult.OK;Close();};cancel.Click+=(_,_)=>{DialogResult=DialogResult.Cancel;Close();};buttons.Controls.AddRange(new Control[]{save,cancel});layout.Controls.Add(buttons,1,5);Controls.Add(layout);
    }
    private void PickSource(){using var dlg=new FolderBrowserDialog{Description="پوشه‌ای را برای پشتیبان‌گیری انتخاب کنید"};if(dlg.ShowDialog()==DialogResult.OK&&!sourceList.Items.Cast<string>().Any(x=>string.Equals(x,dlg.SelectedPath,StringComparison.OrdinalIgnoreCase)))sourceList.Items.Add(dlg.SelectedPath);}
    private void AddRow(TableLayoutPanel g,int row,string title,Control c){g.Controls.Add(new Label{Text=title,AutoSize=true,ForeColor=Color.White,Anchor=AnchorStyles.Left},0,row);c.Dock=DockStyle.Fill;g.Controls.Add(c,1,row);}
    private Button Btn(string t)=>new(){Text=t,AutoSize=true,Height=38,Padding=new Padding(10),BackColor=Color.FromArgb(40,58,82),ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Font=new Font("B Nazanin",11)};
}
public sealed class ScheduleEditor : Form {
    public bool ScheduleOn; public string At; public string Days;
    private static readonly (string code,string label)[] DayChoices={("SAT","شنبه"),("SUN","یکشنبه"),("MON","دوشنبه"),("TUE","سه‌شنبه"),("WED","چهارشنبه"),("THU","پنجشنبه"),("FRI","جمعه")};
    public ScheduleEditor(BackupJob j){
        ScheduleOn=j.ScheduleEnabled;At=j.ScheduleTime;Days=j.ScheduleDays;
        Text="تنظیم زمان‌بندی بکاپ";Width=500;Height=330;MinimumSize=new Size(480,310);StartPosition=FormStartPosition.CenterParent;BackColor=Color.FromArgb(14,24,39);ForeColor=Color.White;RightToLeft=RightToLeft.Yes;
        var enable=new CheckBox{Text="زمان‌بندی خودکار فعال باشد",Checked=ScheduleOn,AutoSize=true,Location=new Point(24,22),ForeColor=Color.White,Font=new Font("B Nazanin",14)};
        var timeLabel=new Label{Text="ساعت اجرا (۲۴ ساعته)",AutoSize=true,Location=new Point(24,68),ForeColor=Color.White,Font=new Font("B Nazanin",12)};
        var t=new TextBox{Text=At,Location=new Point(24,98),Width=120,Font=new Font("Tahoma",11)};
        var daysLabel=new Label{Text="روزهای اجرای بکاپ",AutoSize=true,Location=new Point(24,144),ForeColor=Color.White,Font=new Font("B Nazanin",12)};
        var dayPanel=new FlowLayoutPanel{Location=new Point(20,174),Width=440,Height=54,FlowDirection=FlowDirection.RightToLeft,WrapContents=false};
        var checks=new Dictionary<string,CheckBox>();
        foreach(var d in DayChoices){var cb=new CheckBox{Text=d.label,Tag=d.code,AutoSize=true,Checked=(Days??"").Split(',').Contains(d.code),ForeColor=Color.White,Font=new Font("B Nazanin",11)};checks[d.code]=cb;dayPanel.Controls.Add(cb);}
        var all=new Button{Text="هر روز",Location=new Point(24,234),AutoSize=true,BackColor=Color.FromArgb(40,58,82),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
        all.Click+=(_,_)=>{foreach(var cb in checks.Values)cb.Checked=true;};
        var none=new Button{Text="پاک کردن انتخاب",Location=new Point(115,234),AutoSize=true,BackColor=Color.FromArgb(40,58,82),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
        none.Click+=(_,_)=>{foreach(var cb in checks.Values)cb.Checked=false;};
        var ok=new Button{Text="ذخیره برنامه",Location=new Point(330,234),AutoSize=true,BackColor=Color.FromArgb(255,163,54),ForeColor=Color.FromArgb(18,24,39),FlatStyle=FlatStyle.Flat,Font=new Font("B Nazanin",12,FontStyle.Bold)};
        ok.Click+=(_,_)=>{if(!TimeOnly.TryParse(t.Text,out _)){MessageBox.Show("ساعت را به شکل HH:mm وارد کنید.");return;}var selected=DayChoices.Where(d=>checks[d.code].Checked).Select(d=>d.code).ToList();if(enable.Checked&&selected.Count==0){MessageBox.Show("برای زمان‌بندی فعال، حداقل یک روز انتخاب کنید.");return;}ScheduleOn=enable.Checked;At=TimeOnly.Parse(t.Text).ToString("HH:mm");Days=string.Join(",",selected);DialogResult=DialogResult.OK;Close();};
        Controls.AddRange(new Control[]{enable,timeLabel,t,daysLabel,dayPanel,all,none,ok});
    }
}
