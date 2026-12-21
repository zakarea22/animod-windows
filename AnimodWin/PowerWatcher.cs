namespace AnimodWin;

/// <summary>يقرّر هل يجب إيقاف الفيديو الآن (نافذة تغطي الشاشة، توفير بطارية، قفل الجلسة).</summary>
internal sealed class PowerWatcher
{
    public bool SessionLocked { get; set; }

    /// <summary>هل نافذة أمامية تغطي سطح المكتب كله (ملء الشاشة أو مكبّرة)؟</summary>
    public static bool DesktopCovered()
    {
        IntPtr fg = Native.GetForegroundWindow();
        if (fg == IntPtr.Zero || !Native.IsWindowVisible(fg) || Native.IsIconic(fg)) return false;

        string cls = Native.ClassOf(fg);
        // سطح المكتب وشريط المهام ليسا تغطية
        if (cls is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd"
            or "SHELLDLL_DefView" or "TopLevelWindowForOverflowXamlIsland") return false;

        Native.GetWindowThreadProcessId(fg, out uint pid);
        if (pid == Environment.ProcessId) return false;

        if (!Native.GetWindowRect(fg, out var r)) return false;
        var screen = Screen.FromHandle(fg);
        var wa = screen.WorkingArea;
        // نسمح بهامش صغير لحدود النافذة المكبّرة
        const int m = 8;
        bool covers = r.Left <= wa.Left + m && r.Top <= wa.Top + m &&
                      r.Right >= wa.Right - m && r.Bottom >= wa.Bottom - m;
        return covers;
    }

    public static bool BatteryLow(AppSettings s)
    {
        if (!s.SaverEnabled) return false;
        if (!Native.GetSystemPowerStatus(out var p)) return false;
        if (p.SystemStatusFlag == 1) return true;                 // توفير البطارية مفعّل في ويندوز
        if (p.ACLineStatus == 1) return false;                    // موصول بالشاحن
        if (p.BatteryLifePercent == 255) return false;            // لا بطارية (حاسوب مكتبي)
        return p.BatteryLifePercent <= s.SaverThreshold;
    }

    public bool ShouldPause(AppSettings s)
    {
        if (SessionLocked) return true;
        if (BatteryLow(s)) return true;
        if (s.PauseWhenCovered && DesktopCovered()) return true;
        return false;
    }
}
