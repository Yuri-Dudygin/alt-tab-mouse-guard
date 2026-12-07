// Run .\build.cmd from the repository root to build the executable.
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Drawing;

[assembly: System.Reflection.AssemblyTitle(AltTabMouseGuard.DisplayName)]
[assembly: System.Reflection.AssemblyProduct(AltTabMouseGuard.DisplayName)]

class AltTabMouseGuard : Form
{
    internal const string DisplayName = "alt tab mouse guard";
    const string TrayCounterPrefix = DisplayName + " - cursor jumps blocked: ";
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
    delegate void WinEventProc(IntPtr hook, uint ev, IntPtr hwnd, int obj, int child, uint thread, uint time);
    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint first, uint last, IntPtr module, WinEventProc callback, uint pid, uint thread, uint flags);
    [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr hook);
    [DllImport("user32.dll")] static extern bool ClipCursor(ref RECT rect);
    [DllImport("user32.dll")] static extern bool GetClipCursor(out RECT rect);
    [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint period);
    [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint period);
    [StructLayout(LayoutKind.Sequential)] struct RAWDEVICE { public ushort page, usage; public uint flags; public IntPtr target; }
    [StructLayout(LayoutKind.Sequential)] struct HEADER { public uint type, size; public IntPtr device, param; }
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", SetLastError=true)] static extern bool RegisterRawInputDevices(RAWDEVICE[] d, uint count, uint size);
    [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr h, uint command, IntPtr data, ref uint size, uint headerSize);
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly NotifyIcon tray = new NotifyIcon();
    readonly ContextMenuStrip trayMenu = new ContextMenuStrip();
    IntPtr foreground;
    POINT previous;
    bool havePosition;
    readonly bool smoke;
    POINT anchor;
    long guardUntil;
    int guardRaw;
    long blockedJumps;
    bool guardCounted;
    WinEventProc focusCallback;
    IntPtr focusHook;
    System.Threading.Timer fastTimer;
    int tickPending;
    bool closing, clipped, preciseTimer;
    RECT savedClip, ownClip;
    long guardStarted;
    AltTabMouseGuard(bool smokeTest)
    {
        smoke = smokeTest;
        Text = DisplayName;
        ShowInTaskbar = false;
        InitializeMonitoring();
        trayMenu.Items.Add("Exit", null, delegate { Close(); });
        tray.ContextMenuStrip = trayMenu;
        tray.Icon = SystemIcons.Shield;
        tray.Text = TrayCounterPrefix + "0";
        tray.Visible = true;
    }
    protected override void SetVisibleCore(bool value)
    {
        base.SetVisibleCore(false);
    }
    void InitializeMonitoring()
    {
        var d = new RAWDEVICE { page=1, usage=2, flags=0x100, target=Handle };
        if (!RegisterRawInputDevices(new[] {d}, 1, (uint)Marshal.SizeOf(typeof(RAWDEVICE))))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        focusCallback=delegate { if(!closing) Tick(); };
        focusHook=SetWinEventHook(3,3,IntPtr.Zero,focusCallback,0,0,0);
        preciseTimer=timeBeginPeriod(1)==0;
        fastTimer=new System.Threading.Timer(delegate {
            if(closing || System.Threading.Interlocked.Exchange(ref tickPending,1)!=0) return;
            try { BeginInvoke((MethodInvoker)delegate {
                System.Threading.Interlocked.Exchange(ref tickPending,0);
                if(!closing) Tick();
            }); } catch(InvalidOperationException) { System.Threading.Interlocked.Exchange(ref tickPending,0); }
        },null,1,1);
    }
    void ReleaseClip()
    {
        if(!clipped) return;
        RECT current;
        if(GetClipCursor(out current) && current.Left==ownClip.Left && current.Top==ownClip.Top && current.Right==ownClip.Right && current.Bottom==ownClip.Bottom)
            ClipCursor(ref savedClip);
        clipped=false;
    }
    void ApplyClip()
    {
        if(!clipped && !GetClipCursor(out savedClip)) return;
        POINT before;
        bool displaced=GetCursorPos(out before) && (before.X!=anchor.X || before.Y!=anchor.Y);
        ownClip=new RECT {Left=anchor.X,Top=anchor.Y,Right=anchor.X+1,Bottom=anchor.Y+1};
        if(ClipCursor(ref ownClip)) {
            clipped=true;
            POINT after;
            if(displaced && !guardCounted && GetCursorPos(out after) && after.X==anchor.X && after.Y==anchor.Y) {
                guardCounted=true; blockedJumps++;
                tray.Text=TrayCounterPrefix + blockedJumps;
            }
        }
    }
    void UpdateForeground()
    {
        IntPtr h=GetForegroundWindow(); if(h==foreground) return;
        uint processId;
        string process;
        foreground=h; GetWindowThreadProcessId(h,out processId);
        try { using(var p=Process.GetProcessById((int)processId)) process=p.ProcessName; } catch { process="unknown"; }
        ReleaseClip(); guardUntil=0;
        if(String.Equals(process,"aces",StringComparison.OrdinalIgnoreCase) && havePosition) {
            anchor=previous; guardRaw=0; guardCounted=false; guardStarted=clock.ElapsedMilliseconds; guardUntil=guardStarted+250;
            ApplyClip();
        }
    }
    void Tick()
    {
        UpdateForeground();
        if(clock.ElapsedMilliseconds>=guardUntil) ReleaseClip();
        POINT p;
        if(GetCursorPos(out p)) {
            if(clock.ElapsedMilliseconds<guardUntil && (p.X!=anchor.X || p.Y!=anchor.Y)) {
                bool restored=SetCursorPos(anchor.X,anchor.Y);
                bool readBack=GetCursorPos(out p);
                if(restored && readBack && p.X==anchor.X && p.Y==anchor.Y && !guardCounted) {
                    guardCounted=true; blockedJumps++;
                    tray.Text=TrayCounterPrefix + blockedJumps;
                }
            }
            previous=p; havePosition=true;
        }
        if(clock.ElapsedMilliseconds<guardUntil) ApplyClip();
        if(smoke && clock.ElapsedMilliseconds>1800) trayMenu.Items[0].PerformClick();
    }
    protected override void WndProc(ref Message m)
    {
        if(m.Msg==0xFF && !closing) {
            UpdateForeground();
            if(clock.ElapsedMilliseconds<guardUntil) HandleGuardInput(m.LParam);
        }
        base.WndProc(ref m);
    }
    void HandleGuardInput(IntPtr input)
    {
        const uint inputCommand = 0x10000003; // RID_INPUT
        uint size = 0;
        uint headerSize = (uint)Marshal.SizeOf(typeof(HEADER));
        if (GetRawInputData(input, inputCommand, IntPtr.Zero, ref size, headerSize) != 0 || size < headerSize + 24)
            return;

        IntPtr data = Marshal.AllocHGlobal((int)size);
        try {
            if (GetRawInputData(input, inputCommand, data, ref size, headerSize) != size) return;
            var header = (HEADER)Marshal.PtrToStructure(data, typeof(HEADER));
            if (header.type != 0) return; // RIM_TYPEMOUSE

            IntPtr mouse = IntPtr.Add(data, (int)headerSize);
            int dx = Marshal.ReadInt32(mouse, 12), dy = Marshal.ReadInt32(mouse, 16);
            if (dx == 0 && dy == 0) return;

            bool absolute = (Marshal.ReadInt16(mouse) & 1) != 0;
            guardRaw += (int)Math.Min(100000L, Math.Abs((long)dx) + Math.Abs((long)dy));
            if (clock.ElapsedMilliseconds - guardStarted >= 120 && (guardRaw >= 8 || absolute)) {
                guardUntil = 0;
                ReleaseClip();
            }
        } finally { Marshal.FreeHGlobal(data); }
    }
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        closing=true;
        if(fastTimer!=null) fastTimer.Dispose();
        if(focusHook!=IntPtr.Zero) UnhookWinEvent(focusHook);
        ReleaseClip();
        if(preciseTimer) timeEndPeriod(1);
        tray.Visible=false; tray.Dispose(); trayMenu.Dispose();
        base.OnFormClosed(e);
    }
    [STAThread] static void Main(string[] args)
    {
        System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        try { Application.Run(new AltTabMouseGuard(Array.IndexOf(args,"--smoke")>=0)); }
        catch (Exception ex) {
            var windowsError = ex as System.ComponentModel.Win32Exception;
            string detail = windowsError == null
                ? ex.GetType().Name + " (HRESULT 0x" + Marshal.GetHRForException(ex).ToString("X8") + ")"
                : "Windows error " + windowsError.NativeErrorCode;
            MessageBox.Show("The mouse guard could not continue.\n\n" + detail, DisplayName + " - Error");
            Environment.ExitCode = 1;
        }
    }
}
