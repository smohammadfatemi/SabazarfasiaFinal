using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SabaZarfAsiaBackup;


public sealed class MainForm : Form
{
    private const string AppTitle = "SABA ZARF ASIA | BACKUP OPERATIONS";
    private readonly string configDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SabaZarfAsiaBackup");
    private string ConfigFile => Path.Combine(configDir, "settings.json");
    private string LogFile => Path.Combine(configDir, "backup-log.txt");
    private BackupSettings settings = new();
    private readonly Label statusLabel = new();
    private readonly ProgressBar progress = new();
    private readonly TextBox logBox = new();
    private readonly Button runButton = new();
    private readonly Button settingsButton = new();
    private readonly Button openButton = new();
    private bool running;


    public MainForm()
    {
        Text = AppTitle;
        Width = 900;
        Height = 620;
        MinimumSize = new Size(760, 500);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(17, 26, 43);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);
        BuildUi();

        Load += async (_, _) =>
        {
            settings = LoadSettings();
            if (!settings.IsConfigured)
            {
                using var dlg = new SettingsForm(settings);
                if (dlg.ShowDialog(this) != DialogResult.OK)
                {
                    Close();
                    return;
                }
                settings = dlg.Result;
                SaveSettings(settings);
            }
            RefreshLog();
            if (settings.AutoRunOnLaunch)
                await RunBackupAsync();
        };
    }

    private void BuildUi()
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 95, BackColor = Color.FromArgb(24, 38, 59) };
        var title = new Label
        {
            Text = "SABA ZARF ASIA",
            Font = new Font("Segoe UI", 22, FontStyle.Bold),
            ForeColor = Color.FromArgb(255, 153, 40),
            AutoSize = true,
            Location = new Point(24, 14)
        };
        var sub = new Label
        {
            Text = "BACKUP OPERATIONS  •  Created by Sayed Mohammad Fatemi",
            AutoSize = true,
            ForeColor = Color.Gainsboro,
            Location = new Point(28, 57)
        };
        header.Controls.Add(title);
        header.Controls.Add(sub);
        Controls.Add(header);

        statusLabel.Text = "Ready";
        statusLabel.Dock = DockStyle.Top;
        statusLabel.Height = 40;
        statusLabel.Padding = new Padding(24, 12, 0, 0);
        statusLabel.ForeColor = Color.White;

        progress.Dock = DockStyle.Top;
        progress.Height = 24;
        progress.Style = ProgressBarStyle.Continuous;
        progress.Margin = new Padding(20);

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 58,
            Padding = new Padding(18, 8, 8, 8),
            BackColor = BackColor
        };
        runButton.Text = "RUN BACKUP NOW";
        settingsButton.Text = "SETTINGS";
        openButton.Text = "OPEN DESTINATION";
        StyleButton(runButton, true);
        StyleButton(settingsButton);
        StyleButton(openButton);
        runButton.Click += async (_, _) => await RunBackupAsync();
        settingsButton.Click += (_, _) => OpenSettings();
        openButton.Click += (_, _) => OpenDestination();
        actions.Controls.Add(runButton);
        actions.Controls.Add(settingsButton);
        actions.Controls.Add(openButton);

        logBox.Dock = DockStyle.Fill;
        logBox.Multiline = true;
        logBox.ReadOnly = true;
        logBox.ScrollBars = ScrollBars.Vertical;
        logBox.BackColor = Color.FromArgb(10, 17, 29);
        logBox.ForeColor = Color.FromArgb(210, 220, 232);
        logBox.Font = new Font("Consolas", 9.5f);

        Controls.Add(logBox);
        Controls.Add(actions);
        Controls.Add(progress);
        Controls.Add(statusLabel);

        var footer = new Label
        {
            Text = "Backup utility • Existing backups are never deleted",
            Dock = DockStyle.Bottom,
            Height = 28,
            ForeColor = Color.Silver,
            TextAlign = ContentAlignment.MiddleCenter
        };
        Controls.Add(footer);
    }


    private static void StyleButton(Button b, bool primary = false)
    {
        b.AutoSize = true;
        b.Height = 36;
        b.Padding = new Padding(12, 0, 12, 0);
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.BackColor = primary ? Color.FromArgb(255, 153, 40) : Color.FromArgb(39, 57, 82);
        b.ForeColor = primary ? Color.FromArgb(18, 25, 38) : Color.White;
        b.Font = new Font("Segoe UI", 9, FontStyle.Bold);
    }

    private BackupSettings LoadSettings()
    {
        try
        {
            if (File.Exists(ConfigFile))
                return JsonSerializer.Deserialize<BackupSettings>(File.ReadAllText(ConfigFile)) ?? new BackupSettings();
        }
        catch
        {
            Log("Settings file was unreadable; default settings loaded.");
        }
        return new BackupSettings();
    }

    private void SaveSettings(BackupSettings s)
    {
        Directory.CreateDirectory(configDir);
        var temp = ConfigFile + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(s, new JsonSerializerOptions { WriteIndented = true }));
        if (File.Exists(ConfigFile))
            File.Move(temp, ConfigFile, true);
        else
            File.Move(temp, ConfigFile);
    }

    private void OpenSettings()
    {
        using var dlg = new SettingsForm(settings);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            settings = dlg.Result;
            SaveSettings(settings);
            Log("Settings saved.");
        }
    }

    private void OpenDestination()
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(settings.Destination) && Directory.Exists(settings.Destination))
                Process.Start(new ProcessStartInfo(settings.Destination) { UseShellExecute = true });
            else
                MessageBox.Show(this, "Destination folder is not configured or does not exist.");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Open destination error");
        }
    }

    private async Task RunBackupAsync()
    {
        if (running)
        {
            MessageBox.Show(this, "A backup operation is already running.");
            return;
        }
        if (!settings.IsConfigured)
        {
            OpenSettings();
            if (!settings.IsConfigured) return;
        }

        running = true;
        runButton.Enabled = settingsButton.Enabled = false;
        progress.Value = 0;
        progress.Style = ProgressBarStyle.Marquee;
        progress.MarqueeAnimationSpeed = 25;
        statusLabel.Text = "Backup running…";
        bool tadbirOk = false;
        bool sqlOk = false;

        try
        {
            await Task.Run(() =>
            {
                Directory.CreateDirectory(settings.Destination);
                tadbirOk = CopyLatest(settings.TadbirSource, Path.Combine(settings.Destination, "Tadbir-Backup"), "Tadbir");
                sqlOk = CopyLatest(settings.SqlSource, Path.Combine(settings.Destination, "Sql-Backup"), "SQL");
            });

            progress.Style = ProgressBarStyle.Continuous;
            progress.Value = 100;
            if (tadbirOk && sqlOk)
            {
                statusLabel.Text = "Backup completed successfully.";
                Log("Backup run completed successfully.");
            }
            else
            {
                statusLabel.Text = "Backup completed with warnings. Review the log.";
                Log("Backup run finished with warnings; one or more source copy operations did not complete.");
            }
        }
        catch (Exception ex)
        {
            statusLabel.Text = "Backup failed.";
            Log("BACKUP ERROR: " + ex);
            MessageBox.Show(this, ex.Message, "Backup failed");
        }
        finally
        {
            progress.Style = ProgressBarStyle.Continuous;
            progress.Value = 0;
            running = false;
            runButton.Enabled = settingsButton.Enabled = true;
            RefreshLog();
        }
    }

    private bool CopyLatest(string source, string destination, string label)
    {
        if (string.IsNullOrWhiteSpace(source) || !Directory.Exists(source))
        {
            Log($"[{label}] Source missing/unavailable: {source}");
            return false;
        }

        Directory.CreateDirectory(destination);
        FileInfo? file;
        try
        {
            file = new DirectoryInfo(source)
                .EnumerateFiles("*", SearchOption.TopDirectoryOnly)
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .FirstOrDefault();
        }
        catch (Exception ex)
        {
            Log($"[{label}] Source scan failed: {ex.Message}");
            return false;
        }

        if (file == null)
        {
            Log($"[{label}] No files found in source.");
            return false;
        }

        string target = Path.Combine(destination, file.Name);
        if (File.Exists(target))
        {
            if (FilesEqualByHash(file.FullName, target))
            {
                Log($"[{label}] Identical file already exists; skipped: {file.Name}");
                return true;
            }
            target = Path.Combine(destination,
                Path.GetFileNameWithoutExtension(file.Name) + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + Path.GetExtension(file.Name));
        }

        string tempTarget = target + ".partial_" + Guid.NewGuid().ToString("N");
        try
        {
            Log($"[{label}] Copying {file.Name} ({file.Length:N0} bytes)…");
            using (var src = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var dst = new FileStream(tempTarget, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                src.CopyTo(dst);
                dst.Flush(true);
            }

            var copiedInfo = new FileInfo(tempTarget);
            if (copiedInfo.Length != file.Length)
                throw new IOException($"Verification failed for {file.Name}: size mismatch.");
            if (!FilesEqualByHash(file.FullName, tempTarget))
                throw new IOException($"Verification failed for {file.Name}: SHA-256 mismatch.");

            File.Move(tempTarget, target);
            Log($"[{label}] VERIFIED: {Path.GetFileName(target)}");
            return true;
        }
        catch (Exception ex)
        {
            try { if (File.Exists(tempTarget)) File.Delete(tempTarget); } catch { }
            Log($"[{label}] Copy/verification error for {file.Name}: {ex.Message}");
            return false;
        }
    }

    private static bool FilesEqualByHash(string a, string b)
    {
        using var sha = SHA256.Create();
        using var fa = File.OpenRead(a);
        using var fb = File.OpenRead(b);
        byte[] hashA = sha.ComputeHash(fa);
        byte[] hashB = sha.ComputeHash(fb);
        return hashA.SequenceEqual(hashB);
    }

    private void Log(string message)
    {
        string entry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}";
        try
        {
            Directory.CreateDirectory(configDir);
            File.AppendAllText(LogFile, entry);
        }
        catch { /* Logging should not crash the backup UI. */ }

        if (IsHandleCreated && !IsDisposed)
        {
            try
            {
                if (InvokeRequired)
                    BeginInvoke(new Action(() => logBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}")));
                else
                    logBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
            }
            catch { /* The form may be closing. */ }
        }
    }

    private void RefreshLog()
    {
        try
        {
            logBox.Text = File.Exists(LogFile)
                ? string.Join(Environment.NewLine, File.ReadLines(LogFile).TakeLast(500))
                : "No log entries yet.";
            logBox.SelectionStart = logBox.Text.Length;
            logBox.ScrollToCaret();
        }
        catch { }
    }
}


public sealed class BackupSettings
{
    public string TadbirSource { get; set; } = "";
    public string SqlSource { get; set; } = "";
    public string Destination { get; set; } = "";
    public bool AutoRunOnLaunch { get; set; } = true;
    public bool IsConfigured => Directory.Exists(TadbirSource) && Directory.Exists(SqlSource) && !string.IsNullOrWhiteSpace(Destination);
}


public sealed class SettingsForm : Form
{
    public BackupSettings Result { get; private set; }
    private readonly TextBox tadbir = new();
    private readonly TextBox sql = new();
    private readonly TextBox dest = new();
    private readonly CheckBox auto = new()
    {
        Text = "Run backup automatically when application starts",
        Checked = true,
        AutoSize = true,
        ForeColor = Color.White
    };

    public SettingsForm(BackupSettings current)
    {
        Result = new BackupSettings
        {
            TadbirSource = current.TadbirSource,
            SqlSource = current.SqlSource,
            Destination = current.Destination,
            AutoRunOnLaunch = current.AutoRunOnLaunch
        };
        Text = "Backup Settings";
        Width = 680;
        Height = 360;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Color.FromArgb(17, 26, 43);
        ForeColor = Color.White;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 5,
            Padding = new Padding(16),
            BackColor = BackColor
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));

        AddPathRow(layout, 0, "Tadbir source", tadbir, current.TadbirSource);
        AddPathRow(layout, 1, "SQL source", sql, current.SqlSource);
        AddPathRow(layout, 2, "Backup destination", dest, current.Destination);
        layout.Controls.Add(auto, 1, 3);
        auto.Checked = current.AutoRunOnLaunch;

        var save = new Button
        {
            Text = "SAVE SETTINGS",
            Dock = DockStyle.Right,
            Width = 150,
            BackColor = Color.FromArgb(255, 153, 40),
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.Black
        };
        save.Click += (_, _) =>
        {
            if (!Directory.Exists(tadbir.Text) || !Directory.Exists(sql.Text) || string.IsNullOrWhiteSpace(dest.Text))
            {
                MessageBox.Show(this, "Select valid source folders and a destination path.");
                return;
            }
            Result = new BackupSettings
            {
                TadbirSource = tadbir.Text.Trim(),
                SqlSource = sql.Text.Trim(),
                Destination = dest.Text.Trim(),
                AutoRunOnLaunch = auto.Checked
            };
            DialogResult = DialogResult.OK;
            Close();
        };
        layout.Controls.Add(save, 2, 4);
        Controls.Add(layout);
    }

    private void AddPathRow(TableLayoutPanel layout, int row, string label, TextBox box, string value)
    {
        box.Dock = DockStyle.Fill;
        box.Text = value;
        box.BackColor = Color.FromArgb(29, 43, 62);
        box.ForeColor = Color.White;
        var lbl = new Label { Text = label, AutoSize = true, ForeColor = Color.White, Anchor = AnchorStyles.Left };
        var browse = new Button { Text = "Browse…", Dock = DockStyle.Fill };
        browse.Click += (_, _) =>
        {
            using var f = new FolderBrowserDialog
            {
                Description = "Select " + label,
                UseDescriptionForTitle = true,
                SelectedPath = Directory.Exists(box.Text) ? box.Text : Environment.GetFolderPath(Environment.SpecialFolder.MyComputer)
            };
            if (f.ShowDialog(this) == DialogResult.OK)
                box.Text = f.SelectedPath;
        };
        layout.Controls.Add(lbl, 0, row);
        layout.Controls.Add(box, 1, row);
        layout.Controls.Add(browse, 2, row);
    }
}
