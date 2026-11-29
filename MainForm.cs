using System.Diagnostics;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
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
    private Label digitalClock = new();
    private System.Windows.Forms.Timer clockTimer = new();
    private System.Windows.Forms.Timer reminderTimer = new();
    private Color themeBase = Color.FromArgb(246,249,253), themePanel = Color.White, themeSoft = Color.FromArgb(255,246,232), themeText = Color.FromArgb(45,60,75), themeAccent = Color.FromArgb(255,163,54), themeGreen = Color.FromArgb(44,195,160), themeBlue = Color.FromArgb(68,157,225);

    public MainForm()
    {
        Text = "صبا ظرف آسیا | سامانه مدیریت پشتیبان‌گیری";
        Width = 1180; Height = 780; MinimumSize = new Size(1000, 650);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(250, 252, 255); ForeColor = Color.FromArgb(45,60,75);
        RightToLeft = RightToLeft.Yes; Font = PersianFont(12);
        Icon = CreateBrandIcon();
        Build();
        tray.Icon = CreateBrandIcon(); tray.Text = "سامانه پشتیبان‌گیری صبا ظرف آسیا";
        var menu = new ContextMenuStrip();
        menu.Items.Add("نمایش پنجره", null, (_, _) => RestoreFromTray());
        menu.Items.Add("خروج", null, (_, _) => { tray.Visible = false; Application.Exit(); });
        tray.ContextMenuStrip = menu; tray.DoubleClick += (_, _) => RestoreFromTray();
        Resize += (_, _) => { if (WindowState == FormWindowState.Minimized) { ShowInTaskbar = false; tray.Visible = true; tray.ShowBalloonTip(900, "صبا ظرف آسیا", "سامانه پشتیبان‌گیری در پس‌زمینه فعال است.", ToolTipIcon.Info); } };
        Load += (_, _) => { settings = LoadConfig(); ApplyTheme(settings.ThemeName); RefreshJobs(); RefreshLogs(); UpdateStorage(); UpdateClock(); clockTimer.Interval = 60000; clockTimer.Tick += (_, _) => UpdateClock(); clockTimer.Start(); reminderTimer.Interval=30000; reminderTimer.Tick+=(_,_)=>CheckReminders(); reminderTimer.Start(); };
        FormClosing += (_, _) => tray.Dispose();
    }

    private static Font PersianFont(float size, FontStyle style = FontStyle.Regular)
    {
        try { return new Font("B Nazanin", size, style); } catch { return new Font("Tahoma", size, style); }
    }
    private void RestoreFromTray() { ShowInTaskbar = true; tray.Visible = false; WindowState = FormWindowState.Normal; Show(); Activate(); }

    private void Build()
    {
        var shell = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16), BackColor = Color.FromArgb(246, 249, 253) };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, BackColor = shell.BackColor, Margin = new Padding(0), Padding = new Padding(0) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 104));   // header
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 208));  // storage
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 106));  // statistics
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));   // actions
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));   // work area
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));   // footer

        var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(255, 255, 255), Padding = new Padding(18, 8, 18, 8), Margin = new Padding(0, 0, 0, 8) };
        header.Paint += (_, e) => { using var brush = new LinearGradientBrush(header.ClientRectangle, Color.FromArgb(255, 246, 232), Color.FromArgb(255, 255, 255), 0f); e.Graphics.FillRectangle(brush, header.ClientRectangle); using var pen = new Pen(Color.FromArgb(255, 158, 58), 3); e.Graphics.DrawLine(pen, 0, header.Height - 2, header.Width, header.Height - 2); };
        var logo = new PictureBox { Dock = DockStyle.Right, Width = 250, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent, Image = LoadBrandLogo(), Padding = new Padding(4), BorderStyle = BorderStyle.None };
        var titleStack = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        digitalClock = new Label { Dock = DockStyle.Left, Width = 190, Font = new Font("Segoe UI", 16, FontStyle.Bold), ForeColor = Color.FromArgb(44,195,160), TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.Transparent };
        titleStack.Controls.Add(new Label { Text = "داشبورد مدیریت پشتیبان‌گیری", Dock = DockStyle.Top, Height = 48, Font = PersianFont(24, FontStyle.Bold), ForeColor = Color.FromArgb(45,60,75), TextAlign = ContentAlignment.MiddleRight });
        titleStack.Controls.Add(new Label { Text = "صبا ظرف آسیا  |  مرکز کنترل و پایش نسخه‌های پشتیبان", Dock = DockStyle.Top, Height = 30, Font = PersianFont(14), ForeColor = Color.FromArgb(255, 170, 68), TextAlign = ContentAlignment.MiddleRight });
        header.Controls.Add(titleStack); header.Controls.Add(digitalClock); header.Controls.Add(logo); layout.Controls.Add(header, 0, 0);

        var diskPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(255, 255, 255), Margin = new Padding(0, 0, 0, 8), Padding = new Padding(10, 6, 10, 8) };
        var diskHeader = new Label { Text = "فضای ذخیره‌سازی  |  ظرفیت، فضای مصرف‌شده و فضای آزاد", Dock = DockStyle.Top, Height = 32, Font = PersianFont(15, FontStyle.Bold), ForeColor = Color.FromArgb(255, 170, 68), TextAlign = ContentAlignment.MiddleRight };
        storageCards.Dock = DockStyle.Fill; storageCards.AutoScroll = false; storageCards.FlowDirection = FlowDirection.RightToLeft; storageCards.WrapContents = false; storageCards.Padding = new Padding(2); storageCards.BackColor = diskPanel.BackColor;
        diskPanel.Controls.Add(storageCards); diskPanel.Controls.Add(diskHeader); layout.Controls.Add(diskPanel, 0, 1);

        var stats = new FlowLayoutPanel { Dock = DockStyle.Fill, Height = 100, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Padding = new Padding(0), BackColor = Color.Transparent, Margin = new Padding(0, 0, 0, 4) };
        stats.Controls.Add(StatCard("وظایف تعریف‌شده", () => settings.Jobs.Count.ToString(), "مجموع وظایف", Color.FromArgb(69, 159, 222)));
        stats.Controls.Add(StatCard("وظایف فعال", () => settings.Jobs.Count(x => x.Enabled).ToString(), "آماده اجرا", Color.FromArgb(68, 193, 142)));
        stats.Controls.Add(StatCard("زمان‌بندی خودکار", () => settings.Jobs.Count(x => x.ScheduleEnabled).ToString(), "برنامه‌های زمان‌بندی", Color.FromArgb(255, 170, 68)));
        layout.Controls.Add(stats, 0, 2);

        var actionsBar = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Margin = new Padding(0, 0, 0, 6) };
        run = Btn("▶  شروع پشتیبان‌گیری"); run.BackColor = Color.FromArgb(255, 164, 56); run.ForeColor = Color.FromArgb(20, 25, 30); run.Font = PersianFont(14, FontStyle.Bold); run.Height = 42; run.Click += async (_, _) => await RunAll();
        var refresh = Btn("⟳  بررسی فضای دیسک"); refresh.Height = 42; refresh.Click += (_, _) => UpdateStorage();
        var open = Btn("▤  گزارش‌ها"); open.Height = 42; open.Click += (_, _) => { Directory.CreateDirectory(configDir); Process.Start("explorer.exe", configDir); };
        var email = Btn("✉  تنظیم ایمیل"); email.Height = 42; email.Click += (_, _) => EditEmailSettings();
        var workcenter = Btn("🗒  دفتر کار"); workcenter.Height=42; workcenter.Click+=(_,_)=>OpenWorkCenter();
        var themes = Btn("🎨  پوسته"); themes.Height = 42; themes.Click += (_, _) => ShowThemePicker(themes);
        var restore = Btn("🔓  بازگردانی بکاپ رمزنگاری‌شده"); restore.Height=42; restore.Click += (_,_) => RestoreEncryptedBackup();
        var actionFlow = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 940, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Color.Transparent, Padding = new Padding(0) };
        actionFlow.Controls.AddRange(new Control[] { run, refresh, open, email, workcenter, themes, restore }); actionsBar.Controls.Add(actionFlow);
        var section = new Label { Text = "نمای کلی سیستم", Dock = DockStyle.Left, Width = 250, Font = PersianFont(17, FontStyle.Bold), ForeColor = Color.FromArgb(255, 167, 61), TextAlign = ContentAlignment.MiddleLeft };
        actionsBar.Controls.Add(section); layout.Controls.Add(actionsBar, 0, 3);

        var workArea = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.FromArgb(246, 249, 253), Margin = new Padding(0), Padding = new Padding(0) };
        workArea.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64)); workArea.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
        var logPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(255, 255, 255), Padding = new Padding(10), Margin = new Padding(0, 0, 8, 0) };
        logPanel.Controls.Add(new Label { Text = "گزارش اجرای عملیات", Dock = DockStyle.Top, Height = 36, Font = PersianFont(16, FontStyle.Bold), ForeColor = Color.FromArgb(45,60,75), TextAlign = ContentAlignment.MiddleRight });
        status.Dock = DockStyle.Top; status.Height = 30; status.Font = PersianFont(12); status.ForeColor = Color.LightSkyBlue; status.TextAlign = ContentAlignment.MiddleRight;
        logs.Dock = DockStyle.Fill; logs.Multiline = true; logs.ReadOnly = true; logs.ScrollBars = ScrollBars.Vertical; logs.HideSelection = true; logs.BackColor = Color.FromArgb(248, 250, 253); logs.ForeColor = Color.FromArgb(45,60,75); logs.BorderStyle = BorderStyle.None; logs.Font = new Font("Consolas", 9); logs.HideSelection = true;
        logPanel.Controls.Add(logs); logPanel.Controls.Add(status); workArea.Controls.Add(logPanel, 0, 0);

        var jobPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(255, 255, 255), Padding = new Padding(10), Margin = new Padding(0) };
        jobs.Dock = DockStyle.Fill; jobs.BackColor = Color.FromArgb(248, 250, 253); jobs.ForeColor = Color.FromArgb(45,60,75); jobs.Font = PersianFont(13); jobs.BorderStyle = BorderStyle.FixedSingle;
        var jobTitle = new Label { Text = "مدیریت وظایف", Dock = DockStyle.Top, Height = 36, Font = PersianFont(17, FontStyle.Bold), ForeColor = Color.FromArgb(255, 170, 68), TextAlign = ContentAlignment.MiddleRight };
        var jobButtons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 94, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(2), WrapContents = true };
        var add = Btn("＋ وظیفه جدید"); var edit = Btn("✎ ویرایش"); var delete = Btn("⌫ حذف"); var sched = Btn("◷ زمان‌بندی");
        add.Click += (_, _) => AddJob(); edit.Click += (_, _) => EditJob(); delete.Click += (_, _) => DeleteJob(); sched.Click += (_, _) => EditSchedule();
        jobButtons.Controls.AddRange(new Control[] { add, edit, delete, sched }); jobPanel.Controls.Add(jobs); jobPanel.Controls.Add(jobButtons); jobPanel.Controls.Add(jobTitle); workArea.Controls.Add(jobPanel, 1, 0);
        layout.Controls.Add(workArea, 0, 4);

        var footer = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(245, 249, 253), Margin = new Padding(0) };
        var foot = new LinkLabel { Text = "توسعه و طراحی سامانه مدیریت فناوری اطلاعات صبا ظرف آسیا  •  www.vip-chef.com", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, LinkColor = Color.FromArgb(235, 126, 24), Font = PersianFont(11), BackColor = footer.BackColor };
        foot.LinkClicked += (_, _) => Process.Start(new ProcessStartInfo("https://www.vip-chef.com") { UseShellExecute = true }); footer.Controls.Add(foot); layout.Controls.Add(footer, 0, 5);

        shell.Controls.Add(layout); Controls.Add(shell);
    }

    private Panel StatCard(string title, Func<string> value, string caption, Color accent)
    {
        var card = new Panel { Width = 236, Height = 96, Margin = new Padding(6), BackColor = Color.FromArgb(255, 255, 255), Padding = new Padding(12) };
        card.Paint += (_, e) => { using var p = new Pen(accent, 3); e.Graphics.DrawLine(p, 0, 0, 0, card.Height - 1); };
        card.Controls.Add(new Label { Text = title, Dock = DockStyle.Top, Height = 25, Font = PersianFont(12), ForeColor = Color.FromArgb(90,105,120), TextAlign = ContentAlignment.MiddleRight });
        var valueLabel = new Label { Text = value(), Dock = DockStyle.Top, Height = 35, Font = PersianFont(24, FontStyle.Bold), ForeColor = accent, TextAlign = ContentAlignment.MiddleRight }; card.Controls.Add(valueLabel); if (title == "وظایف تعریف‌شده") jobsCountLabel = valueLabel; else if (title == "وظایف فعال") activeCountLabel = valueLabel; else if (title == "زمان‌بندی خودکار") scheduledCountLabel = valueLabel;
        card.Controls.Add(new Label { Text = caption, Dock = DockStyle.Bottom, Height = 20, Font = PersianFont(10), ForeColor = Color.FromArgb(120,135,150), TextAlign = ContentAlignment.MiddleRight });
        return card;
    }

    private Button Btn(string text) { var b = new Button { Text = text, AutoSize = true, Height = 42, Padding = new Padding(14, 5, 14, 5), BackColor = Color.FromArgb(255, 238, 219), ForeColor = Color.FromArgb(45, 60, 75), FlatStyle = FlatStyle.Flat, Font = PersianFont(13), Margin = new Padding(5), Cursor = Cursors.Hand }; b.FlatAppearance.BorderSize = 0; b.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 224, 190); b.FlatAppearance.MouseDownBackColor = Color.FromArgb(255, 145, 35); return b; }
    private AppSettings LoadConfig() { try { if (File.Exists(ConfigFile)) return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(ConfigFile)) ?? new(); } catch { } return new(); }
    private void Save() { Directory.CreateDirectory(configDir); File.WriteAllText(ConfigFile, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true })); }
    private BackupJob? Selected() => jobs.SelectedIndex >= 0 && jobs.SelectedIndex < settings.Jobs.Count ? settings.Jobs[jobs.SelectedIndex] : null;
    private void RefreshJobs() { jobs.Items.Clear(); foreach (var j in settings.Jobs) jobs.Items.Add($"{(j.Enabled ? "●" : "○")}  {j.Name}  |  {j.Sources.Count} پوشه  |  نگهداری: {(j.RetentionDays<=0?"نامحدود":j.RetentionDays+" روز")}"); if (jobs.Items.Count > 0) jobs.SelectedIndex = 0; if (jobsCountLabel != null) jobsCountLabel.Text = settings.Jobs.Count.ToString(); if (activeCountLabel != null) activeCountLabel.Text = settings.Jobs.Count(x => x.Enabled).ToString(); if (scheduledCountLabel != null) scheduledCountLabel.Text = settings.Jobs.Count(x => x.ScheduleEnabled).ToString(); }
    private void AddJob() { using var d = new JobEditor(); if (d.ShowDialog(this) == DialogResult.OK) { settings.Jobs.Add(d.Result); Save(); RefreshJobs(); } }
    private void EditJob() { var j = Selected(); if (j == null) { MessageBox.Show("ابتدا یک وظیفه را انتخاب کنید."); return; } using var d = new JobEditor(j); if (d.ShowDialog(this) == DialogResult.OK) { settings.Jobs[jobs.SelectedIndex] = d.Result; Save(); try { TaskSchedule.Apply(d.Result); } catch (Exception ex) { MessageBox.Show(ex.Message); } RefreshJobs(); } }
    private void DeleteJob() { var j = Selected(); if (j == null) { MessageBox.Show("ابتدا وظیفه‌ای را برای حذف انتخاب کنید."); return; } if (MessageBox.Show($"وظیفه «{j.Name}» حذف شود؟\n تنها تنظیمات این وظیفه حذف می‌شود؛ فایل‌های بکاپ قبلی دست‌نخورده باقی می‌مانند.",  "تأیید حذف", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes) { TaskSchedule.Remove(j); settings.Jobs.Remove(j); Save(); RefreshJobs(); Write("وظیفه حذف شد: " + j.Name); } }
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
                if ((r.Success && settings.Email.NotifySuccess) || (!r.Success && settings.Email.NotifyFailure)) await SendBackupNotice(r);
            }
            status.Text = "اجرای تمام وظایف به پایان رسید.";
        } finally { busy = false; run.Enabled = true; UpdateStorage(); RefreshLogs(); }
    }

    private void EditEmailSettings() {
        using var editor = new EmailSettingsEditor(settings.Email);
        if (editor.ShowDialog(this) == DialogResult.OK) { settings.Email = editor.Result; Save(); Write("تنظیمات اعلان ایمیلی ذخیره شد."); }
    }
    private static byte[] ProtectPassword(string password) => ProtectedData.Protect(System.Text.Encoding.UTF8.GetBytes(password), null, DataProtectionScope.CurrentUser);
    private static string UnprotectPassword(string encrypted) {
        if (string.IsNullOrWhiteSpace(encrypted)) return "";
        try { return System.Text.Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(encrypted), null, DataProtectionScope.CurrentUser)); } catch { return ""; }
    }
    private async Task SendBackupNotice(RunResult r) {
        try { await SendMail(settings.Email, $"بکاپ {(r.Success ? "موفق" : "ناموفق")} - {r.JobName}", $"وظیفه: {r.JobName}\nوضعیت: {(r.Success ? "موفق" : "ناموفق")}\nتعداد فایل: {r.FilesCopied:N0}\nمدت: {r.Duration}\nپیام: {r.Message}\nمسیر: {r.TargetFolder}\nزمان: {DateTime.Now}"); Write("اعلان ایمیلی ارسال شد."); }
        catch (Exception ex) { Write("ارسال اعلان ایمیلی ناموفق: " + ex.Message); }
    }
    private static async Task SendMail(EmailSettings cfg, string subject, string body) {
        if (string.IsNullOrWhiteSpace(cfg.SmtpHost) || string.IsNullOrWhiteSpace(cfg.FromAddress) || string.IsNullOrWhiteSpace(cfg.ToAddress)) throw new InvalidOperationException("تنظیمات SMTP یا آدرس فرستنده/گیرنده کامل نیست.");
        using var message = new MailMessage { From = new MailAddress(cfg.FromAddress, cfg.FromName), Subject = subject, Body = body, IsBodyHtml = false };
        message.To.Add(cfg.ToAddress);
        using var client = new SmtpClient(cfg.SmtpHost, cfg.SmtpPort) { EnableSsl = cfg.EnableSsl, DeliveryMethod = SmtpDeliveryMethod.Network, Timeout = 15000 };
        if (!string.IsNullOrWhiteSpace(cfg.Username)) client.Credentials = new NetworkCredential(cfg.Username, UnprotectPassword(cfg.ProtectedPassword));
        await client.SendMailAsync(message);
    }



    private void RestoreEncryptedBackup(){
        using var sourceDlg=new FolderBrowserDialog{Description="پوشه بکاپ رمزنگاری‌شده را انتخاب کنید"};
        if(sourceDlg.ShowDialog()!=DialogResult.OK)return;
        using var destDlg=new FolderBrowserDialog{Description="پوشه مقصد بازگردانی را انتخاب کنید"};
        if(destDlg.ShowDialog()!=DialogResult.OK)return;
        using var passDlg=new EncryptionPasswordDialog();
        if(passDlg.ShowDialog()!=DialogResult.OK)return;
        string password=passDlg.Password;int restored=0;var failures=new List<string>();
        try{
          foreach(string file in Directory.EnumerateFiles(sourceDlg.SelectedPath,"*.szaenc",SearchOption.AllDirectories)){
            string rel=Path.GetRelativePath(sourceDlg.SelectedPath,file);string relOut=rel[..^".szaenc".Length];string output=Path.Combine(destDlg.SelectedPath,relOut);Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            try{EncryptedBackup.DecryptFile(file,output,password);restored++;}catch(Exception ex){failures.Add(rel+": "+ex.Message);}
          }
          MessageBox.Show($"بازگردانی {restored:N0} فایل انجام شد.\nخطاها: {failures.Count:N0}","بازگردانی بکاپ",MessageBoxButtons.OK,failures.Count>0?MessageBoxIcon.Warning:MessageBoxIcon.Information);
          if(failures.Count>0)File.AppendAllLines(LogFile,failures.Select(x=>DateTime.Now+" | RESTORE | "+x));
        }catch(Exception ex){MessageBox.Show("بازگردانی ناموفق: "+ex.Message);}
    }


    private void OpenWorkCenter(){if(!settings.WorkCenter.AdminEnabled){MessageBox.Show("این بخش در تنظیمات مدیر غیرفعال است.");return;}using var f=new WorkCenterForm(settings.WorkCenter,Save);f.ShowDialog(this);RefreshJobs();}
    private void CheckReminders(){
      var wc=settings.WorkCenter;if(!wc.RemindersEnabled)return;var now=DateTime.Now;
      foreach(var note in wc.Notes.Where(n=>n.ReminderEnabled&&!n.Completed&&n.ReminderAt<=now&&(n.LastReminderDate==null||n.LastReminderDate.Value.Date!=now.Date)).ToList()){
       note.LastReminderDate=now;
       if(!note.RepeatDaily)note.ReminderEnabled=false;
       Save();
       WorkCenterForm.Play(note.Sound);
       try{tray.Visible=true;tray.ShowBalloonTip(10000,"یادآوری: "+note.Title,note.Body,ToolTipIcon.Info);}catch{}
       if(WindowState!=FormWindowState.Minimized)MessageBox.Show(this,note.Body,"یادآوری: "+note.Title,MessageBoxButtons.OK,MessageBoxIcon.Information);
      }
    }

    private void UpdateClock() {
        if (digitalClock == null || digitalClock.IsDisposed) return;
        var now = DateTime.Now;
        try { var culture = new System.Globalization.CultureInfo("fa-IR"); digitalClock.Text = now.ToString("HH:mm") + "  |  " + now.ToString("ddd، dd MMMM", culture); }
        catch { digitalClock.Text = now.ToString("HH:mm") + Environment.NewLine + now.ToString("dd MMM yyyy"); }
    }
    private void ShowThemePicker(Control anchor) {
        var menu = new ContextMenuStrip { Font = PersianFont(12), RightToLeft = RightToLeft.Yes };
        menu.Items.Add("روشن و سفید", null, (_,_) => ChangeTheme("Bright"));
        menu.Items.Add("شاد و رنگی", null, (_,_) => ChangeTheme("Vivid"));
        menu.Items.Add("نعناعی", null, (_,_) => ChangeTheme("Mint"));
        menu.Items.Add("هلویی", null, (_,_) => ChangeTheme("Peach"));
        menu.Items.Add("یاسی", null, (_,_) => ChangeTheme("Lavender"));
        menu.Show(anchor, new Point(0,anchor.Height));
    }
    private void ChangeTheme(string theme) { settings.ThemeName = theme; Save(); ApplyTheme(theme); }
    private void ApplyTheme(string theme) {
        switch(theme) {
            case "Vivid": themeBase=Color.FromArgb(255,250,240); themePanel=Color.White; themeSoft=Color.FromArgb(255,236,214); themeText=Color.FromArgb(62,58,74); themeAccent=Color.FromArgb(255,133,45); themeGreen=Color.FromArgb(36,190,150); themeBlue=Color.FromArgb(64,145,230); break;
            case "Mint": themeBase=Color.FromArgb(239,252,248); themePanel=Color.White; themeSoft=Color.FromArgb(219,246,235); themeText=Color.FromArgb(42,75,68); themeAccent=Color.FromArgb(255,150,58); themeGreen=Color.FromArgb(34,170,130); themeBlue=Color.FromArgb(58,145,205); break;
            case "Peach": themeBase=Color.FromArgb(255,247,241); themePanel=Color.White; themeSoft=Color.FromArgb(255,229,209); themeText=Color.FromArgb(86,58,43); themeAccent=Color.FromArgb(255,137,54); themeGreen=Color.FromArgb(45,185,155); themeBlue=Color.FromArgb(74,150,220); break;
            case "Lavender": themeBase=Color.FromArgb(248,246,255); themePanel=Color.White; themeSoft=Color.FromArgb(237,230,255); themeText=Color.FromArgb(65,58,90); themeAccent=Color.FromArgb(255,148,58); themeGreen=Color.FromArgb(54,182,151); themeBlue=Color.FromArgb(110,125,225); break;
            default: themeBase=Color.FromArgb(246,249,253); themePanel=Color.White; themeSoft=Color.FromArgb(255,246,232); themeText=Color.FromArgb(45,60,75); themeAccent=Color.FromArgb(255,163,54); themeGreen=Color.FromArgb(44,195,160); themeBlue=Color.FromArgb(68,157,225); break;
        }
        BackColor=themeBase; foreach(Control c in Controls) ApplyThemeTo(c); Invalidate(true);
    }
    private void ApplyThemeTo(Control c) {
        if(c is TableLayoutPanel || c is Panel || c is FlowLayoutPanel) { if(c.BackColor!=Color.Transparent) c.BackColor=themeBase; }
        if(c is ListBox) { c.BackColor=themeSoft; c.ForeColor=themeText; }
        if(c is TextBox) { c.BackColor=themeBase; c.ForeColor=themeText; }
        if(c is Label) { if(c.ForeColor==Color.FromArgb(45,60,75) || c.ForeColor==Color.White || c.ForeColor==Color.LightSkyBlue)c.ForeColor=themeText; }
        if(c is Button b && b.Text.Contains("شروع")) { b.BackColor=themeAccent; b.ForeColor=Color.White; }
        foreach(Control child in c.Controls) ApplyThemeTo(child);
    }

    private void UpdateStorage() {
        storageCards.Controls.Clear();
        try {
            foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady)) {
                long total = drive.TotalSize, free = drive.AvailableFreeSpace, used = total - free;
                var card = new DiskCard(drive.Name, drive.DriveType.ToString(), total, used, free) { Height = 140, Margin = new Padding(4) };
                storageCards.Controls.Add(card);
                card.Width = Math.Max(220, (storageCards.ClientSize.Width - 24) / Math.Min(4, Math.Max(1, DriveInfo.GetDrives().Count(d => d.IsReady))));
            }
            if (storageCards.Controls.Count == 0) storageCards.Controls.Add(new Label { Text = "درایو آماده‌ای برای نمایش پیدا نشد.", ForeColor = Color.FromArgb(120,135,150), AutoSize = true });
        } catch (Exception ex) { storageCards.Controls.Add(new Label { Text = "خواندن ظرفیت دیسک ناموفق: " + ex.Message, ForeColor = Color.Salmon, AutoSize = true }); }
        storageCards.PerformLayout();
    }
    private void Write(string message) { string entry = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + message + Environment.NewLine; try { Directory.CreateDirectory(configDir); File.AppendAllText(LogFile, entry); } catch { } if (IsHandleCreated && !IsDisposed) BeginInvoke(new Action(() => logs.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message + Environment.NewLine))); }
    private void RefreshLogs() { try { logs.Text = File.Exists(LogFile) ? string.Join(Environment.NewLine, File.ReadLines(LogFile).TakeLast(400)) : "گزارشی ثبت نشده است."; logs.SelectionStart = logs.TextLength; logs.SelectionLength = 0; } catch { } }

    private static Image? LoadBrandLogo() { try { using var s = typeof(MainForm).Assembly.GetManifestResourceStream("SabaZarfAsiaBackup.assets.vipchef-logo.png"); if (s == null) return null; using var temporary = new Bitmap(s); return new Bitmap(temporary); } catch { return null; } }
    private static Icon CreateBrandIcon() {
        using var bmp = new Bitmap(64, 64); using var g = Graphics.FromImage(bmp); g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Color.FromArgb(45,60,75));
        using var logo = LoadBrandLogo(); if (logo != null) { var fit = new Rectangle(3, 17, 58, 30); g.DrawImage(logo, fit); }
        else { using var orange = new SolidBrush(Color.FromArgb(255, 163, 54)); g.FillEllipse(orange, 5, 5, 54, 54); using var white = new SolidBrush(Color.FromArgb(45,60,75)); g.DrawString("SA", new Font("Arial", 13, FontStyle.Bold), white, 17, 25); }
        return Icon.FromHandle(bmp.GetHicon());
    }
}

public sealed class BrandMark : Panel {
    public BrandMark() { DoubleBuffered = true; }
    protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; var r = ClientRectangle; using var o = new SolidBrush(Color.FromArgb(255, 163, 54)); e.Graphics.FillRoundedRect(o, new Rectangle(2, 2, r.Width - 4, r.Height - 4), 16); using var dark = new SolidBrush(Color.FromArgb(18, 30, 47)); e.Graphics.FillRoundedRect(dark, new Rectangle(15, 29, r.Width - 30, 29), 8); using var white = new SolidBrush(Color.FromArgb(45,60,75)); e.Graphics.FillRectangle(white, 20, 24, r.Width - 40, 4); e.Graphics.FillRoundedRect(white, new Rectangle(25, 15, r.Width - 50, 6), 3); using var f = new Font("Arial", 12, FontStyle.Bold); e.Graphics.DrawString("SA", f, white, new PointF(19, 35)); }
}
public sealed class DiskCard : Panel {
    private readonly long total, used, free; private readonly string drive, type;
    public DiskCard(string drive, string type, long total, long used, long free) {
        this.drive=drive; this.type=type; this.total=total; this.used=used; this.free=free;
        BackColor=Color.FromArgb(255,255,255); DoubleBuffered=true; Padding=new Padding(6);
    }
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e); var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias;
        float ratio=total>0?(float)Math.Clamp((double)used/total,0,1):0f; int pct=(int)Math.Round(ratio*100);
        using var usedBrush=new SolidBrush(Color.FromArgb(255,166,57));
        using var freeBrush=new SolidBrush(Color.FromArgb(50,205,183));
        using var ringBack=new SolidBrush(Color.FromArgb(232,241,248));
        using var inner=new SolidBrush(Color.FromArgb(255,255,255));
        using var titleBrush=new SolidBrush(Color.FromArgb(255,188,105));
        using var mainBrush=new SolidBrush(Color.FromArgb(50,70,90));
        using var softBrush=new SolidBrush(Color.FromArgb(100,120,140));
        using var titleFont=new Font("Segoe UI",11,FontStyle.Bold);
        using var bodyFont=new Font("B Nazanin",11);
        using var percentFont=new Font("Segoe UI",12,FontStyle.Bold);
        int d=Math.Min(70,Math.Max(58,Height-24)); var circle=new Rectangle(Width-d-10,Math.Max(5,(Height-d)/2),d,d);
        g.FillEllipse(ringBack,circle);
        if(ratio>0)g.FillPie(usedBrush,circle,-90,360*ratio);
        if(ratio<1)g.FillPie(freeBrush,circle,-90+360*ratio,360*(1-ratio));
        int inset=12; var hole=new Rectangle(circle.X+inset,circle.Y+inset,circle.Width-inset*2,circle.Height-inset*2);g.FillEllipse(inner,hole);
        var sf=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
        g.DrawString(pct+"%",percentFont,mainBrush,hole,sf);
        int tx=10,tw=Math.Max(90,circle.X-tx-10);
        g.DrawString(drive.TrimEnd('\\')+"  "+type,titleFont,titleBrush,new RectangleF(tx,8,tw,24));
        g.DrawString("مصرف‌شده  "+Format(used),bodyFont,mainBrush,new RectangleF(tx,35,tw,22));
        g.DrawString("فضای آزاد  "+Format(free),bodyFont,freeBrush,new RectangleF(tx,58,tw,22));
        g.DrawString("ظرفیت کل  "+Format(total),bodyFont,softBrush,new RectangleF(tx,81,tw,22));
    }
    private static string Format(long b) { string[] units={"B","KB","MB","GB","TB"}; double v=b; int i=0; while(v>=1024&&i<units.Length-1){v/=1024;i++;}return $"{v:N1} {units[i]}"; }
}
internal static class GraphicsRoundedExtensions {
    public static void FillRoundedRect(this Graphics g, Brush brush, Rectangle r, int radius) { using var p=new GraphicsPath(); int d=radius*2; p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();g.FillPath(brush,p); }
}

public sealed class JobEditor : Form {
    private static string UnprotectPasswordSafe(string protectedValue){try{return EncryptedBackup.UnprotectPassword(protectedValue);}catch{return "";}}
    public BackupJob Result; private readonly TextBox name=new(); private readonly TextBox destination=new(); private readonly ListBox sourceList=new(); private readonly CheckBox enabled=new(){Text="این وظیفه فعال باشد",Checked=true,AutoSize=true}; private readonly CheckBox encrypt=new(){Text="رمزنگاری فایل‌های بکاپ با AES-256-GCM",AutoSize=true}; private readonly TextBox encryptionPassword=new(){UseSystemPasswordChar=true,Width=260};
    public JobEditor(BackupJob? job=null) {
        Result=job==null?new BackupJob():new BackupJob{Id=job.Id,Name=job.Name,Sources=new(job.Sources),Destination=job.Destination,Enabled=job.Enabled,ScheduleEnabled=job.ScheduleEnabled,ScheduleTime=job.ScheduleTime,ScheduleDays=job.ScheduleDays,RetentionDays=job.RetentionDays,EncryptionEnabled=job.EncryptionEnabled,EncryptedPassword=job.EncryptedPassword};
        Text="تنظیم وظیفه پشتیبان‌گیری"; Width=760;Height=560;MinimumSize=new Size(680,500);StartPosition=FormStartPosition.CenterParent;BackColor=Color.FromArgb(250,252,255);ForeColor=Color.FromArgb(45,60,75);RightToLeft=RightToLeft.Yes;Font=new Font("B Nazanin",12);
        var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(14),ColumnCount=2,RowCount=7};layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,150));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,46));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,52));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,60));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,42));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,54));
        name.Text=Result.Name; AddRow(layout,0,"نام وظیفه",name);
        var sourcePanel=new Panel{Dock=DockStyle.Fill}; sourceList.Dock=DockStyle.Fill; sourceList.BackColor=Color.FromArgb(255,255,255);sourceList.ForeColor=Color.FromArgb(45,60,75);sourceList.Font=new Font("B Nazanin",12);sourceList.Items.AddRange(Result.Sources.ToArray()); sourcePanel.Controls.Add(sourceList);
        var sourceBtns=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=48,FlowDirection=FlowDirection.RightToLeft};var choose=Btn("📂 انتخاب پوشه");var remove=Btn("− حذف پوشه انتخاب‌شده");choose.Click+=(_,_)=>PickSource();remove.Click+=(_,_)=>{if(sourceList.SelectedIndex>=0)sourceList.Items.RemoveAt(sourceList.SelectedIndex);};sourceBtns.Controls.AddRange(new Control[]{choose,remove});sourcePanel.Controls.Add(sourceBtns);layout.Controls.Add(new Label{Text="پوشه‌های مورد پشتیبان",AutoSize=true,ForeColor=Color.FromArgb(45,60,75),Anchor=AnchorStyles.Left},0,1);layout.Controls.Add(sourcePanel,1,1);
        var destPanel=new Panel{Dock=DockStyle.Fill};destination.Text=Result.Destination;destination.Dock=DockStyle.Fill;destination.ReadOnly=true;destPanel.Controls.Add(destination);var pickDest=Btn("📁 انتخاب محل ذخیره بکاپ");pickDest.Dock=DockStyle.Left;pickDest.Click+=(_,_)=>{using var dlg=new FolderBrowserDialog{Description="محل ذخیره نسخه‌های پشتیبان را انتخاب کنید"};if(dlg.ShowDialog()==DialogResult.OK)destination.Text=dlg.SelectedPath;};destPanel.Controls.Add(pickDest);AddRow(layout,2,"محل ذخیره بکاپ",destPanel);
        var retentionPanel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft,WrapContents=false};
        var retention=new NumericUpDown{Minimum=0,Maximum=3650,Value=Math.Clamp(Result.RetentionDays,0,3650),Width=100,Font=new Font("Tahoma",10),Dock=DockStyle.Right};
        retentionPanel.Controls.Add(retention);
        retentionPanel.Controls.Add(new Label{Text="روز (۰ = نگهداری نامحدود)",AutoSize=true,ForeColor=Color.FromArgb(255,170,68),Font=new Font("B Nazanin",12),Padding=new Padding(6,4,0,0)});
        AddRow(layout,3,"مدت نگهداری",retentionPanel);
        layout.Controls.Add(enabled,1,4);
        var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.LeftToRight};var save=Btn("ذخیره تنظیمات");var cancel=Btn("انصراف");save.Click+=(_,_)=>{var sources=sourceList.Items.Cast<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();if(string.IsNullOrWhiteSpace(name.Text)||sources.Count==0||string.IsNullOrWhiteSpace(destination.Text)){MessageBox.Show("نام وظیفه، حداقل یک پوشه و محل ذخیره لازم است.");return;}Result.Name=name.Text.Trim();Result.Sources=sources;Result.Destination=destination.Text.Trim();Result.Enabled=enabled.Checked;Result.RetentionDays=(int)retention.Value;Result.EncryptionEnabled=encrypt.Checked;Result.EncryptedPassword=encrypt.Checked?EncryptedBackup.ProtectPassword(encryptionPassword.Text):"";if(encrypt.Checked&&string.IsNullOrWhiteSpace(encryptionPassword.Text)){MessageBox.Show("برای رمزنگاری، یک رمز قوی تعیین کنید.");return;}DialogResult=DialogResult.OK;Close();};cancel.Click+=(_,_)=>{DialogResult=DialogResult.Cancel;Close();};buttons.Controls.AddRange(new Control[]{save,cancel});layout.Controls.Add(buttons,1,6);Controls.Add(layout);
    }
    private void PickSource(){using var dlg=new FolderBrowserDialog{Description="پوشه‌ای را برای پشتیبان‌گیری انتخاب کنید"};if(dlg.ShowDialog()==DialogResult.OK&&!sourceList.Items.Cast<string>().Any(x=>string.Equals(x,dlg.SelectedPath,StringComparison.OrdinalIgnoreCase)))sourceList.Items.Add(dlg.SelectedPath);}
    private void AddRow(TableLayoutPanel g,int row,string title,Control c){g.Controls.Add(new Label{Text=title,AutoSize=true,ForeColor=Color.FromArgb(45,60,75),Anchor=AnchorStyles.Left},0,row);c.Dock=DockStyle.Fill;g.Controls.Add(c,1,row);}
    private Button Btn(string t)=>new(){Text=t,AutoSize=true,Height=38,Padding=new Padding(10),BackColor=Color.FromArgb(255,237,217),ForeColor=Color.FromArgb(45,60,75),FlatStyle=FlatStyle.Flat,Font=new Font("B Nazanin",11)};
}

public sealed class EncryptionPasswordDialog:Form{
 public string Password=>field.Text;
 private readonly TextBox field=new(){UseSystemPasswordChar=true,Width=280};
 public EncryptionPasswordDialog(){Text="رمز بازگردانی بکاپ";Width=400;Height=160;StartPosition=FormStartPosition.CenterParent;RightToLeft=RightToLeft.Yes;BackColor=Color.White;var label=new Label{Text="رمز فایل‌های بکاپ را وارد کنید",AutoSize=true,Location=new Point(18,18)};field.Location=new Point(18,48);var ok=new Button{Text="بازگردانی",Location=new Point(210,88),DialogResult=DialogResult.OK};var cancel=new Button{Text="انصراف",Location=new Point(290,88),DialogResult=DialogResult.Cancel};Controls.AddRange(new Control[]{label,field,ok,cancel});AcceptButton=ok;CancelButton=cancel;}
}

public sealed class ScheduleEditor : Form {
    public bool ScheduleOn; public string At = string.Empty; public string Days = string.Empty;
    private static readonly (string code,string label)[] DayChoices={("SAT","شنبه"),("SUN","یکشنبه"),("MON","دوشنبه"),("TUE","سه‌شنبه"),("WED","چهارشنبه"),("THU","پنجشنبه"),("FRI","جمعه")};
    public ScheduleEditor(BackupJob j){
        ScheduleOn=j.ScheduleEnabled;At=j.ScheduleTime;Days=j.ScheduleDays;
        Text="تنظیم زمان‌بندی بکاپ";Width=500;Height=330;MinimumSize= new Size(480,310);StartPosition=FormStartPosition.CenterParent;BackColor=Color.FromArgb(250,252,255);ForeColor=Color.FromArgb(45,60,75);RightToLeft=RightToLeft.Yes;
        var enable=new CheckBox{Text="زمان‌بندی خودکار فعال باشد",Checked=ScheduleOn,AutoSize=true,Location=new Point(24,22),ForeColor=Color.FromArgb(45,60,75),Font=new Font("B Nazanin",14)};
        var timeLabel=new Label{Text="ساعت اجرا (۲۴ ساعته)",AutoSize=true,Location=new Point(24,68),ForeColor=Color.FromArgb(45,60,75),Font=new Font("B Nazanin",12)};
        var t=new TextBox{Text=At,Location=new Point(24,98),Width=120,Font=new Font("Tahoma",11)};
        var daysLabel=new Label{Text="روزهای اجرای بکاپ",AutoSize=true,Location=new Point(24,144),ForeColor=Color.FromArgb(45,60,75),Font=new Font("B Nazanin",12)};
        var dayPanel=new FlowLayoutPanel{Location=new Point(20,174),Width=440,Height=54,FlowDirection=FlowDirection.RightToLeft,WrapContents=false};
        var checks=new Dictionary<string,CheckBox>();
        foreach(var d in DayChoices){var cb=new CheckBox{Text=d.label,Tag=d.code,AutoSize=true,Checked=(Days??"").Split(',').Contains(d.code),ForeColor=Color.FromArgb(45,60,75),Font=new Font("B Nazanin",11)};checks[d.code]=cb;dayPanel.Controls.Add(cb);}
        var all=new Button{Text="هر روز",Location=new Point(24,234),AutoSize=true,BackColor=Color.FromArgb(255,237,217),ForeColor=Color.FromArgb(45,60,75),FlatStyle=FlatStyle.Flat};
        all.Click+=(_,_)=>{foreach(var cb in checks.Values)cb.Checked=true;};
        var none=new Button{Text="پاک کردن انتخاب",Location=new Point(115,234),AutoSize=true,BackColor=Color.FromArgb(255,237,217),ForeColor=Color.FromArgb(45,60,75),FlatStyle=FlatStyle.Flat};
        none.Click+=(_,_)=>{foreach(var cb in checks.Values)cb.Checked=false;};
        var ok=new Button{Text="ذخیره برنامه",Location=new Point(330,234),AutoSize=true,BackColor=Color.FromArgb(255,163,54),ForeColor=Color.FromArgb(18,24,39),FlatStyle=FlatStyle.Flat,Font=new Font("B Nazanin",12,FontStyle.Bold)};
        ok.Click+=(_,_)=>{if(!TimeOnly.TryParse(t.Text,out _)){MessageBox.Show("ساعت را به شکل HH:mm وارد کنید.");return;}var selected=DayChoices.Where(d=>checks[d.code].Checked).Select(d=>d.code).ToList();if(enable.Checked&&selected.Count==0){MessageBox.Show("برای زمان‌بندی فعال، حداقل یک روز انتخاب کنید.");return;}ScheduleOn=enable.Checked;At=TimeOnly.Parse(t.Text).ToString("HH:mm");Days=string.Join(",",selected);DialogResult=DialogResult.OK;Close();};
        Controls.AddRange(new Control[]{enable,timeLabel,t,daysLabel,dayPanel,all,none,ok});
    }
}


public sealed class EmailSettingsEditor : Form {
    public EmailSettings Result { get; private set; }
    private readonly TextBox host=new(), port=new(), username=new(), password=new(), from=new(), fromName=new(), to=new();
    private readonly CheckBox ssl=new(){Text="اتصال امن TLS/SSL",Checked=true,AutoSize=true}, success=new(){Text="ایمیل پس از بکاپ موفق",AutoSize=true}, failure=new(){Text="ایمیل هنگام شکست بکاپ",AutoSize=true,Checked=true};
    public EmailSettingsEditor(EmailSettings current) {
        Result=new EmailSettings{SmtpHost=current.SmtpHost,SmtpPort=current.SmtpPort,EnableSsl=current.EnableSsl,Username=current.Username,ProtectedPassword=current.ProtectedPassword,FromAddress=current.FromAddress,FromName=current.FromName,ToAddress=current.ToAddress,NotifySuccess=current.NotifySuccess,NotifyFailure=current.NotifyFailure};
        Text="تنظیم اعلان ایمیلی بکاپ"; Width=660; Height=590; MinimumSize=new Size(620,560); StartPosition=FormStartPosition.CenterParent; BackColor=Color.White; ForeColor=Color.FromArgb(48,64,80); RightToLeft=RightToLeft.Yes; Font=new Font("B Nazanin",13);
        host.Text=Result.SmtpHost;port.Text=Result.SmtpPort.ToString();username.Text=Result.Username;password.Text=Decrypt(Result.ProtectedPassword);from.Text=Result.FromAddress;fromName.Text=Result.FromName;to.Text=Result.ToAddress;ssl.Checked=Result.EnableSsl;success.Checked=Result.NotifySuccess;failure.Checked=Result.NotifyFailure;
        var grid=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(18),ColumnCount=2,RowCount=10,BackColor=Color.White};grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,160));grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        for(int i=0;i<8;i++)grid.RowStyles.Add(new RowStyle(SizeType.Absolute,42));grid.RowStyles.Add(new RowStyle(SizeType.Absolute,50));grid.RowStyles.Add(new RowStyle(SizeType.Absolute,62));
        AddRow(grid,0,"سرور SMTP",host,"smtp.example.com");AddRow(grid,1,"پورت",port,"587");AddRow(grid,2,"نام کاربری",username,"");password.UseSystemPasswordChar=true;AddRow(grid,3,"رمز عبور",password,"");
        AddRow(grid,4,"ایمیل فرستنده",from,"");AddRow(grid,5,"نام فرستنده",fromName,"صبا ظرف آسیا");AddRow(grid,6,"ایمیل گیرنده",to,"");grid.Controls.Add(ssl,1,7);
        var checks=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft};checks.Controls.AddRange(new Control[]{success,failure});grid.Controls.Add(checks,1,8);
        var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.LeftToRight};var save=new Button{Text="ذخیره",Width=110,Height=38,BackColor=Color.FromArgb(255,167,65),ForeColor=Color.FromArgb(50,60,70),FlatStyle=FlatStyle.Flat};var test=new Button{Text="ارسال ایمیل آزمایشی",Width=180,Height=38,BackColor=Color.FromArgb(50,190,165),ForeColor=Color.FromArgb(45,60,75),FlatStyle=FlatStyle.Flat};var cancel=new Button{Text="انصراف",Width=100,Height=38,BackColor=Color.FromArgb(235,240,245),ForeColor=Color.FromArgb(60,70,80),FlatStyle=FlatStyle.Flat};
        save.Click+=(_,_)=>SaveAndClose();cancel.Click+=(_,_)=>Close();test.Click+=async(_,_)=>await TestSend();buttons.Controls.AddRange(new Control[]{save,test,cancel});grid.Controls.Add(buttons,1,9);Controls.Add(grid);
    }
    private void AddRow(TableLayoutPanel grid,int row,string title,TextBox field,string placeholder){field.Dock=DockStyle.Fill;field.Font=new Font("Segoe UI",10);field.PlaceholderText=placeholder;grid.Controls.Add(new Label{Text=title,AutoSize=true,ForeColor=Color.FromArgb(64,82,100),Anchor=AnchorStyles.Left},0,row);grid.Controls.Add(field,1,row);}
    private EmailSettings Read(){return new EmailSettings{SmtpHost=host.Text.Trim(),SmtpPort=int.TryParse(port.Text,out var p)?p:587,EnableSsl=ssl.Checked,Username=username.Text.Trim(),ProtectedPassword=Protect(password.Text),FromAddress=from.Text.Trim(),FromName=fromName.Text.Trim(),ToAddress=to.Text.Trim(),NotifySuccess=success.Checked,NotifyFailure=failure.Checked};}
    private void SaveAndClose(){var e=Read();if(string.IsNullOrWhiteSpace(e.SmtpHost)||e.SmtpPort<1||e.SmtpPort>65535||!e.FromAddress.Contains("@")||!e.ToAddress.Contains("@")){MessageBox.Show("سرور، پورت و آدرس فرستنده و گیرنده را معتبر وارد کنید.");return;}Result=e;DialogResult=DialogResult.OK;Close();}
    private async Task TestSend(){var e=Read();if(string.IsNullOrWhiteSpace(e.SmtpHost)||!e.FromAddress.Contains("@")||!e.ToAddress.Contains("@")){MessageBox.Show("ابتدا سرور SMTP و ایمیل فرستنده/گیرنده را کامل کنید.");return;}try{using var msg=new MailMessage{From=new MailAddress(e.FromAddress,e.FromName)};msg.To.Add(e.ToAddress);msg.Subject="آزمایش اعلان بکاپ صبا ظرف آسیا";msg.Body="این پیام برای بررسی تنظیمات ارسال ایمیل سامانه پشتیبان‌گیری ارسال شده است.";using var smtp=new SmtpClient(e.SmtpHost,e.SmtpPort){EnableSsl=e.EnableSsl,Timeout=15000};if(!string.IsNullOrWhiteSpace(e.Username))smtp.Credentials=new NetworkCredential(e.Username,Decrypt(e.ProtectedPassword));await smtp.SendMailAsync(msg);MessageBox.Show("ایمیل آزمایشی با موفقیت ارسال شد.");}catch(Exception ex){MessageBox.Show("ارسال آزمایشی ناموفق بود:\\n"+ex.Message,"خطای SMTP",MessageBoxButtons.OK,MessageBoxIcon.Error);}}
    private static string Protect(string p){if(string.IsNullOrEmpty(p))return "";try{return Convert.ToBase64String(ProtectedData.Protect(System.Text.Encoding.UTF8.GetBytes(p),null,DataProtectionScope.CurrentUser));}catch{return p;}}
    private static string Decrypt(string p){if(string.IsNullOrEmpty(p))return "";try{return System.Text.Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(p),null,DataProtectionScope.CurrentUser));}catch{return p;}}
}
