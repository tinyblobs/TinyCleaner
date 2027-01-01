// TinyCleaner: one click throws out everything that can go.
//
//   HiBit Uninstaller   registry, junk files (both tabs) and empty folders, every box ticked
//   Disk Cleanup        every box ticked, which includes the Recycle Bin and Windows.old
//   Folders             Downloads, %TEMP%, Windows\Temp, SoftwareDistribution\Download, Prefetch
//
// Nothing is backed up, so nothing can be undone.
//
// HiBit has a hands-free mode: "/RCLEAN CLOSE" scans, cleans and closes by itself. Its
// windows are parked off screen meanwhile. It gets settings of its own, which are thrown
// away afterwards along with the backups it makes, so the HiBit you use yourself keeps
// its settings. Without HiBit next to this program, only the other two parts run.
//
// Nothing runs unless the window is open. TinyCleaner.log says what each part did.
//
// Build: build.cmd, which uses the compiler that comes with Windows.
// Remove: delete this folder and the shortcut on the desktop.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("TinyCleaner")]
[assembly: System.Reflection.AssemblyProduct("TinyCleaner")]
[assembly: System.Reflection.AssemblyVersion("1.0.0"), System.Reflection.AssemblyFileVersion("1.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]  // allows very long paths

// The mascot: the body and jelly springs of the other Tiny apps, as a recycle bin.
class Blob
{
    static readonly Color Ink = Color.FromArgb(20, 42, 88);
    // Curves on a 100 x 100 grid. His feet rest at (50, 91), the bin opens at y 42.5
    // and the lid hinges on the right end of that line.
    const float HingeX = 74.9f, HingeY = 42.5f;
    static readonly float[] Body = { 25.1f, 42.5f, 18.8f, 49.5f, 15, 60, 16, 74, 17, 88, 31, 91, 50, 91, 69, 91, 83, 88, 84, 74, 85, 60, 81.2f, 49.5f, 74.9f, 42.5f };
    static readonly float[] Dome = { 25.1f, 42.5f, 31.5f, 35.5f, 40.5f, 32, 50, 32, 59.5f, 32, 68.5f, 35.5f, 74.9f, 42.5f };
    static readonly float[] Front = { 74.9f, 42.5f, 74.9f, 45.3f, 63.7f, 47.5f, 50, 47.5f, 36.3f, 47.5f, 25.1f, 45.3f, 25.1f, 42.5f };
    static readonly float[] Back = { 25.1f, 42.5f, 25.1f, 39.7f, 36.3f, 37.5f, 50, 37.5f, 63.7f, 37.5f, 74.9f, 39.7f, 74.9f, 42.5f };
    static readonly float[] Handle = { 43, 34, 43, 27.5f, 57, 27.5f, 57, 34 };  // straight lines

    class Junk { public int Kind; public float Time, X, Spin; }
    class Spark { public float Time, Life, X, Y, Size, Spin; }  // X and Y are how far it flies

    float stretch, stretchSpeed, lean, leanSpeed, lid, lidSpeed, turn, turnSpeed;
    readonly List<Junk> falling = new List<Junk>();
    readonly List<Spark> sparks = new List<Spark>();
    public bool Moving, Happy, Blink, Busy;
    public float EyeX, EyeY, LidWanted;  // the lid is shut at 0 and wide open at 1.75

    public static float Limit(float v, float most) { return Math.Max(-most, Math.Min(most, v)); }

    public void Open()
    {
        stretch = -0.22f;
        lid = 0.7f;
        Kick(0, 1.8f);
    }

    public void Kick(float up, float side)
    {
        stretchSpeed = Limit(stretchSpeed + up, 6);
        leanSpeed = Limit(leanSpeed + side, 5);
        Moving = true;
    }

    public void Lid(float open) { LidWanted = open; Moving = true; }

    public void Feed(Random dice)
    {
        falling.Add(new Junk { Kind = dice.Next(3), X = dice.Next(20, 62), Spin = dice.Next(-260, 260) });
        Moving = true;
    }

    // Stars that fly out from behind him, up and to the sides.
    public void Sparkle(Random dice, int count)
    {
        int first = dice.Next(count);  // a random side, or they would all go left when only a few fit
        for (int i = 0; i < count && sparks.Count < 12; i++)
        {
            double way = (180 + 220 * ((i + first) % count + dice.NextDouble()) / count - 20) * Math.PI / 180;  // spread evenly
            float far = dice.Next(48, 84);
            sparks.Add(new Spark { Life = dice.Next(80, 135) / 100f, X = far * (float)Math.Cos(way), Y = far * 0.85f * (float)Math.Sin(way), Size = dice.Next(30, 78) / 10f, Spin = dice.Next(-220, 220) });
        }
        Moving = true;
    }

    static PointF Place(Junk j) { return new PointF(j.X + (50 - j.X) * j.Time, -32 + 80 * j.Time * j.Time); }

    // He watches the next thing that falls in.
    public bool Watch()
    {
        if (falling.Count == 0) return false;
        var p = Place(falling[0]);
        EyeX = Limit((p.X - 50) * 0.45f, 12);
        EyeY = Limit((p.Y - 63) * 0.16f, 9);
        return true;
    }

    public void Step(float seconds)
    {
        for (int i = falling.Count - 1; i >= 0; i--)
            if ((falling[i].Time += seconds / 0.75f) >= 1)
            {
                Kick(-1.7f, falling[i].X < 41 ? 0.8f : -0.8f);  // gulp
                falling.RemoveAt(i);
            }
        for (int i = sparks.Count - 1; i >= 0; i--)
            if ((sparks[i].Time += seconds / sparks[i].Life) >= 1) sparks.RemoveAt(i);
        for (; seconds > 0; seconds -= 0.008f)
        {
            float t = Math.Min(seconds, 0.008f);
            stretchSpeed += (-260 * stretch - 9 * stretchSpeed) * t;
            stretch = Limit(stretch + stretchSpeed * t, 0.3f);
            leanSpeed += (-170 * lean - 6.5f * leanSpeed) * t;
            lean = Limit(lean + leanSpeed * t, 0.3f);
            lidSpeed += (170 * (LidWanted - lid) - 12 * lidSpeed) * t;
            lid += lidSpeed * t;
            if (lid < 0)  // it claps shut and bounces
            {
                lid = 0;
                if (lidSpeed < -3) Kick(-0.9f, 0);
                lidSpeed *= -0.3f;
            }
            turnSpeed += ((Busy ? 5 : 0) - turnSpeed) * 3 * t;
            turn += turnSpeed * t;
        }
        if (Busy || falling.Count + sparks.Count > 0) return;
        if (Math.Abs(stretch) + Math.Abs(lean) + Math.Abs(lid - LidWanted) < 0.004f &&
            Math.Abs(stretchSpeed) + Math.Abs(leanSpeed) + Math.Abs(lidSpeed) + turnSpeed < 0.06f)
        {
            stretch = stretchSpeed = lean = leanSpeed = lidSpeed = turnSpeed = 0;
            lid = LidWanted;
            Moving = false;
        }
    }

    // Where a point of the resting blob is right now.
    PointF At(float x, float y)
    {
        float up = (91 - y) / 60;
        return new PointF(50 + (x - 50) * (1 - 0.6f * stretch) + lean * 40 * up * up, 91 - (91 - y) * (1 + stretch));
    }
    PointF[] Shape(float[] p, float open)
    {
        var to = new PointF[p.Length / 2];
        double c = Math.Cos(open), n = Math.Sin(open);
        for (int i = 0; i < to.Length; i++)
        {
            float x = p[2 * i] - HingeX, y = p[2 * i + 1] - HingeY;
            to[i] = At((float)(HingeX + x * c - y * n), (float)(HingeY + x * n + y * c));
        }
        return to;
    }

    static Pen Line(Color c, float width)
    {
        return new Pen(c, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
    }
    static void Dot(Graphics g, Color c, PointF p, float rx, float ry)
    {
        using (var b = new SolidBrush(c)) g.FillEllipse(b, p.X - rx, p.Y - ry, 2 * rx, 2 * ry);
    }
    static void Curve(Graphics g, float width, PointF p, float rx, float ry, float from, float sweep)
    {
        using (var pen = Line(Ink, width)) g.DrawArc(pen, p.X - rx, p.Y - ry, 2 * rx, 2 * ry, from, sweep);
    }
    // Closed shape from two runs of curves, shaded from top to bottom.
    static void Fill(Graphics g, PointF[] a, PointF[] b, float top, float bottom, Color light, Color dark)
    {
        using (var path = new GraphicsPath())
        using (var fill = new LinearGradientBrush(new PointF(0, top), new PointF(0, bottom), light, dark) { WrapMode = WrapMode.TileFlipXY })
        {
            path.AddBeziers(a);
            path.AddBeziers(b);
            path.CloseFigure();
            g.FillPath(fill, path);
        }
    }

    public void Draw(Graphics g, float x, float y, float size, bool small)
    {
        var before = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TranslateTransform(x, y);
        g.ScaleTransform(size / 100, size / 100);

        foreach (var k in sparks)
        {
            float left = 1 - k.Time, way = 1 - left * left * left;  // fast at first, then it hangs and drops a little
            Star(g, 50 + k.X * way, 58 + k.Y * way + 20 * k.Time * k.Time, k.Size * Math.Min(1, left * 1.8f), k.Spin * way);
        }
        PointF[] front = Shape(Front, 0);
        if (lid > 0.01f) Fill(g, Shape(Back, 0), front, 36, 48, Color.FromArgb(9, 34, 78), Color.FromArgb(24, 74, 146));
        foreach (var j in falling) Draw(g, j);
        Fill(g, Shape(Body, 0), front, 30, 96, Color.FromArgb(150, 214, 255), Color.FromArgb(28, 124, 232));
        using (var rim = Line(Color.FromArgb(206, 235, 255), 2.4f)) g.DrawBeziers(rim, front);
        Dot(g, Color.FromArgb(120, 255, 255, 255), At(24.5f, 58), 2.4f, 4.2f);
        if (!small) Arrows(g, At(50, 80.6f));
        Face(g, small);

        // The lid, with a soft shadow under its edge while it is shut.
        int shade = (int)(70 * Math.Max(0, 1 - lid * 3));
        var edge = Shape(Front, lid);
        if (shade > 0) using (var under = Line(Color.FromArgb(shade, 10, 50, 120), 5))
        {
            var state = g.Save();
            g.TranslateTransform(0, 1.8f);
            g.DrawBeziers(under, edge);
            g.Restore(state);
        }
        using (var handle = Line(Color.FromArgb(214, 232, 250), 3.6f)) g.DrawLines(handle, Shape(Handle, lid));
        float top = At(50, 32).Y;
        Fill(g, Shape(Dome, lid), edge, lid > 0.5f ? top - 40 : top, lid > 0.5f ? top + 14 : top + 17, Color.White, Color.FromArgb(206, 228, 249));
        using (var band = Line(Color.FromArgb(246, 251, 255), 4.4f)) g.DrawBeziers(band, edge);

        g.Restore(before);
    }

    void Face(Graphics g, bool small)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            Dot(g, Color.FromArgb(150, 255, 140, 176), At(50 + side * 19.5f, 69.5f), 4.6f, 2.4f);
            var eye = At(50 + side * 10 + EyeX / 4, 62 + EyeY / 4);
            if (Happy) Curve(g, 2.2f, new PointF(eye.X, eye.Y + 2), 4, 3.5f, 200, 140);
            else if (Blink) Curve(g, 2.2f, new PointF(eye.X, eye.Y - 1), 4, 3, 20, 140);
            else
            {
                float r = small ? 5 : Busy ? 4.4f : 3.8f;
                Dot(g, Ink, eye, r, r * (1 + stretch));
                if (!small) Dot(g, Color.White, new PointF(eye.X + 1.2f, eye.Y - 1.3f), 1.15f, 1.15f);
            }
        }
        var mouth = At(50 + EyeX / 8, 65.4f + EyeY / 8);
        if (Happy || Busy)
        {
            float r = Happy ? 4.6f : 3.6f;
            using (var b = new SolidBrush(Ink)) g.FillPie(b, mouth.X - r, mouth.Y + 1 - r, 2 * r, 2 * r, 0, 180);
        }
        else Curve(g, small ? 3 : 2.3f, mouth, 4.6f, 3.7f, 25, 130);
    }

    // The recycling sign on his belly. It turns while he works.
    void Arrows(Graphics g, PointF c)
    {
        const float r = 5.8f;
        using (var pen = new Pen(Color.FromArgb(240, 255, 255, 255), 2.2f))
        using (var fill = new SolidBrush(pen.Color))
            for (int i = 0; i < 3; i++)
            {
                float a = -90 + turn * 57.3f + i * 120;
                g.DrawArc(pen, c.X - r, c.Y - r, 2 * r, 2 * r, a, 64);
                double e = (a + 62) * Math.PI / 180, tip = e + 0.72;
                g.FillPolygon(fill, new[]
                {
                    new PointF(c.X + (r - 2.7f) * (float)Math.Cos(e), c.Y + (r - 2.7f) * (float)Math.Sin(e)),
                    new PointF(c.X + (r + 2.7f) * (float)Math.Cos(e), c.Y + (r + 2.7f) * (float)Math.Sin(e)),
                    new PointF(c.X + r * (float)Math.Cos(tip), c.Y + r * (float)Math.Sin(tip)),
                });
            }
    }

    static void Star(Graphics g, float x, float y, float r, float turned)
    {
        var p = new PointF[8];
        for (int i = 0; i < 8; i++)
        {
            double a = i * Math.PI / 4 + turned * Math.PI / 180;
            float d = i % 2 == 0 ? r : r * 0.3f;
            p[i] = new PointF(x + d * (float)Math.Cos(a), y + d * (float)Math.Sin(a));
        }
        using (var b = new SolidBrush(Color.FromArgb(255, 226, 120))) g.FillPolygon(b, p);
    }

    // A sheet of paper, a folder or a crumpled ball.
    static void Draw(Graphics g, Junk j)
    {
        var state = g.Save();
        var at = Place(j);
        g.TranslateTransform(at.X, at.Y);
        g.RotateTransform(j.Spin * (1 - j.Time));
        if (j.Kind == 0)
        {
            using (var b = new SolidBrush(Color.FromArgb(250, 252, 255)))
                g.FillPolygon(b, new[] { new PointF(-6, -8), new PointF(3, -8), new PointF(6, -5), new PointF(6, 8), new PointF(-6, 8) });
            using (var p = Line(Color.FromArgb(150, 176, 206), 1.3f))
                for (int i = 0; i < 3; i++) g.DrawLine(p, -3.4f, -2.5f + 3.4f * i, i == 2 ? 0.5f : 3.4f, -2.5f + 3.4f * i);
        }
        else if (j.Kind == 1)
        {
            using (var b = new SolidBrush(Color.FromArgb(238, 178, 58))) g.FillRectangle(b, -8, -7, 7, 4);
            using (var b = new SolidBrush(Color.FromArgb(255, 209, 98))) g.FillRectangle(b, -8, -5, 16, 11.5f);
        }
        else
        {
            using (var b = new SolidBrush(Color.FromArgb(226, 233, 242)))
                g.FillPolygon(b, new[] { new PointF(-6, -2), new PointF(-3, -6), new PointF(2, -5), new PointF(6, -2), new PointF(5, 4), new PointF(0, 6), new PointF(-5, 4) });
            using (var p = Line(Color.FromArgb(160, 178, 200), 1.1f))
            {
                g.DrawLines(p, new[] { new PointF(-3, -2), new PointF(0, 0), new PointF(-1, 3) });
                g.DrawLine(p, 1.5f, -2.5f, 3.2f, 1);
            }
        }
        g.Restore(state);
    }
}

static class Here
{
    public static readonly string Exe = System.Reflection.Assembly.GetExecutingAssembly().Location, Folder = Path.GetDirectoryName(Exe);
#if TEST
    // Tests can run side by side, each with a folder of its own.
    public static readonly string Root = Environment.GetEnvironmentVariable("TINYCLEANER_ROOT") ?? @"C:\TinyCleanerTest";
    public static readonly string Name = "TinyCleaner" + Root.Replace('\\', ' ');
#else
    public const string Name = "TinyCleaner";  // of the window and of the lock that keeps it to one at a time
#endif
}

static class Log
{
    static readonly object Gate = new object();
    static readonly string FilePath = Path.ChangeExtension(Here.Exe, ".log");
    public static void Write(string text)
    {
        lock (Gate)
        {
            try
            {
                var f = new FileInfo(FilePath);
                if (f.Exists && f.Length > 64 * 1024) f.Delete();
                File.AppendAllText(FilePath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "  " + text + "\r\n");
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}

// Another program doing part of the work, with its windows kept out of the way.
static class Helper
{
    delegate bool Each(IntPtr window, IntPtr data);
    [StructLayout(LayoutKind.Sequential)]
    struct Box { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")]
    static extern bool EnumWindows(Each each, IntPtr data);
    [DllImport("user32.dll")]
    static extern bool EnumChildWindows(IntPtr window, Each each, IntPtr data);
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr window, out int process);
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")]
    static extern bool IsWindowEnabled(IntPtr window);
    [DllImport("user32.dll")]
    static extern IntPtr GetParent(IntPtr window);
    [DllImport("user32.dll")]
    static extern int GetDlgCtrlID(IntPtr window);
    [DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr window, out Box box);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetClassName(IntPtr window, StringBuilder text, int size);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SendMessageTimeout(IntPtr window, uint message, IntPtr w, StringBuilder l, uint flags, uint wait, out IntPtr result);
    [DllImport("user32.dll")]
    static extern bool PostMessage(IntPtr window, uint message, IntPtr w, IntPtr l);
    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr window, int how);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string kind, string title);
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

    delegate void Event(IntPtr hook, uint what, IntPtr window, int part, int child, uint thread, uint time);
    [DllImport("user32.dll")]
    static extern IntPtr SetWinEventHook(uint from, uint to, IntPtr module, Event call, int process, uint thread, uint flags);
    [DllImport("user32.dll")]
    static extern bool UnhookWinEvent(IntPtr hook);
    [DllImport("user32.dll")]
    static extern uint MsgWaitForMultipleObjects(uint count, ref IntPtr handle, bool all, uint wait, uint what);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool PeekMessage(byte[] message, IntPtr window, uint from, uint to, uint remove);
    [DllImport("user32.dll")]
    static extern IntPtr GetAncestor(IntPtr window, uint which);
    [StructLayout(LayoutKind.Sequential)]
    struct Limits { public long A, B; public uint Flags; public IntPtr C, D; public uint E; public IntPtr F; public uint G, H; public long I, J, K, L, M, N; public IntPtr O, P, Q, R; }
    [DllImport("kernel32.dll")]
    static extern IntPtr CreateJobObject(IntPtr security, IntPtr name);
    [DllImport("kernel32.dll")]
    static extern bool SetInformationJobObject(IntPtr group, int what, ref Limits limits, int size);
    [DllImport("kernel32.dll")]
    static extern bool AssignProcessToJobObject(IntPtr group, IntPtr process);
    [DllImport("kernel32.dll")]
    static extern bool GetProcessIoCounters(IntPtr process, [Out] long[] counts);

    static List<IntPtr> Windows(int process)
    {
        var found = new List<IntPtr>();
        EnumWindows((w, data) =>
        {
            int owner;
            GetWindowThreadProcessId(w, out owner);
            if (owner == process) found.Add(w);
            return true;
        }, IntPtr.Zero);
        return found;
    }

    // Visible controls of one kind, from left to right.
    public static List<IntPtr> Controls(IntPtr window, string kind)
    {
        var found = new List<IntPtr>();
        EnumChildWindows(window, (w, data) => { if (IsWindowVisible(w) && Kind(w) == kind) found.Add(w); return true; }, IntPtr.Zero);
        found.Sort((a, b) => Left(a).CompareTo(Left(b)));
        return found;
    }
    static int Left(IntPtr window) { Box b; GetWindowRect(window, out b); return b.Left; }
    static string Kind(IntPtr window) { var s = new StringBuilder(100); GetClassName(window, s, 100); return s.ToString(); }

    // Empty if the program is too busy to answer.
    public static string Text(IntPtr window, uint wait = 200)
    {
        var s = new StringBuilder(300);
        IntPtr result;
        SendMessageTimeout(window, 0xD, (IntPtr)300, s, 3, wait, out result);  // WM_GETTEXT
        return s.ToString();
    }
    public static bool Enabled(IntPtr button) { return IsWindowEnabled(button); }
    public static void Press(IntPtr button) { PostMessage(GetParent(button), 0x111, (IntPtr)(GetDlgCtrlID(button) & 0xFFFF), button); }
    // Opens the second tab. Says whether that one is open now.
    public static bool SecondTab(IntPtr tabs)
    {
        IntPtr open;
        SendMessageTimeout(tabs, 0x1330, (IntPtr)1, null, 3, 1000, out open);
        SendMessageTimeout(tabs, 0x130B, IntPtr.Zero, null, 3, 1000, out open);
        return open == (IntPtr)1;
    }
    public static void Close(IntPtr window) { PostMessage(window, 0x10, IntPtr.Zero, IntPtr.Zero); }
    public static void Hide(IntPtr window) { ShowWindow(window, 0); }
    public static void Nudge(IntPtr window) { PostMessage(window, 0, IntPtr.Zero, IntPtr.Zero); }  // an empty message
    // Moves it off screen, without asking the window first: a busy one would only answer after it has shown up.
    public static void Park(IntPtr window) { if (Left(window) > -4000) SetWindowPos(window, IntPtr.Zero, -5000, -5000, 0, 0, 0x415); }

    public static bool Shown(IntPtr window) { return IsWindowVisible(window); }
    public static bool Has(IntPtr window, string kind) { return FindWindowEx(window, IntPtr.Zero, kind, null) != IntPtr.Zero; }

    // Waits until the program is done. look gets each of its windows over and over and
    // returns null, or what went wrong, which stops the program.
    // After idle seconds without doing anything at all it counts as stuck, unless idle is 0.
    // The answer is null if all went well.
    public static string Run(ProcessStartInfo start, int seconds, int idle, Func<IntPtr, string, string> look)
    {
        using (var p = Process.Start(start))
        {
            IntPtr handle = p.Handle, hook = IntPtr.Zero;
            AssignProcessToJobObject(Group, handle);
            string trouble = null;
            // Windows reports each new window and progress bar, soon enough to move it before it can be seen.
            Event news = (h, what, w, part, child, thread, time) =>
            {
                IntPtr top = GetAncestor(w, 2);
                if (part == 0 && trouble == null && (w == top || Kind(w) == "msctls_progress32")) trouble = look(top, Kind(top));
            };
            try
            {
                hook = SetWinEventHook(0x8000, 0x8002, IntPtr.Zero, news, p.Id, 0, 0);  // made, gone, shown
                var message = new byte[48];
                Stopwatch clock = Stopwatch.StartNew(), still = Stopwatch.StartNew();
                var counts = new long[6];
                long files = 0;
                double used = 0;
                while (!p.WaitForExit(0))
                {
                    MsgWaitForMultipleObjects(1, ref handle, false, 15, 0x4FF);
                    while (PeekMessage(message, IntPtr.Zero, 0, 0, 1)) { }  // this is where news gets called
                    if (trouble == null && clock.Elapsed.TotalSeconds > seconds) trouble = "took too long";
                    GetProcessIoCounters(handle, counts);
                    double now = p.TotalProcessorTime.TotalMilliseconds;
                    if (counts[0] + counts[1] + counts[2] != files || now - used > 200)  // being looked at takes it a little time too
                    {
                        files = counts[0] + counts[1] + counts[2];
                        used = now;
                        still.Restart();
                    }
                    else if (trouble == null && idle > 0 && still.Elapsed.TotalSeconds > idle)
                    {
                        Log.Write(Path.GetFileName(start.FileName) + " " + start.Arguments + " did nothing for " + idle + " s");
                        trouble = HiBit.Error;
                    }
                    if (trouble == null)
                        foreach (var w in Windows(p.Id))
                            if ((trouble = look(w, Kind(w))) != null) break;
                    if (trouble == null) continue;
                    try { p.Kill(); p.WaitForExit(5000); }
                    catch (InvalidOperationException) { }  // it ended just now
                    catch (System.ComponentModel.Win32Exception) { }
                    return trouble;
                }
                return p.ExitCode == 0 ? null : "ended with code " + p.ExitCode;
            }
            finally
            {
                UnhookWinEvent(hook);
                GC.KeepAlive(news);  // the garbage collector can't see that Windows still uses it
            }
        }
    }

    // Windows stops everything in this group as soon as this program ends, even when it is ended halfway.
    // The helpers are off screen, so nobody would notice them otherwise.
    static readonly IntPtr Group = MakeGroup();
    static IntPtr MakeGroup()
    {
        var limits = new Limits { Flags = 0x2000 };
        IntPtr group = CreateJobObject(IntPtr.Zero, IntPtr.Zero);
        SetInformationJobObject(group, 9, ref limits, Marshal.SizeOf(limits));
        return group;
    }
}

class HiBit
{
    public const string Error = "hit an error";
    const string Key = @"Software\HiBit Uninstaller";
    static readonly string Data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HiBit Uninstaller");

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern bool CreateHardLink(string link, string file, IntPtr reserved);

    string exe, linkFolder;
    bool ourKey, ourFolder;
    readonly object gate = new object();
    readonly DateTime started = DateTime.Now;
    readonly Stack<Action> undo = new Stack<Action>();  // newest first, since some values are set twice

    // Next to this program, in a folder next to it, or installed.
    public static HiBit Find()
    {
        string here = Here.Folder;
        var places = new List<string> { here };
        places.AddRange(Directory.GetDirectories(here));
        foreach (var root in new[] { "ProgramFiles(x86)", "ProgramW6432" }) places.Add(Environment.GetEnvironmentVariable(root) + @"\HiBit Uninstaller");
        foreach (var place in places)
            try
            {
                foreach (var file in Directory.GetFiles(place, "HiBitUninstaller*.exe"))
                    if (file.IndexOf("setup", StringComparison.OrdinalIgnoreCase) < 0) return new HiBit { exe = Path.GetFullPath(file) };
            }
            catch (IOException) { }  // no such folder
            catch (UnauthorizedAccessException) { }
        return null;
    }

    // Ticks every box. HiBit reads these settings when it starts.
    public void Prepare()
    {
        // With a data folder next to it, it would use the settings in there. Start it from elsewhere then.
        if (Directory.Exists(Path.Combine(Path.GetDirectoryName(exe), "HiBitUninstaller")))
        {
            linkFolder = Path.Combine(Here.Folder, "hibit-link");
            Directory.CreateDirectory(linkFolder);
            string link = Path.Combine(linkFolder, "HiBitUninstaller.exe");
            File.Delete(link);
            if (!CreateHardLink(link, exe, IntPtr.Zero)) File.Copy(exe, link);
            exe = link;
        }

        // An installed HiBit already has settings here. Those are put back afterwards.
        // The mark tells ours apart if a run was cut short.
        using (var k = Registry.CurrentUser.OpenSubKey(Key))
        {
            object mark = k == null ? null : k.GetValue("TinyCleaner");
            ourKey = k == null || mark != null;
            ourFolder = mark is int ? (int)mark == 2 : !Directory.Exists(Data);
        }
        if (ourKey)
        {
            using (var k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue("TinyCleaner", ourFolder ? 2 : 1);
            Set("Uninstaller", "BuildNumber", 999999);  // or it asks where to keep its settings
        }
        Directory.CreateDirectory(Data);
        Set("Uninstaller", "UpdateCheck", 0);

        foreach (var tool in new[] { "Registry Cleaner", "Junk Files Cleaner", "Empty Folder Cleaner" })
        {
            Set(tool, "LeftForm", -5000);
            Set(tool, "TopForm", -5000);
        }
        for (int i = 0; i < 40; i++)
        {
            Set("Registry Cleaner", "CheckBox" + i, Planted(i == 6));
            Set("Junk Files Cleaner", "CheckBox" + i, Planted(i == 21));
            Set("Empty Folder Cleaner", "CheckBoxD" + i, Planted(false));
        }
        // It reads drives directly and stops with an error on ones that don't allow that, such as
        // cloud drives, so leave those out. In the empty folder list, box 0 comes before the drives.
        int n = 0;
        foreach (var drive in DriveInfo.GetDrives())
        {
            if (drive.DriveType != DriveType.Fixed) continue;
            bool ok = drive.IsReady && drive.DriveFormat == "NTFS" && Readable(drive.Name);
            if (!ok) Log.Write("HiBit can't read drive " + drive.Name + ", left out");
            Set("Junk Files Cleaner", "CheckBoxD" + n, ok ? 1 : 0);
            Set("Empty Folder Cleaner", "CheckBoxD" + ++n, ok ? Planted(false) : 0);
        }
#if TEST
        Directory.CreateDirectory(Data + @"\Empty Folder Cleaner");
        Directory.CreateDirectory(Data + @"\Junk Files Cleaner");
        File.WriteAllText(Data + @"\Empty Folder Cleaner\FList.dbs", Here.Root + "\\empty\\\r\n", Encoding.Unicode);
        Set("Empty Folder Cleaner", "CheckBoxD" + (n + 1), 1);  // that folder comes after the drives
        File.WriteAllText(Data + @"\Junk Files Cleaner\Masklist.dbs", "*.tinycleanertest,Temporary file\r\n", Encoding.Default);
#endif
    }

    // Every box is ticked, except in a TEST version.
    static int Planted(bool inTest)
    {
#if TEST
        return inTest ? 1 : 0;
#else
        return 1;
#endif
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security, uint how, uint flags, IntPtr template);
    static bool Readable(string drive)
    {
        using (var h = CreateFile(@"\\.\" + drive.Substring(0, 2), 0x80000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero)) return !h.IsInvalid;
    }

    void Set(string tool, string name, int value)
    {
        string path = Key + "\\" + tool;
        using (var k = Registry.CurrentUser.CreateSubKey(path))
        {
            object was = k.GetValue(name);
            if (was is int && (int)was < -4000) was = null;  // never put a parked window back
            undo.Push(() =>
            {
                using (var back = Registry.CurrentUser.CreateSubKey(path))
                    if (was == null) back.DeleteValue(name, false); else back.SetValue(name, was);
            });
            k.SetValue(name, value, RegistryValueKind.DWord);
        }
    }

    public void TidyUp()
    {
        if (ourFolder) Folders.Remove(Data);  // before the key: if this gets cut short, the mark in there tells the next run whose it is
        if (ourKey) Registry.CurrentUser.DeleteSubKeyTree(Key, false);
        else foreach (var action in undo) action();
        if (linkFolder != null) Folders.Remove(linkFolder);
        if (!ourFolder && Directory.Exists(Data))
            foreach (var file in Directory.GetFiles(Data, "Backup *", SearchOption.AllDirectories))
                if (File.GetLastWriteTime(file) >= started) File.Delete(file);
    }

    string Run(string arguments, int seconds, Action<IntPtr> drive)
    {
        var start = new ProcessStartInfo(exe, arguments) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe) };
        // Its taskbar button has to stay: it shows progress there and crashes if the button is gone.
        var since = new Dictionary<IntPtr, DateTime>();
        bool starting = true;
        Monitor.Enter(gate);  // they all write the same language file first, so the next one starts once this one's window is up
        try { return Helper.Run(start, seconds, 45, (w, kind) =>  // it can fail without a word: its window is up, but nothing ever starts
        {
            if (!Helper.Shown(w) || kind == "TApplication") return null;
            if (kind != "TRegistryCleanerForm" && kind != "TJFCleanerForm" && kind != "TEmptyFolderForm")
            {
                DateTime first;
                if (!since.TryGetValue(w, out first)) since[w] = first = DateTime.Now;
                if (kind != "#32770" && (!kind.StartsWith("T") || (DateTime.Now - first).TotalSeconds < 5)) return null;  // it may go away by itself
                var said = new StringBuilder(kind + " " + Helper.Text(w, 3000));  // it never asks anything in this mode, so this is an error
                foreach (var text in Helper.Controls(w, "Static")) said.Append(" | " + Helper.Text(text, 3000));
                Log.Write("HiBit " + arguments + " showed: " + said);
                return Error;
            }
            if (starting) { Monitor.Exit(gate); starting = false; }
            Helper.Park(w);
            string title = Helper.Text(w);
            if (title.Length > 1 && title[0] == '[' && char.IsDigit(title[1])) Helper.Close(w);  // nothing found: it counts down from 10 before closing
            else if (drive != null) drive(w);
            return null;
        }); }
        finally { if (starting) Monitor.Exit(gate); }
    }

    public string CleanRegistry() { return Run("/RCLEAN CLOSE", 600, null); }
    public string CleanJunk() { return Run("/JCLEAN CLOSE", 1800, null); }
    public string CleanEmptyFolders() { return Run("/ECLEAN CLOSE", 900, null); }

    // The junk cleaner's second tab searches whole drives for leftover files.
    // It has no hands-free mode, so this presses its buttons: Scan, Clean, Close.
    public string CleanLeftovers()
    {
        int step = 0;
        string rest = null;
        bool worked = false;
        var clock = Stopwatch.StartNew();
        return Run("/JCLEAN RUN", 1800, w =>
        {
            if (step == 4 || clock.ElapsedMilliseconds < 150) return;
            if (step == 0)
            {
                var tabs = Helper.Controls(w, "TPageControl");
                if (tabs.Count == 0) return;
                if (Helper.SecondTab(tabs[0])) step = 1;
                clock.Restart();
                return;
            }
            var buttons = Helper.Controls(w, "TButton");
            if (buttons.Count != 3) return;
            string now = Helper.Text(buttons[0]);
            if (now == "") { clock.Restart(); return; }  // too busy to answer, maybe it hasn't even got to the click yet
            if (step == 1)
            {
                rest = now;
                Helper.Press(buttons[0]);
            }
            else
            {
                // The first button says Stop while it scans and is off while it cleans.
                // Clean goes off again when nothing is left. Files in use stay in the list.
                bool working = now != rest || !Helper.Enabled(buttons[0]), left = Helper.Enabled(buttons[1]);
                worked |= working;
                if (working || (!worked && (step == 2 || left) && clock.ElapsedMilliseconds < 1500)) return;
                if (step == 2 && left) Helper.Press(buttons[1]);
                else { Helper.Close(w); step = 3; }
            }
            step++;
            worked = false;
            clock.Restart();
        });
    }
}

static class DiskCleanup
{
    const string Boxes = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VolumeCaches", Flag = "StateFlags7710";

    // Ticks every box under a number of our own, runs that and takes the ticks away again.
    public static string Run()
    {
        string exe = Path.Combine(Environment.SystemDirectory, "cleanmgr.exe");
        if (!File.Exists(exe)) return "isn't on this PC";
        if (Process.GetProcessesByName("cleanmgr").Length > 0) return "was already open, so it was skipped";  // a second one quits right away
        try
        {
            EachBox((k, name) => k.SetValue(Flag, Ticked(name) ? 2 : 0, RegistryValueKind.DWord));
            var start = new ProcessStartInfo(exe, "/sagerun:7710") { WindowStyle = ProcessWindowStyle.Hidden };
            var clock = Stopwatch.StartNew();
            var nudged = new Dictionary<IntPtr, long>();
            return Helper.Run(start, 3600, 0, (w, kind) =>  // old Windows updates can take very long, and it only waits for them
            {
                // Only its progress windows. If it ever asks something, that has to stay visible.
                if (!Helper.Has(w, "msctls_progress32")) return null;
                Helper.Park(w);
                if (Helper.Shown(w)) Helper.Hide(w);
                // While hidden, a window can sleep through the news that it is done, and then this never ends.
                long last;
                nudged.TryGetValue(w, out last);
                if (clock.ElapsedMilliseconds - last < 500) return null;
                Helper.Nudge(w);
                nudged[w] = clock.ElapsedMilliseconds;
                return null;
            });
        }
        finally { EachBox((k, name) => k.DeleteValue(Flag, false)); }
    }

    static bool Ticked(string box)
    {
#if TEST
        return box == "TinyCleanerTest";
#else
        return true;
#endif
    }

    static void EachBox(Action<RegistryKey, string> action)
    {
        using (var boxes = Registry.LocalMachine.OpenSubKey(Boxes))
            foreach (var name in boxes.GetSubKeyNames())
                try { using (var k = boxes.OpenSubKey(name, true)) action(k, name); }
                catch (System.Security.SecurityException) { Log.Write("no access to the Disk Cleanup box " + name); }
                catch (UnauthorizedAccessException) { Log.Write("no access to the Disk Cleanup box " + name); }
    }
}

static class Folders
{
    public static List<string> ToEmpty()
    {
#if TEST
        return new List<string> { Here.Root + @"\temp", Here.Root + @"\missing", Downloads() };
#else
        string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows), temp = Path.GetTempPath();
        var folders = new List<string> { windows + @"\Temp", windows + @"\SoftwareDistribution\Download", windows + @"\Prefetch", Downloads() };
        // Without a %TEMP% setting, Windows answers with the whole user folder here. So it has to be called Temp.
        if (IsTemp(temp)) folders.Insert(0, temp); else Log.Write("odd temp folder, left alone: " + temp);
        return folders;
#endif
    }
    public static bool IsTemp(string folder) { return System.Text.RegularExpressions.Regex.IsMatch(folder, @"\\te?mp\\", System.Text.RegularExpressions.RegexOptions.IgnoreCase); }

    // Disk Cleanup has a box for Downloads, but skips it when it runs by itself. So that is done here.
    public static string Downloads()
    {
#if TEST
        return Here.Root + @"\Downloads";
#else
        return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + @"\Downloads";
#endif
    }

    // This program can't be in a folder that it empties. It is in a temp folder when someone
    // opens it without unpacking the zip.
    public static bool InTheWay()
    {
        foreach (var folder in ToEmpty())
            if ((Here.Folder + "\\").StartsWith(Path.GetFullPath(folder).TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    public static string Empty()
    {
        int kept = 0;
        foreach (var folder in ToEmpty()) Empty(new DirectoryInfo(@"\\?\" + folder), ref kept, "desktop.ini");  // that gives Downloads its name and icon
        if (kept > 0) Log.Write("temp folders and Downloads: " + kept + " in use, kept");
        return null;
    }

    // Deletes what is inside. Skips what is in use and never follows a link out of the folder.
    static void Empty(DirectoryInfo folder, ref int kept, string spare = null)
    {
        foreach (var item in Inside(folder))
        {
            if (item.Name.Equals(spare, StringComparison.OrdinalIgnoreCase)) continue;
            try
            {
                var sub = item as DirectoryInfo;
                bool link = (item.Attributes & FileAttributes.ReparsePoint) != 0;
                if (sub != null && !link) Empty(sub, ref kept);
                if (!link && (item.Attributes & FileAttributes.ReadOnly) != 0) item.Attributes = FileAttributes.Normal;
                item.Delete();
            }
            catch (IOException) { kept++; }
            catch (UnauthorizedAccessException) { kept++; }
        }
    }

    static FileSystemInfo[] Inside(DirectoryInfo folder)
    {
        try { return folder.GetFileSystemInfos(); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return new FileSystemInfo[0];
    }

    public static void Remove(string folder)
    {
        int kept = 0;
        for (int i = 0; i < 20 && Directory.Exists(folder); i++)
        {
            if (i > 0) Thread.Sleep(100);  // something may still be letting go of a file
            Empty(new DirectoryInfo(folder), ref kept);
            try { Directory.Delete(folder); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        if (Directory.Exists(folder)) Log.Write("couldn't remove " + folder);
    }

    public static void Measure(DirectoryInfo folder, ref int files, ref long bytes)
    {
        foreach (var item in Inside(folder))
        {
            var file = item as FileInfo;
            if (file != null) { if ((file.Attributes & FileAttributes.System) == 0) { files++; bytes += file.Length; } }
            else if ((item.Attributes & FileAttributes.ReparsePoint) == 0) Measure((DirectoryInfo)item, ref files, ref bytes);
        }
    }

    public static string Size(long bytes)
    {
        double mb = bytes / 1048576.0;
        return (mb >= 1000 ? (mb / 1024).ToString("0.0") + "~GB" : mb >= 1 ? mb.ToString("0") + "~MB" : Math.Max(1, bytes / 1024) + "~KB").Replace('~', '\u00A0');  // keeps the unit on the same line
    }
}

// One run, on threads of its own. The window only reads from it.
class Cleaner
{
    readonly List<string> busy = new List<string>(), problems = new List<string>();
    int finished, parts = 6;
    public volatile bool Over;
    public long Freed;
    public int Seconds;

    public float Progress { get { lock (busy) return Over ? 1 : (finished + busy.Count * 0.4f) / parts; } }
    public string Busy { get { lock (busy) return string.Join(", ", busy.ToArray()); } }
    public string Problems
    {
        get
        {
            lock (busy)  // there is room for three lines
                return problems.Count < 4 ? string.Join("\n", problems.ToArray())
                    : problems[0] + "\n" + problems[1] + "\nand " + (problems.Count - 2) + " more, see TinyCleaner.log";
        }
    }

    public void Start() { new Thread(Run) { IsBackground = true }.Start(); }

    Thread Go(string name, Func<string> work)
    {
        lock (busy) busy.Add(name);
        var t = new Thread(() =>
        {
            var clock = Stopwatch.StartNew();
            string trouble;
            try
            {
                trouble = work();
                if (trouble == HiBit.Error)  // it rarely stumbles twice
                {
                    Thread.Sleep(1000);
                    trouble = work();
                }
            }
            catch (Exception e) { Log.Write(name + ": " + e); trouble = "didn't work"; }
            Log.Write(name + ": " + (trouble ?? "done") + ", " + (clock.ElapsedMilliseconds / 1000.0).ToString("0.0") + " s");
            lock (busy)
            {
                busy.Remove(name);
                finished++;
                if (trouble != null) problems.Add(name + " " + trouble);
            }
        });
        t.IsBackground = true;
        t.Start();
        return t;
    }

    public void Trouble(string what, Exception e)
    {
        Log.Write(what + (e == null ? "" : ": " + e));
        lock (busy) problems.Add(what);
    }

    static long Free()
    {
        long sum = 0;
        foreach (var d in DriveInfo.GetDrives())
            try { if (d.DriveType == DriveType.Fixed && d.IsReady) sum += d.AvailableFreeSpace; }
            catch (IOException) { }  // unplugged just now
            catch (UnauthorizedAccessException) { }
        return sum;
    }

    void Run()
    {
        var clock = Stopwatch.StartNew();
        long before = Free();
        Log.Write("started");
        HiBit hibit = null;
        bool ready = false;
        try
        {
            hibit = HiBit.Find();
            if (hibit != null) { hibit.Prepare(); ready = true; }
            else Trouble("HiBit isn't here, so the registry, junk and empty folders were skipped", null);
        }
        catch (Exception e) { Trouble("HiBit couldn't be set up", e); }
        lock (busy) parts = ready ? 6 : 2;
        try
        {
            Thread registry = null, leftovers = null;
            if (ready)
            {
                var junk = Go("Junk files", hibit.CleanJunk);  // first, since Disk Cleanup waits for it
                registry = Go("Registry", hibit.CleanRegistry);
                leftovers = Go("Leftover files", hibit.CleanLeftovers);
                junk.Join();
            }
            Go("Disk Cleanup", DiskCleanup.Run).Join();
            if (ready) { registry.Join(); leftovers.Join(); }
            Go("Temp folders, Downloads", Folders.Empty).Join();  // not before the others are done, because they use %TEMP% too
            if (ready) Go("Empty folders", hibit.CleanEmptyFolders).Join();  // last, since the rest leaves some behind
        }
        catch (Exception e) { Trouble("Something went wrong, see the log", e); }
        try { if (hibit != null) hibit.TidyUp(); }
        catch (Exception e) { Trouble("HiBit's settings couldn't be tidied up", e); }
        Freed = Free() - before;
        Seconds = (int)Math.Round(clock.Elapsed.TotalSeconds);
        Log.Write("finished, freed " + Folders.Size(Math.Max(0, Freed)).Replace('\u00A0', ' ') + " in " + Seconds + " s");
        Over = true;
    }
}

class Window
{
    const int Wide = 280, High = 336;
    static readonly Color Dark = Color.FromArgb(32, 32, 32), Grey = Color.FromArgb(179, 179, 179), Track = Color.FromArgb(56, 56, 56);
    static readonly Color Blue = Color.FromArgb(36, 128, 232), LightBlue = Color.FromArgb(66, 152, 248), Orange = Color.FromArgb(255, 202, 132);
    static readonly RectangleF CrossAt = new RectangleF(242, 8, 30, 30), ButtonAt = new RectangleF(24, 280, 232, 38), BlobAt = new RectangleF(84, 70, 112, 104);
    static readonly string[] Browsers = { "brave", "chrome", "msedge", "firefox", "opera", "vivaldi" };
    static readonly Random Dice = new Random();

    // Plain Windows calls. Windows Forms takes half a second to load on a PC without its precompiled files.
    delegate IntPtr Procedure(IntPtr window, uint message, IntPtr w, IntPtr l);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Kind { public uint Style; public Procedure Procedure; public int Extra, Extra2; public IntPtr Program, Icon, Cursor, Back; public string Menu, Name; }
    [StructLayout(LayoutKind.Sequential)]
    struct Message { public IntPtr Window; public uint What; public IntPtr W, L; public uint Time; public Point At; public uint Private; }
    [StructLayout(LayoutKind.Sequential)]
    struct Box { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    struct Paint { public IntPtr Dc; public int Erase; public Box Dirty; public int Restore, Update; [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)] public byte[] Reserved; }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr GetModuleHandle(string name);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern ushort RegisterClass(ref Kind kind);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr CreateWindowEx(uint extra, string kind, string title, uint style, int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr program, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr DefWindowProc(IntPtr window, uint message, IntPtr w, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetMessage(out Message message, IntPtr window, uint from, uint to);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr DispatchMessage(ref Message message);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr LoadIcon(IntPtr program, IntPtr name);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr LoadCursor(IntPtr program, IntPtr name);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool SystemParametersInfo(uint what, uint size, out Box box, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr FindWindow(string kind, string title);
    [DllImport("user32.dll")]
    static extern void PostQuitMessage(int code);
    [DllImport("user32.dll")]
    static extern bool DestroyWindow(IntPtr window);
    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr window, int how);
    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")]
    static extern bool LockSetForegroundWindow(uint how);
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")]
    static extern IntPtr SetTimer(IntPtr window, IntPtr id, uint wait, IntPtr procedure);
    [DllImport("user32.dll")]
    static extern bool InvalidateRect(IntPtr window, ref Box box, bool erase);
    [DllImport("user32.dll")]
    static extern IntPtr BeginPaint(IntPtr window, out Paint paint);
    [DllImport("user32.dll")]
    static extern bool EndPaint(IntPtr window, ref Paint paint);
    [DllImport("user32.dll")]
    static extern bool GetCursorPos(out Point at);
    [DllImport("user32.dll")]
    static extern bool ScreenToClient(IntPtr window, ref Point at);
    [DllImport("user32.dll")]
    static extern IntPtr WindowFromPoint(Point at);
    [DllImport("user32.dll")]
    static extern IntPtr SetCursor(IntPtr cursor);
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    readonly float s;  // screen scaling, 1.5 at 150%
    readonly Rectangle whole, blobArea, barArea;
    readonly Blob blob = new Blob();
    readonly Procedure procedure;  // kept here, because Windows goes on calling it
    IntPtr window, arrow, hand;
    Cleaner cleaner;  // null until he starts
    bool finished, looked, asked, noHiBit, inTheWay;
    volatile bool news;
    string inDownloads, openBrowser, shown = "";
    RectangleF hover;
    int opened, last, blinkAt, happyUntil, feedAt;
    uint wait;
    float bar;

    Window(float scale)
    {
        s = scale;
        whole = new Rectangle(0, 0, (int)(Wide * s), (int)(High * s));
        blobArea = new Rectangle(0, 0, whole.Width, (int)(180 * s));
        barArea = Rectangle.Ceiling(Scaled(ButtonAt));
        procedure = Answer;
    }

    // Opens the window and comes back when it is closed.
    public static void Run()
    {
        float scale;
        using (var screen = Graphics.FromHwnd(IntPtr.Zero)) scale = screen.DpiX / 96f;
        var w = new Window(scale);
        w.Open();
        Message m;
        while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0) DispatchMessage(ref m);
        GC.KeepAlive(w);  // Windows calls into it, which the garbage collector can't see
    }

    void Open()
    {
        inTheWay = Folders.InTheWay();
        var fonts = new Thread(() =>  // getting the fonts ready takes as long as drawing him, so do both at once
        {
            using (var b = new Bitmap(1, 1))
            using (var g = Graphics.FromImage(b)) Write(g, "a", "Segoe UI Semibold", 14, Color.White, 0, true);
        });
        fonts.Start();
        IntPtr program = GetModuleHandle(null);
        arrow = LoadCursor(IntPtr.Zero, (IntPtr)32512);
        hand = LoadCursor(IntPtr.Zero, (IntPtr)32649);
        var kind = new Kind { Procedure = procedure, Program = program, Icon = LoadIcon(program, (IntPtr)32512), Cursor = arrow, Name = Here.Name };
        RegisterClass(ref kind);
        Box area;
        SystemParametersInfo(0x30, 0, out area, 0);  // the screen without the taskbar
        window = CreateWindowEx(0, kind.Name, "TinyCleaner", 0x800A0000,  // no frame, but can be minimized
            (area.Left + area.Right - whole.Width) / 2, (area.Top + area.Bottom - whole.Height) / 2, whole.Width, whole.Height,
            IntPtr.Zero, IntPtr.Zero, program, IntPtr.Zero);
        int round = 2;
        DwmSetWindowAttribute(window, 33, ref round, 4);
        using (var warm = new Bitmap(whole.Width, whole.Height))
        using (var g = Graphics.FromImage(warm)) Render(g, whole);  // the first drawing is slow, so do that before anyone sees the window
        fonts.Join();
        Begin(Environment.TickCount);
#if TEST
        string quiet = Environment.GetEnvironmentVariable("TINYCLEANER_QUIET");  // where to show it without taking the keyboard
        if (quiet != null)
        {
            SetWindowPos(window, IntPtr.Zero, int.Parse(quiet), int.Parse(quiet), 0, 0, 0x15);
            ShowWindow(window, 4);
            Look();
        }
        else
#endif
        {
            ShowWindow(window, 5);
            SetForegroundWindow(window);
        }
        Every(15);
        opened = Environment.TickCount;
    }

    // Someone started it a second time.
    public static void ShowFirst()
    {
        IntPtr first = FindWindow(Here.Name, null);
        ShowWindow(first, 9);  // it may be minimized
        SetForegroundWindow(first);
    }

    void Begin(int now)
    {
        blob.Open();
        last = now;
        blinkAt = now + 2500;
    }

    void Every(uint milliseconds)
    {
        if (wait != milliseconds) SetTimer(window, (IntPtr)1, wait = milliseconds, IntPtr.Zero);
    }

    void Redraw(Rectangle r)
    {
        var box = new Box { Left = r.Left, Top = r.Top, Right = r.Right, Bottom = r.Bottom };
        InvalidateRect(window, ref box, false);
    }

    IntPtr Answer(IntPtr w, uint message, IntPtr wp, IntPtr lp)
    {
        switch (message)
        {
            case 0x0F: Show(); return IntPtr.Zero;                               // WM_PAINT
            case 0x14: return (IntPtr)1;                                         // WM_ERASEBKGND
            case 0x113: Frame(Environment.TickCount); return IntPtr.Zero;        // WM_TIMER
            case 0x06: if (((long)wp & 0xFFFF) != 0 && cleaner == null) Look(); break;  // WM_ACTIVATE
            case 0x84: return (IntPtr)(Hit(Mouse()).IsEmpty ? 2 : 1);            // WM_NCHITTEST: drag the window by anything that isn't clickable
            case 0x20: SetCursor(hover.IsEmpty ? arrow : hand); return (IntPtr)1;  // WM_SETCURSOR
            case 0x201: Press(Hit(new Point((short)(long)lp, (short)((long)lp >> 16)))); return IntPtr.Zero;  // WM_LBUTTONDOWN
            case 0x100:                                                          // WM_KEYDOWN
                if (((long)lp & 0x40000000) != 0) return IntPtr.Zero;            // still held down, perhaps from opening him
                if ((int)wp == 0x1B) Press(CrossAt);
                else if ((int)wp == 0x0D || (int)wp == 0x20) Press(ButtonAt);
                return IntPtr.Zero;
            case 0x10: if (cleaner == null || finished) DestroyWindow(window); return IntPtr.Zero;  // WM_CLOSE: he has to finish first
            case 0x02: PostQuitMessage(0); return IntPtr.Zero;                   // WM_DESTROY
        }
        return DefWindowProc(w, message, wp, lp);
    }

    Point Mouse()
    {
        Point at;
        GetCursorPos(out at);
        ScreenToClient(window, ref at);
        return at;
    }

    // What to mention before he starts: files in Downloads, an open browser, no HiBit.
    void Look()
    {
        new Thread(() =>
        {
            try
            {
                noHiBit = HiBit.Find() == null;
                string browser = null;
                foreach (var p in Process.GetProcesses())
                    using (p)
                        if (Array.IndexOf(Browsers, p.ProcessName) >= 0 && p.MainWindowHandle != IntPtr.Zero)
                            browser = p.ProcessName == "msedge" ? "Edge" : char.ToUpper(p.ProcessName[0]) + p.ProcessName.Substring(1);
                openBrowser = browser;
                int files = 0;
                long bytes = 0;
                Folders.Measure(new DirectoryInfo(Folders.Downloads()), ref files, ref bytes);
                inDownloads = files == 0 ? null : files + (files == 1 ? " file, " : " files, ") + Folders.Size(bytes);
                looked = news = true;
            }
            catch (Exception e) { Log.Write("looking around: " + e); }  // such as a browser that closes just then
        }) { IsBackground = true }.Start();
    }

    void OnTop(bool on) { SetWindowPos(window, (IntPtr)(on ? -1 : -2), 0, 0, 0, 0, 0x13); }

    void Clean()
    {
        cleaner = new Cleaner();
        cleaner.Start();
        OnTop(true);  // HiBit's windows come and go meanwhile
        LockSetForegroundWindow(1);  // and may not take the keyboard. Clicking another window ends this.
        blob.Busy = true;
        blob.Happy = false;
        blob.Lid(1.75f);
        blob.Kick(3.2f, Side(1.5f));
        feedAt = Environment.TickCount + 450;
        Redraw(whole);
    }

    void Finish(int now)
    {
        finished = true;
        OnTop(false);
        LockSetForegroundWindow(2);
        blob.Busy = false;
        blob.Happy = true;
        blob.Lid(0);
        blob.Kick(3.2f, Side(2.2f));
        happyUntil = now + 4000;
        blob.Sparkle(Dice, 6);
        Redraw(whole);
    }

    void Frame(int now)
    {
        bool redraw = blob.Moving;
        if (blob.Moving) blob.Step(Math.Min(now - last, 50) / 1000f);
        last = now;
        if (news) { news = false; Redraw(whole); }

        if (cleaner != null && !finished)
        {
            if (cleaner.Over) Finish(now);
            else if (now - feedAt >= 0) { blob.Feed(Dice); feedAt = now + Dice.Next(330, 560); }
            bar += (cleaner.Progress - bar) * 0.06f;
            Redraw(barArea);
            if (shown != cleaner.Busy) { shown = cleaner.Busy; Redraw(whole); }
        }

        Point mouse = Mouse(), screen;
        GetCursorPos(out screen);
        Hover(WindowFromPoint(screen) == window ? Hit(mouse) : RectangleF.Empty);
        if (!blob.Watch())
        {
            float x = Blob.Limit((mouse.X / s - 140) * 12 / 140, 12), y = Blob.Limit((mouse.Y / s - 127) * 8 / 90, 8);
            if (Math.Abs(x - blob.EyeX) + Math.Abs(y - blob.EyeY) > 0.3f) { blob.EyeX = x; blob.EyeY = y; redraw = true; }
        }

        if (blob.Happy && now - happyUntil >= 0) { blob.Happy = false; redraw = true; }
        if (now - blinkAt >= 0)
        {
            blob.Blink = !blob.Blink;
            blinkAt = now + (blob.Blink ? 120 : Dice.Next(2500, 7000));
            if (blob.Blink && Dice.Next(4) == 0) blob.Kick(0.5f, Side(1.2f));  // a little idle wiggle
            redraw = true;
        }
        if (redraw) Redraw(blobArea);
        Every(blob.Moving ? 15u : 40u);  // slower when he is only watching the mouse
    }
    static float Side(float push) { return Dice.Next(2) == 0 ? push : -push; }
    RectangleF Scaled(RectangleF r) { return new RectangleF(r.X * s, r.Y * s, r.Width * s, r.Height * s); }

    RectangleF Hit(Point p)
    {
        bool cleaning = cleaner != null && !finished;
        foreach (var r in new[] { CrossAt, ButtonAt, BlobAt })
            if (Scaled(r).Contains(p) && (!cleaning || r == BlobAt)) return r;
        return RectangleF.Empty;
    }

    void Hover(RectangleF now)
    {
        if (now == hover) return;
        hover = now;
        if (now == BlobAt) blob.Kick(0.85f, 0.7f);
        if (cleaner == null) blob.Lid(asked ? 0.5f : now == BlobAt || now == ButtonAt ? 0.28f : 0);  // he peeks out
        Redraw(whole);
    }

    void Press(RectangleF at)
    {
        if (at.IsEmpty || Environment.TickCount - opened < 400) return;  // that soon, the click was still for opening him
        if (cleaner != null && !finished)  // busy: he only wiggles
        {
            if (at == BlobAt) blob.Kick(3.2f, Side(2.2f));
            return;
        }
        if (at == CrossAt || (at == ButtonAt && (finished || inTheWay))) { DestroyWindow(window); return; }
        if (finished || inTheWay)
        {
            blob.Happy = finished;
            if (finished) blob.Sparkle(Dice, 4);
            happyUntil = Environment.TickCount + 900;
            blob.Kick(3.2f, Side(2.2f));
            return;
        }
        // A poke is harmless in the other Tiny apps, so when there are files to lose, only the button starts.
        if (at == BlobAt && (inDownloads != null || !looked))
        {
            asked = true;
            blob.Lid(0.5f);
            blob.Kick(2.2f, Side(2.2f));
            Redraw(whole);
            return;
        }
        Clean();
    }

    void Show()
    {
        Paint paint;
        IntPtr dc = BeginPaint(window, out paint);
        var dirty = Rectangle.FromLTRB(paint.Dirty.Left, paint.Dirty.Top, paint.Dirty.Right, paint.Dirty.Bottom);
        if (dirty.Width > 0 && dirty.Height > 0)
            using (var buffer = BufferedGraphicsManager.Current.Allocate(dc, whole))
            {
                buffer.Graphics.SetClip(dirty);
                buffer.Graphics.Clear(Dark);
                Render(buffer.Graphics, dirty);
                buffer.Render(dc);
            }
        EndPaint(window, ref paint);
    }
    void Render(Graphics g, Rectangle clip)
    {
        if (clip.IntersectsWith(blobArea))
        {
            var all = g.Save();
            g.IntersectClip(blobArea);  // a star outside of it would not be wiped away again
            blob.Draw(g, 62 * s, 30 * s, 156 * s, false);
            g.Restore(all);
            if (cleaner == null || finished)
                using (var pen = new Pen(hover == CrossAt ? Color.White : Color.FromArgb(125, 125, 125), 1.4f * s))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    float x = (CrossAt.X + 15) * s, y = (CrossAt.Y + 15) * s, d = 5 * s;
                    g.DrawLine(pen, x - d, y - d, x + d, y + d);
                    g.DrawLine(pen, x + d, y - d, x - d, y + d);
                }
        }
        if (blobArea.Contains(clip)) return;  // just an animation frame

        string title = "TinyCleaner", warn = null, say = null, button = "Clean";
        if (inTheWay)
        {
            title = "Move me first";
            warn = "I empty this place, so I'd throw myself out too. Put my folder in Documents.";
            button = "Close";
        }
        else if (cleaner == null)
        {
            if (asked)
            {
                title = "Sure?";
                warn = (inDownloads == null ? "" : "Downloads gets emptied too: " + inDownloads + ". ") + "Gone for good.";
                button = "Yes, clean it all";
            }
            else
            {
                if (inDownloads != null) warn = "Also empties Downloads: " + inDownloads;
                say = noHiBit ? "HiBit isn't here, so the registry, junk and empty folders are skipped"
                    : openBrowser != null ? "Close " + openBrowser + " first to clean its cache too" : warn == null && looked ? "Click me or the button" : null;
            }
        }
        else if (!finished) { title = "Cleaning\u2026"; say = cleaner.Busy; }
        else
        {
            warn = cleaner.Problems == "" ? null : cleaner.Problems;
            title = warn == null ? "All clean!" : "Mostly clean";
            say = (cleaner.Freed < 1048576 ? "Nothing big left to free, took " : "Freed " + Folders.Size(cleaner.Freed) + " in ")
                + (cleaner.Seconds < 100 ? cleaner.Seconds + " s" : cleaner.Seconds / 60 + " min " + cleaner.Seconds % 60 + " s");
            button = "Close";
        }

        // The text goes halfway between his feet and what is below it, going by the letters
        // themselves: a line has some empty space above its capitals and below its baseline.
        bool cleaning = cleaner != null && !finished;
        var text = finished ? new[] { title, say, warn } : new[] { title, warn, say };
        var color = finished ? new[] { Color.White, Grey, Orange } : new[] { Color.White, Orange, Grey };
        float at = 0;
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < 3; i++)
                if (!string.IsNullOrEmpty(text[i]))
                    at += Write(g, text[i], i == 0 ? "Segoe UI Semibold" : "Segoe UI", i == 0 ? 14 : 10, color[i], at, pass == 1) + (i == 0 ? 4 : 0);
            at = (172 + ButtonAt.Y + (cleaning ? 15 : 0) - at - 1) / 2;
        }
        var where = Scaled(ButtonAt);
        if (cleaning)
        {
            float h = 8 * s;
            var track = new RectangleF(where.X, where.Y + (where.Height - h) / 2, where.Width, h);
            Pill(g, track, h / 2, Track);
            track.Width = Math.Max(h, track.Width * bar);
            Pill(g, track, h / 2, Blue);
        }
        else
        {
            Pill(g, where, 8 * s, hover == ButtonAt ? LightBlue : Blue);
            float h = Write(g, button, "Segoe UI Semibold", 11, Color.White, 0, false);
            Write(g, button, "Segoe UI Semibold", 11, Color.White, ButtonAt.Y + (ButtonAt.Height - h) / 2, true);
        }
    }

    static void Pill(Graphics g, RectangleF r, float round, Color c)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float d = 2 * round;
        using (var path = new GraphicsPath())
        using (var b = new SolidBrush(c))
        {
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            g.FillPath(b, path);
        }
    }

    // Draws centred text from y down, or only measures it. Returns how tall it is.
    float Write(Graphics g, string text, string font, float size, Color c, float y, bool draw)
    {
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        using (var f = new Font(font, size * s * 4 / 3, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(c))
        using (var format = new StringFormat { Alignment = StringAlignment.Center })
        {
            var where = new RectangleF(14 * s, y * s, (Wide - 28) * s, 200 * s);
            if (draw) g.DrawString(text, f, b, where, format);
            return g.MeasureString(text, f, where.Size, format).Height / s;
        }
    }
#if TEST
    // Draws every state into picture files, without showing a window.
    public static void Pictures(string folder, float scale)
    {
        var w = new Window(scale);
        int now = Environment.TickCount;
        w.looked = true;
        Action<string> shot = name =>
        {
            using (var b = new Bitmap(w.whole.Width, w.whole.Height))
            {
                using (var g = Graphics.FromImage(b)) { g.Clear(Dark); w.Render(g, w.whole); }
                b.Save(Path.Combine(folder, name + ".png"));
            }
        };
        Action<int> run = ms => { for (int t = 0; t < ms; t += 15) { now += 15; w.blob.Step(0.015f); w.blob.Watch(); } };
        w.Begin(now);
        for (int i = 0; i < 6; i++) { shot("open" + i); run(60); }
        run(2000);
        w.blob.EyeX = 5; w.blob.EyeY = 6;
        shot("ready");
        w.inDownloads = "3 files, " + Folders.Size(4617089843); w.openBrowser = "Brave";
        w.hover = ButtonAt; w.blob.Lid(0.28f); run(700);
        shot("ready-files");
        w.asked = true; w.blob.Lid(0.5f); run(700);
        shot("sure");
        w.asked = false; w.hover = RectangleF.Empty; w.noHiBit = true; w.openBrowser = null; w.blob.Lid(0); run(700);
        shot("no-hibit");
        w.inTheWay = true;
        shot("in-the-way");
        w.inTheWay = false;
        w.asked = true; w.inDownloads = null;
        shot("sure-unknown");
        w.asked = false;
        w.cleaner = new Cleaner();
        w.blob.Busy = true; w.blob.Lid(1.75f); w.blob.Kick(3.2f, 1.5f);
        for (int i = 0; i < 12; i++)
        {
            run(120);
            if (i % 3 == 1) w.blob.Feed(Dice);
            w.bar = i / 12f;
            shot("clean" + i.ToString("00"));
        }
        run(900);
        w.cleaner.Over = true; w.cleaner.Freed = 1234567890; w.cleaner.Seconds = 14;
        w.Finish(now);
        for (int i = 0; i < 8; i++) { run(i < 3 ? 60 : 150); shot("done" + i); }
        run(1500);
        shot("done");
        foreach (var part in new[] { "Registry", "Leftover files", "Junk files", "Disk Cleanup" }) w.cleaner.Trouble(part + " took too long", null);
        shot("trouble4");
        w.cleaner = new Cleaner { Over = true, Freed = 1234567890, Seconds = 214 };
        w.cleaner.Trouble("HiBit isn't here, so the registry, junk and empty folders were skipped", null);
        w.cleaner.Trouble("Disk Cleanup took too long", null);
        shot("trouble2");
    }

    // Draws the icon in the sizes Windows uses. Each one is a PNG inside the .ico file.
    public static void MakeIcon(string file)
    {
        int[] sizes = { 16, 20, 24, 32, 40, 48, 72, 128 };
        var pictures = new List<byte[]>();
        foreach (int n in sizes)
            using (var b = new Bitmap(n, n))
            using (var m = new MemoryStream())
            {
                using (var g = Graphics.FromImage(b))
                {
                    float size = n * 1.38f;  // he fills the grid from x 14 to 86 and y 24 to 91
                    new Blob().Draw(g, n / 2f - size / 2, n / 2f - size * 0.575f, size, n < 40);
                }
                b.Save(m, System.Drawing.Imaging.ImageFormat.Png);
                pictures.Add(m.ToArray());
            }
        using (var w = new BinaryWriter(File.Create(file)))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int at = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                w.Write((byte)sizes[i]); w.Write((byte)sizes[i]); w.Write((short)0); w.Write((short)1); w.Write((short)32);
                w.Write(pictures[i].Length); w.Write(at);
                at += pictures[i].Length;
            }
            foreach (var p in pictures) w.Write(p);
        }
    }
#endif
}

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
#if TEST
        if (args.Length == 3 && args[0] == "/pictures") { Window.Pictures(args[1], float.Parse(args[2])); return; }
        if (args.Length == 2 && args[0] == "/icon") { Window.MakeIcon(args[1]); return; }
#endif
        AppDomain.CurrentDomain.UnhandledException += (s, e) => Log.Write("crashed: " + e.ExceptionObject);
        bool first;
        using (new Mutex(true, Here.Name, out first))
        {
            if (first) Window.Run();
            else Window.ShowFirst();
        }
    }
}
