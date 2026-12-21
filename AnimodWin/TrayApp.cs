using System.Drawing.Drawing2D;
using Microsoft.Win32;

namespace AnimodWin;

/// <summary>التطبيق يعيش في أيقونة بجانب الساعة: يشغّل الخلفية، يبدّل الأوضاع، ويراقب الأداء.</summary>
internal sealed class TrayApp : ApplicationContext
{
    private readonly AppSettings _s = AppSettings.Load();
    private readonly MpvPlayer _mpv = new();
    private readonly PowerWatcher _pw = new();
    private readonly NotifyIcon _tray;
    private readonly System.Windows.Forms.Timer _tick = new() { Interval = 1000 };
    private readonly System.Windows.Forms.Timer _sched = new() { Interval = 60_000 };
    private bool? _pausedState;
    private DateTime _lastStart = DateTime.MinValue;
    private SettingsForm? _form;

    public TrayApp()
    {
        _tray = new NotifyIcon
        {
            Icon = MakeIcon(),
            Text = "animod",
            Visible = true,
            ContextMenuStrip = new ContextMenuStrip()
        };
        _tray.ContextMenuStrip.Opening += (_, _) => BuildMenu();
        _tray.DoubleClick += (_, _) => OpenSettings();

        _tick.Tick += (_, _) => OnTick();
        _sched.Tick += (_, _) => ApplySchedule();

        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.DisplaySettingsChanged += (_, _) => Apply();
        SystemEvents.PowerModeChanged += (_, e) => { if (e.Mode == PowerModes.Resume) Apply(); };

        if (!File.Exists(MpvPlayer.MpvPath))
            _tray.ShowBalloonTip(5000, "animod", "mpv\\mpv.exe is missing next to animod.exe.", ToolTipIcon.Error);
        else if (_s.Mods.Count == 0)
            _tray.ShowBalloonTip(4000, "animod", "Right-click the tray icon, then 'Add video as new mod'.", ToolTipIcon.Info);

        ApplySchedule();
        Apply();
        _tick.Start();
        _sched.Start();
    }

    // ------------------------------------------------------------ التشغيل

    private void Apply()
    {
        var mod = _s.Active;
        if (mod == null || string.IsNullOrEmpty(mod.VideoPath))
        {
            _mpv.Stop();
            return;
        }
        IntPtr host = DesktopHost.FindWallpaperWindow();
        _mpv.Start(host, mod.VideoPath, _s.Speed, _s.FillScreen);
        _lastStart = DateTime.UtcNow;
        _pausedState = null; // يُعاد إرسال حالة الإيقاف في أول نبضة
    }

    private void OnTick()
    {
        // حارس: إذا أُغلق mpv (مثلاً أُعيد تشغيل explorer) نعيد تشغيله بعد قليل
        var mod = _s.Active;
        if (mod != null && !_mpv.IsRunning && (DateTime.UtcNow - _lastStart).TotalSeconds > 4 &&
            File.Exists(MpvPlayer.MpvPath))
        {
            Apply();
            return;
        }
        if (!_mpv.IsRunning) return;

        bool want = _pw.ShouldPause(_s);
        if (_pausedState != want)
        {
            _pausedState = want;
            _mpv.SetPaused(want);
        }
    }

    private void OnSessionSwitch(object? sender, SessionSwitchEventArgs e)
    {
        if (e.Reason == SessionSwitchReason.SessionLock) _pw.SessionLocked = true;
        else if (e.Reason == SessionSwitchReason.SessionUnlock) _pw.SessionLocked = false;
    }

    // ------------------------------------------------------------ الأوضاع والجدول

    public void SwitchMod(string id)
    {
        if (_s.ActiveModId == id) return;
        _s.ActiveModId = id;
        _s.Save();
        Apply();
    }

    private void ApplySchedule()
    {
        if (!_s.ScheduleEnabled || _s.DayModId == null || _s.NightModId == null) return;
        int h = DateTime.Now.Hour;
        bool day = _s.DayHour < _s.NightHour
            ? (h >= _s.DayHour && h < _s.NightHour)
            : (h >= _s.DayHour || h < _s.NightHour);
        string target = day ? _s.DayModId : _s.NightModId;
        if (_s.Mods.Any(m => m.Id == target)) SwitchMod(target);
    }

    private void AddModFromFile()
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Choose a video",
            Filter = "Video|*.mp4;*.mkv;*.webm;*.mov;*.avi;*.gif|All files|*.*"
        };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        var mod = new Mod { Name = Path.GetFileNameWithoutExtension(dlg.FileName), VideoPath = dlg.FileName };
        _s.Mods.Add(mod);
        _s.ActiveModId = mod.Id;
        _s.Save();
        Apply();
    }

    // ------------------------------------------------------------ القائمة والإعدادات

    private void BuildMenu()
    {
        var menu = _tray.ContextMenuStrip!;
        menu.Items.Clear();
        menu.Items.Add(new ToolStripMenuItem("animod") { Enabled = false });
        menu.Items.Add(new ToolStripSeparator());
        foreach (var m in _s.Mods)
        {
            var id = m.Id;
            var item = new ToolStripMenuItem(m.Name) { Checked = id == _s.Active?.Id };
            item.Click += (_, _) => SwitchMod(id);
            menu.Items.Add(item);
        }
        if (_s.Mods.Count > 0) menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Add video as new mod...", null, (_, _) => AddModFromFile());
        menu.Items.Add("Settings...", null, (_, _) => OpenSettings());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitApp());
    }

    private void OpenSettings()
    {
        if (_form is { IsDisposed: false }) { _form.Activate(); return; }
        _form = new SettingsForm(_s, onChanged: () =>
        {
            _s.Save();
            SetAutostart(_s.StartWithWindows);
            ApplySchedule();
            Apply();
        });
        _form.Show();
    }

    private static void SetAutostart(bool on)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Run", writable: true);
            if (key == null) return;
            if (on) key.SetValue("animod", $"\"{Environment.ProcessPath}\"");
            else key.DeleteValue("animod", throwOnMissingValue: false);
        }
        catch { }
    }

    private void ExitApp()
    {
        _tick.Stop();
        _sched.Stop();
        SystemEvents.SessionSwitch -= OnSessionSwitch;
        _mpv.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        ExitThread();
    }

    private static Icon MakeIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            using var bg = new SolidBrush(Color.FromArgb(11, 26, 19));
            g.FillEllipse(bg, 0, 0, 31, 31);
            using var font = new Font("Segoe UI", 17f, FontStyle.Bold, GraphicsUnit.Pixel);
            using var fg = new SolidBrush(Color.FromArgb(76, 197, 138));
            var size = g.MeasureString("a", font);
            g.DrawString("a", font, fg, (32 - size.Width) / 2f, (32 - size.Height) / 2f);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }
}
