namespace AnimodWin;

/// <summary>نافذة الإعدادات: الأوضاع، السرعة، توفير الطاقة، الجدول، والتشغيل مع ويندوز.</summary>
internal sealed class SettingsForm : Form
{
    private readonly AppSettings _s;
    private readonly Action _onChanged;
    private readonly ListBox _list = new() { Height = 110, Dock = DockStyle.Top };
    private readonly NumericUpDown _speed = new() { DecimalPlaces = 2, Minimum = 0.25m, Maximum = 2m, Increment = 0.25m };
    private readonly CheckBox _fill = new() { Text = "Fill screen (crop edges)", AutoSize = true };
    private readonly CheckBox _covered = new() { Text = "Pause when a window covers the desktop (saves power)", AutoSize = true };
    private readonly CheckBox _saver = new() { Text = "Pause on Battery Saver or low battery", AutoSize = true };
    private readonly NumericUpDown _threshold = new() { Minimum = 5, Maximum = 50, Increment = 5 };
    private readonly CheckBox _sched = new() { Text = "Switch mods by time of day", AutoSize = true };
    private readonly ComboBox _dayMod = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
    private readonly ComboBox _nightMod = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
    private readonly NumericUpDown _dayHour = new() { Minimum = 0, Maximum = 23 };
    private readonly NumericUpDown _nightHour = new() { Minimum = 0, Maximum = 23 };
    private readonly CheckBox _autostart = new() { Text = "Start with Windows", AutoSize = true };

    public SettingsForm(AppSettings s, Action onChanged)
    {
        _s = s;
        _onChanged = onChanged;
        Text = "animod - Settings";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(440, 560);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
            WrapContents = false, AutoScroll = true, Padding = new Padding(12)
        };
        Controls.Add(panel);

        panel.Controls.Add(Label("Mods"));
        _list.Width = 400;
        panel.Controls.Add(_list);

        var modButtons = new FlowLayoutPanel { AutoSize = true };
        modButtons.Controls.Add(Button("Rename", RenameMod));
        modButtons.Controls.Add(Button("Change video", ChangeVideo));
        modButtons.Controls.Add(Button("Remove", RemoveMod));
        panel.Controls.Add(modButtons);

        panel.Controls.Add(Label("Video"));
        panel.Controls.Add(Row("Speed", _speed));
        panel.Controls.Add(_fill);

        panel.Controls.Add(Label("Performance"));
        panel.Controls.Add(_covered);
        panel.Controls.Add(_saver);
        panel.Controls.Add(Row("Pause below battery %", _threshold));

        panel.Controls.Add(Label("Schedule"));
        panel.Controls.Add(_sched);
        panel.Controls.Add(Row("Day mod", _dayMod));
        panel.Controls.Add(Row("Day starts (hour)", _dayHour));
        panel.Controls.Add(Row("Night mod", _nightMod));
        panel.Controls.Add(Row("Night starts (hour)", _nightHour));

        panel.Controls.Add(Label("General"));
        panel.Controls.Add(_autostart);

        var ok = Button("Save", () => { Collect(); _onChanged(); });
        ok.Margin = new Padding(3, 14, 3, 3);
        panel.Controls.Add(ok);

        LoadValues();
    }

    private static Label Label(string t) => new()
    {
        Text = t, AutoSize = true, Font = new Font("Segoe UI", 10f, FontStyle.Bold),
        Margin = new Padding(3, 12, 3, 4)
    };

    private static Button Button(string t, Action a)
    {
        var b = new Button { Text = t, AutoSize = true };
        b.Click += (_, _) => a();
        return b;
    }

    private static Control Row(string label, Control c)
    {
        var p = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
        p.Controls.Add(new Label { Text = label, Width = 150, TextAlign = ContentAlignment.MiddleLeft });
        p.Controls.Add(c);
        return p;
    }

    private void LoadValues()
    {
        RefreshMods();
        _speed.Value = (decimal)Math.Clamp(_s.Speed, 0.25, 2.0);
        _fill.Checked = _s.FillScreen;
        _covered.Checked = _s.PauseWhenCovered;
        _saver.Checked = _s.SaverEnabled;
        _threshold.Value = Math.Clamp(_s.SaverThreshold, 5, 50);
        _sched.Checked = _s.ScheduleEnabled;
        _dayHour.Value = Math.Clamp(_s.DayHour, 0, 23);
        _nightHour.Value = Math.Clamp(_s.NightHour, 0, 23);
        _autostart.Checked = _s.StartWithWindows;
    }

    private void RefreshMods()
    {
        _list.Items.Clear();
        _dayMod.Items.Clear();
        _nightMod.Items.Clear();
        foreach (var m in _s.Mods)
        {
            _list.Items.Add(m.Name);
            _dayMod.Items.Add(m.Name);
            _nightMod.Items.Add(m.Name);
        }
        _dayMod.SelectedIndex = Math.Max(0, _s.Mods.FindIndex(m => m.Id == _s.DayModId));
        _nightMod.SelectedIndex = Math.Max(0, _s.Mods.FindIndex(m => m.Id == _s.NightModId));
        if (_s.Mods.Count == 0) { _dayMod.SelectedIndex = -1; _nightMod.SelectedIndex = -1; }
    }

    private void Collect()
    {
        _s.Speed = (double)_speed.Value;
        _s.FillScreen = _fill.Checked;
        _s.PauseWhenCovered = _covered.Checked;
        _s.SaverEnabled = _saver.Checked;
        _s.SaverThreshold = (int)_threshold.Value;
        _s.ScheduleEnabled = _sched.Checked;
        _s.DayHour = (int)_dayHour.Value;
        _s.NightHour = (int)_nightHour.Value;
        _s.StartWithWindows = _autostart.Checked;
        if (_dayMod.SelectedIndex >= 0) _s.DayModId = _s.Mods[_dayMod.SelectedIndex].Id;
        if (_nightMod.SelectedIndex >= 0) _s.NightModId = _s.Mods[_nightMod.SelectedIndex].Id;
    }

    private Mod? Selected => _list.SelectedIndex >= 0 ? _s.Mods[_list.SelectedIndex] : null;

    private void RenameMod()
    {
        var m = Selected;
        if (m == null) return;
        using var f = new Form
        {
            Text = "Rename", ClientSize = new Size(300, 90), StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false
        };
        var box = new TextBox { Left = 12, Top = 12, Width = 276, Text = m.Name };
        var ok = new Button { Text = "OK", Left = 213, Top = 48, DialogResult = DialogResult.OK };
        f.Controls.AddRange(new Control[] { box, ok });
        f.AcceptButton = ok;
        if (f.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(box.Text))
        {
            m.Name = box.Text.Trim();
            Collect();
            RefreshMods();
            _onChanged();
        }
    }

    private void ChangeVideo()
    {
        var m = Selected;
        if (m == null) return;
        using var dlg = new OpenFileDialog { Filter = "Video|*.mp4;*.mkv;*.webm;*.mov;*.avi;*.gif|All files|*.*" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        m.VideoPath = dlg.FileName;
        _onChanged();
    }

    private void RemoveMod()
    {
        var m = Selected;
        if (m == null) return;
        _s.Mods.Remove(m);
        if (_s.ActiveModId == m.Id) _s.ActiveModId = _s.Mods.FirstOrDefault()?.Id;
        if (_s.DayModId == m.Id) _s.DayModId = null;
        if (_s.NightModId == m.Id) _s.NightModId = null;
        RefreshMods();
        _onChanged();
    }
}
