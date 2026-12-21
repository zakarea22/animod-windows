using System.Diagnostics;
using System.IO.Pipes;
using System.Text;

namespace AnimodWin;

/// <summary>
/// يشغّل mpv داخل نافذة الخلفية. mpv يفك الفيديو بكرت الشاشة (hwdec) ولا يحمّله كله في الرام.
/// الإيقاف المؤقت والسرعة عبر أنبوب IPC دون إعادة تشغيل.
/// </summary>
internal sealed class MpvPlayer : IDisposable
{
    private const string PipeName = "animod-mpv";
    private Process? _proc;
    private bool _disposed;

    public bool IsRunning => _proc is { HasExited: false };

    public static string MpvPath => Path.Combine(AppContext.BaseDirectory, "mpv", "mpv.exe");

    public bool Start(IntPtr parentHwnd, string video, double speed, bool fill)
    {
        Stop();
        if (!File.Exists(MpvPath) || !File.Exists(video) || parentHwnd == IntPtr.Zero) return false;

        var args = new StringBuilder();
        args.Append($"--wid={parentHwnd.ToInt64()} ");
        args.Append("--no-audio --loop-file=inf --no-osc --no-input-default-bindings --no-input-cursor ");
        args.Append("--osd-level=0 --really-quiet --force-window=yes --no-border ");
        args.Append("--hwdec=auto-safe --vo=gpu --framedrop=vo --cache=no ");
        args.Append(fill ? "--panscan=1.0 " : "--panscan=0 ");
        args.Append($"--speed={speed.ToString(System.Globalization.CultureInfo.InvariantCulture)} ");
        args.Append($"--input-ipc-server=\\\\.\\pipe\\{PipeName} ");
        args.Append($"\"{video}\"");

        try
        {
            _proc = Process.Start(new ProcessStartInfo
            {
                FileName = MpvPath,
                Arguments = args.ToString(),
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            });
            return _proc != null;
        }
        catch
        {
            _proc = null;
            return false;
        }
    }

    private void Send(string json)
    {
        if (!IsRunning) return;
        try
        {
            using var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
            pipe.Connect(300);
            var bytes = Encoding.UTF8.GetBytes(json + "\n");
            pipe.Write(bytes, 0, bytes.Length);
            pipe.Flush();
        }
        catch { /* mpv لم يجهز بعد أو أُغلق */ }
    }

    public void SetPaused(bool paused) =>
        Send($"{{\"command\":[\"set_property\",\"pause\",{(paused ? "true" : "false")}]}}");

    public void SetSpeed(double speed) =>
        Send($"{{\"command\":[\"set_property\",\"speed\",{speed.ToString(System.Globalization.CultureInfo.InvariantCulture)}]}}");

    public void Stop()
    {
        try
        {
            if (_proc is { HasExited: false }) { _proc.Kill(true); _proc.WaitForExit(1500); }
        }
        catch { }
        _proc?.Dispose();
        _proc = null;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Stop();
    }
}
