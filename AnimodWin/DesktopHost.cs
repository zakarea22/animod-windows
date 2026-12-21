namespace AnimodWin;

/// <summary>
/// يجد النافذة التي يرسم فيها ويندوز خلفية سطح المكتب (خلف الأيقونات) لنضع الفيديو فيها.
/// الطريقة المعروفة: نرسل الرسالة 0x052C إلى Progman فيُنشئ نافذة WorkerW، ثم نبحث عنها.
/// ويندوز 11 (24H2) غيّر الترتيب فصارت WorkerW ابنة لـ Progman، فنجرّب الطريقتين.
/// </summary>
internal static class DesktopHost
{
    public static IntPtr FindWallpaperWindow()
    {
        IntPtr progman = Native.FindWindow("Progman", null);
        if (progman == IntPtr.Zero) return IntPtr.Zero;

        Native.SendMessageTimeout(progman, 0x052C, IntPtr.Zero, IntPtr.Zero, 0, 1000, out _);

        // الطريقة الكلاسيكية: WorkerW شقيقة تأتي بعد النافذة التي تحمل SHELLDLL_DefView
        IntPtr found = IntPtr.Zero;
        Native.EnumWindows((top, _) =>
        {
            IntPtr shell = Native.FindWindowEx(top, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (shell != IntPtr.Zero)
            {
                found = Native.FindWindowEx(IntPtr.Zero, top, "WorkerW", null);
            }
            return true;
        }, IntPtr.Zero);
        if (found != IntPtr.Zero) return found;

        // ويندوز 11 الحديث: WorkerW ابنة لـ Progman
        IntPtr child = Native.FindWindowEx(progman, IntPtr.Zero, "WorkerW", null);
        if (child != IntPtr.Zero) return child;

        // احتياط أخير
        return progman;
    }
}
