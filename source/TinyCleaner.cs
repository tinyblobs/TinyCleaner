// TinyCleaner: one click throws out everything that can go.
//
//   HiBit Uninstaller   registry, junk files (both tabs) and empty folders, every box ticked
//   Disk Cleanup        every box ticked, which includes the Recycle Bin and Windows.old
//   Folders             Downloads, %TEMP%, Windows\Temp, SoftwareDistribution\Download, Prefetch
//
// Nothing is backed up, so nothing can be undone.
//
// The yellow folder in his mouth is Downloads. Click it and it hops out: he is on a diet
// then and leaves Downloads alone, until the next click. diet.txt next to this program is
// how he remembers. HiBit searches whole drives though, so meanwhile he keeps everything in
// Downloads open, and nobody can delete a file that is open like that.
//
// HiBit has a hands-free mode: "/RCLEAN CLOSE" scans, cleans and closes by itself. Its
// windows are parked off screen meanwhile. It gets settings of its own, which are thrown
// away afterwards along with the backups it makes, so the HiBit you use yourself keeps
// its settings. Without HiBit next to this program, only the other two parts run. The
// button then says "Get HiBit" and gets it from its maker's site.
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
using System.IO.Compression;
using System.Net;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("TinyCleaner")]
[assembly: System.Reflection.AssemblyProduct("TinyCleaner")]
[assembly: System.Reflection.AssemblyFileVersion("1.3.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]  // allows very long paths

// The mascot: the body and jelly springs of the other Tiny apps, as a recycle bin.
// All colours are numbers: see-through, red, green, blue.
class Blob
{
    class Thing { public int Kind; public float Time, Life, X, Y, Size, Spin; }  // for a star, X and Y are how far it flies

    float stretch, stretchSpeed, lean, leanSpeed, lid, lidSpeed, turn, turnSpeed, hop = -0.34f;
    readonly List<Thing> falling = new List<Thing>(), sparks = new List<Thing>();
    public bool Moving, Happy, Sad, Blink, Busy;
    public float EyeX, EyeY, LidWanted;  // the lid is shut at 0 and wide open at 1.75
    public float HopWanted = -0.34f;  // where the Downloads folder is: in his mouth at 0, next to him at 1, or deep inside him
    static readonly SolidBrush brush = new SolidBrush(Color.Empty);  // one of each is enough, only the window's thread uses them
    static readonly Pen pen = new Pen(Color.Empty);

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
        falling.Add(new Thing { Kind = dice.Next(3), X = dice.Next(20, 62), Spin = dice.Next(-260, 260) });
        Moving = true;
    }

    // Stars that fly out from behind him, up and to the sides.
    public void Sparkle(Random dice, int count)
    {
        int first = dice.Next(count);  // a random side, or they would all go left when only a few fit
        for (int i = 0; i < count && sparks.Count < 12; i++)
        {
            double way = (160 + 220 * ((i + first) % count + dice.NextDouble()) / count) * Math.PI / 180;  // spread evenly
            float far = dice.Next(48, 84);
            sparks.Add(new Thing { Life = dice.Next(80, 135) / 100f, X = far * (float)Math.Cos(way), Y = far * 0.85f * (float)Math.Sin(way), Size = dice.Next(30, 78) / 10f, Spin = dice.Next(-220, 220) });
        }
        Moving = true;
    }

    static PointF Place(Thing j) { return new PointF(j.X + (50 - j.X) * j.Time, -32 + 80 * j.Time * j.Time); }

    // The middle of the Downloads folder. While he has it, it moves along with him.
    public PointF Folder()
    {
        float far = Math.Max(0, hop);
        var p = At(45, 35 + 100 * (far - hop));
        return new PointF(p.X * (1 - far) - 15 * far, p.Y * (1 - far) + far * (130 * far - 47));
    }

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
        float way = Limit(HopWanted - hop, seconds / 0.45f), open = LidWanted;
        hop += way;
        if (way < 0 && hop == HopWanted) Kick(-1.7f, 0.8f);  // gulp
        if (hop < 1) open = Math.Max(open, 0.6f + Limit(1.8f * hop, 0.6f));  // the folder keeps it open
        for (; seconds > 0; seconds -= 0.008f)
        {
            float t = Math.Min(seconds, 0.008f);
            stretchSpeed += (-260 * stretch - 9 * stretchSpeed) * t;
            stretch = Limit(stretch + stretchSpeed * t, 0.3f);
            leanSpeed += (-170 * lean - 6.5f * leanSpeed) * t;
            lean = Limit(lean + leanSpeed * t, 0.3f);
            lidSpeed += (170 * (open - lid) - 12 * lidSpeed) * t;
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
        if (Math.Abs(stretch) + Math.Abs(lean) + Math.Abs(lid - open) + Math.Abs(hop - HopWanted) < 0.004f &&
            Math.Abs(stretchSpeed) + Math.Abs(leanSpeed) + Math.Abs(lidSpeed) + turnSpeed < 0.06f)
        {
            stretch = stretchSpeed = lean = leanSpeed = lidSpeed = turnSpeed = 0;
            lid = open;
            Moving = false;
        }
    }

    // Where a point of the resting blob is right now.
    PointF At(float x, float y)
    {
        float up = (91 - y) / 60;
        return new PointF(50 + (x - 50) * (1 - 0.6f * stretch) + lean * 40 * up * up, 91 - (91 - y) * (1 + stretch));
    }
    // Points on a 100 x 100 grid. His feet rest at (50, 91) and the bin opens at y 42.5.
    static PointF[] Points(int from, int count)
    {
        // One character for each x and y, since text takes half the room of numbers. It is ten times the number, plus 120.
        // PowerShell makes new ones: -join (25.1, 42.5 | % { '\u{0:x4}' -f [int]($_ * 10 + 120) })
        const string shapes =
            // back of the opening: 7 points from 0: 25.1 42.5, 25.1 39.7, 36.3 37.5, 50 37.5, 63.7 37.5, 74.9 39.7
            "\u0173\u0221\u0173\u0205\u01e3\u01ef\u026c\u01ef\u02f5\u01ef\u0365\u0205" +
            // front of it: 7 from 6: 74.9 42.5, 74.9 45.3, 63.7 47.5, 50 47.5, 36.3 47.5, 25.1 45.3
            "\u0365\u0221\u0365\u023d\u02f5\u0253\u026c\u0253\u01e3\u0253\u0173\u023d" +
            // body: 13 from 12: 25.1 42.5, 18.8 49.5, 15 60, 16 74, 17 88, 31 91, 50 91, 69 91, 83 88, 84 74, 85 60, 81.2 49.5, 74.9 42.5
            "\u0173\u0221\u0134\u0267\u010e\u02d0\u0118\u035c\u0122\u03e8\u01ae\u0406\u026c\u0406\u032a\u0406\u03b6\u03e8\u03c0\u035c\u03ca\u02d0\u03a4\u0267\u0365\u0221" +
            // lid: 7 from 25: 25.1 42.5, 31.5 35.5, 40.5 32, 50 32, 59.5 32, 68.5 35.5, 74.9 42.5
            "\u0173\u0221\u01b3\u01db\u020d\u01b8\u026c\u01b8\u02cb\u01b8\u0325\u01db\u0365\u0221" +
            // handle, straight lines: 4 from 32: 43 34, 43 27.5, 57 27.5, 57 34
            "\u0226\u01cc\u0226\u018b\u02b2\u018b\u02b2\u01cc" +
            // sheet of paper, around its own middle: 5 from 36: -6 -8, 3 -8, 6 -5, 6 8, -6 8
            "\u003c\u0028\u0096\u0028\u00b4\u0046\u00b4\u00c8\u003c\u00c8" +
            // crumpled ball: 7 from 41: -6 -2, -3 -6, 2 -5, 6 -2, 5 4, 0 6, -5 4
            "\u003c\u0064\u005a\u003c\u008c\u0046\u00b4\u0064\u00aa\u00a0\u0078\u00b4\u0046\u00a0" +
            // creases in it: 3 from 48, 2 from 51: -3 -2, 0 0, -1 3, 1.5 -2.5, 3.2 1
            "\u005a\u0064\u0078\u0078\u006e\u0096\u0087\u005f\u0098\u0082" +
            // lines on the paper: 2 from 53, 55 and 57: -3.4 -2.5, 3.4 -2.5, -3.4 0.9, 3.4 0.9, -3.4 4.3, 0.5 4.3
            "\u0056\u005f\u009a\u005f\u0056\u0081\u009a\u0081\u0056\u00a3\u007d\u00a3" +
            // folder: its tab, 4 from 59, and the rest, 4 from 63: -8 -7, -1 -7, -1 -3, -8 -3, -8 -5, 8 -5, 8 6.5, -8 6.5
            "\u0028\u0032\u006e\u0032\u006e\u005a\u0028\u005a\u0028\u0046\u00c8\u0046\u00c8\u00b9\u0028\u00b9" +
            // star: 8 from 67: 9.9 0, 2.1 2.1, 0 9.9, -2.1 2.1, -9.9 0, -2.1 -2.1, 0 -9.9, 2.1 -2.1
            "\u00db\u0078\u008d\u008d\u0078\u00db\u0063\u008d\u0015\u0078\u0063\u0063\u0078\u0015\u008d\u0063";
        var p = new PointF[count];
        while (--count >= 0)
        {
            int at = 2 * (from + count);
            p[count] = new PointF((shapes[at] - 120) / 10f, (shapes[at + 1] - 120) / 10f);
        }
        return p;
    }
    // The same, moving along with him. The lid can be open.
    PointF[] Shape(int from, int count, float open)
    {
        const float hingeX = 74.9f, hingeY = 42.5f;  // the right end of the opening
        var p = Points(from, count);
        double c = Math.Cos(open), n = Math.Sin(open);
        for (int i = 0; i < count; i++)
        {
            float x = p[i].X - hingeX, y = p[i].Y - hingeY;
            p[i] = At((float)(hingeX + x * c - y * n), (float)(hingeY + x * n + y * c));
        }
        return p;
    }

    public static Color Hex(uint argb) { return Color.FromArgb((int)argb); }
    public static Brush Solid(uint c) { brush.Color = Hex(c); return brush; }
    public static Pen Line(uint c, float width, LineCap cap)
    {
        pen.Color = Hex(c);
        pen.Width = width;
        pen.StartCap = pen.EndCap = cap;
        pen.LineJoin = (LineJoin)cap;  // the corners have the same numbers
        return pen;
    }
    static void Dot(Graphics g, uint c, PointF p, float rx, float ry) { g.FillEllipse(Solid(c), p.X - rx, p.Y - ry, 2 * rx, 2 * ry); }
    static void Curve(Graphics g, float width, PointF p, float rx, float ry, float from, float sweep)
    {
        g.DrawArc(Line(0xFF142A58, width, LineCap.Round), p.X - rx, p.Y - ry, 2 * rx, 2 * ry, from, sweep);
    }
    // Closed shape from two runs of curves, shaded from top to bottom.
    static void Fill(Graphics g, PointF[] a, PointF[] b, float top, float bottom, uint light, uint dark)
    {
        using (var path = new GraphicsPath())
        using (var fill = new LinearGradientBrush(new PointF(0, top), new PointF(0, bottom), Hex(light), Hex(dark)) { WrapMode = WrapMode.TileFlipXY })
        {
            path.AddBeziers(a);
            path.AddBeziers(b);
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

        for (int i = 0; i < sparks.Count; i++)
        {
            var k = sparks[i];
            float left = 1 - k.Time, way = 1 - left * left * left;  // fast at first, then it hangs and drops a little
            Draw(g, 3, new PointF(50 + k.X * way, 58 + k.Y * way + 20 * k.Time * k.Time), k.Spin * way, k.Size * Math.Min(1, left * 1.8f) / 9.9f);
        }
        PointF[] front = Shape(6, 7, 0), edge = Shape(6, 7, lid);
        if (lid > 0.01f) Fill(g, Shape(0, 7, 0), front, 36, 48, 0xFF09224E, 0xFF184A92);
        Draw(g, 1, Folder(), 14 * hop - 14, 1.3f);
        for (int i = 0; i < falling.Count; i++) Draw(g, falling[i].Kind, Place(falling[i]), falling[i].Spin * (1 - falling[i].Time), 1);
        Fill(g, Shape(12, 13, 0), front, 30, 96, 0xFF96D6FF, 0xFF1C7CE8);
        g.DrawBeziers(Line(0xFFCEEBFF, 2.4f, LineCap.Round), front);
        Dot(g, 0x78FFFFFF, At(24.5f, 58), 2.4f, 4.2f);
        if (!small) Arrows(g);
        Face(g, small);

        // The lid, with a soft shadow under its edge while it is shut.
        var state = g.Save();
        g.TranslateTransform(0, 1.8f);
        g.DrawBeziers(Line((uint)(70 * Math.Max(0, 1 - lid * 3)) << 24 | 0x0A3278, 5, LineCap.Round), edge);
        g.Restore(state);
        g.DrawLines(Line(0xFFD6E8FA, 3.6f, LineCap.Round), Shape(32, 4, lid));
        float top = At(50, 32).Y;
        Fill(g, Shape(25, 7, lid), edge, lid > 0.5f ? top - 40 : top, lid > 0.5f ? top + 14 : top + 17, 0xFFFFFFFF, 0xFFCEE4F9);
        g.DrawBeziers(Line(0xFFF6FBFF, 4.4f, LineCap.Round), edge);

        g.Restore(before);
    }

    void Face(Graphics g, bool small)
    {
        const uint ink = 0xFF142A58;
        for (int side = -1; side <= 1; side += 2)
        {
            Dot(g, 0x96FF8CB0, At(50 + side * 19.5f, 69.5f), 4.6f, 2.4f);
            var eye = At(50 + side * 10 + EyeX / 4, 62 + EyeY / 4);
            if (Happy) Curve(g, 2.2f, new PointF(eye.X, eye.Y + 2), 4, 3.5f, 200, 140);
            else if (Blink) Curve(g, 2.2f, new PointF(eye.X, eye.Y - 1), 4, 3, 20, 140);
            else
            {
                float r = small ? 5 : Busy ? 4.4f : 3.8f;
                Dot(g, ink, eye, r, r * (1 + stretch));
                if (!small) Dot(g, 0xFFFFFFFF, new PointF(eye.X + 1.2f, eye.Y - 1.3f), 1.15f, 1.15f);
            }
        }
        var mouth = At(50 + EyeX / 8, 65.4f + EyeY / 8 + (Sad ? 6 : 0));
        if (Happy || Busy)
        {
            float r = Happy ? 4.6f : 3.6f;
            g.FillPie(Solid(ink), mouth.X - r, mouth.Y + 1 - r, 2 * r, 2 * r, 0, 180);
        }
        else Curve(g, small ? 3 : 2.3f, mouth, 4.6f, 3.7f, Sad ? 205 : 25, 130);
    }

    // The recycling sign on his belly. It turns while he works.
    void Arrows(Graphics g)
    {
        const float r = 5.8f;
        var c = At(50, 80.6f);
        for (int i = 0; i < 3; i++)
        {
            float a = -90 + turn * 57.3f + i * 120;
            g.DrawArc(Line(0xF0FFFFFF, 2.2f, LineCap.Flat), c.X - r, c.Y - r, 2 * r, 2 * r, a, 64);
            var tip = new PointF[3];
            for (int k = -1; k < 2; k++)
            {
                double e = (a + 62) * Math.PI / 180 + 0.72 * (1 - k * k);  // the middle one points ahead
                float far = r + 2.7f * k;
                tip[k + 1] = new PointF(c.X + far * (float)Math.Cos(e), c.Y + far * (float)Math.Sin(e));
            }
            g.FillPolygon(Solid(0xF0FFFFFF), tip);
        }
    }

    // A sheet of paper, a folder, a crumpled ball or a star.
    static void Draw(Graphics g, int kind, PointF at, float turned, float size)
    {
        var state = g.Save();
        g.TranslateTransform(at.X, at.Y);
        g.RotateTransform(turned);
        g.ScaleTransform(size, size);
        if (kind == 0)
        {
            g.FillPolygon(Solid(0xFFFAFCFF), Points(36, 5));
            for (int i = 53; i < 59; i += 2) g.DrawLines(Line(0xFF96B0CE, 1.3f, LineCap.Round), Points(i, 2));
        }
        else if (kind == 1)
        {
            g.FillPolygon(Solid(0xFFEEB23A), Points(59, 4));
            g.FillPolygon(Solid(0xFFFFD162), Points(63, 4));
        }
        else if (kind == 3) g.FillPolygon(Solid(0xFFFFE278), Points(67, 8));
        else
        {
            g.FillPolygon(Solid(0xFFE2E9F2), Points(41, 7));
            g.DrawLines(Line(0xFFA0B2C8, 1.1f, LineCap.Round), Points(48, 3));
            g.DrawLines(Line(0xFFA0B2C8, 1.1f, LineCap.Round), Points(51, 2));
        }
        g.Restore(state);
    }
}

static class Here
{
    public static readonly string Exe = System.Reflection.Assembly.GetExecutingAssembly().Location, Folder = Path.GetDirectoryName(Exe), Note = Folder + "\\diet.txt";
    public static bool Diet = File.Exists(Note);  // then Downloads stays
#if TEST
    // Tests can run side by side, each with a folder of its own.
    public static readonly string Root = Environment.GetEnvironmentVariable("TINYCLEANER_ROOT") ?? @"C:\TinyCleanerTest";
    public static readonly string Name = "TinyCleaner" + Root.Replace('\\', ' ');
#else
    public static readonly string Name = "TinyCleaner";  // of the window and of the lock that keeps it to one at a time
#endif
}

static class Log
{
    [MethodImpl(MethodImplOptions.Synchronized)]  // one thread at a time
    public static void Write(string text)
    {
        try
        {
            string log = Path.ChangeExtension(Here.Exe, ".log");
            if (File.Exists(log) && new FileInfo(log).Length > 64 * 1024) File.Delete(log);
            File.AppendAllText(log, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "  " + text + "\r\n");
        }
        catch (Exception) { }  // he works without it too
    }
}

// Everything that Windows calls is one of these, to save space. The names fit the window below. Helper gets told
// something else, and leaving out the rest of it is fine in a 64-bit program.
delegate IntPtr Procedure(IntPtr window, uint message, IntPtr w, IntPtr l);

// Another program doing part of the work, with its windows kept out of the way.
static class Helper
{
    [DllImport("user32.dll")]
    static extern bool EnumChildWindows(IntPtr window, Procedure call, IntPtr data);
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr window, out int process);
    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")]
    public static extern bool IsWindowEnabled(IntPtr window);

    [DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr window, int[] box);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetClassName(IntPtr window, StringBuilder text, int size);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SendMessageTimeout(IntPtr window, uint message, IntPtr w, StringBuilder l, uint flags, uint wait, out IntPtr result);
    [DllImport("user32.dll")]
    static extern bool PostMessage(IntPtr window, uint message, IntPtr w, IntPtr l);
    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr window, int how);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string kind, string title);
    [DllImport("user32.dll")]
    public static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

    [DllImport("user32.dll")]
    static extern IntPtr SetWinEventHook(uint from, uint to, IntPtr module, Procedure call, int process, uint thread, uint flags);
    [DllImport("user32.dll")]
    static extern bool UnhookWinEvent(IntPtr hook);
    [DllImport("user32.dll")]
    static extern uint MsgWaitForMultipleObjects(uint count, ref IntPtr handle, bool all, uint wait, uint what);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool PeekMessage(byte[] message, IntPtr window, uint from, uint to, uint remove);
    [DllImport("user32.dll")]
    static extern IntPtr GetAncestor(IntPtr window, uint which);
    [DllImport("user32.dll")]
    static extern void keybd_event(byte x, byte y, uint how, uint data);
    [DllImport("kernel32.dll")]
    static extern IntPtr CreateJobObject(IntPtr security, IntPtr name);
    [DllImport("kernel32.dll")]
    static extern bool SetInformationJobObject(IntPtr group, int what, int[] limits, int size);
    [DllImport("kernel32.dll")]
    static extern bool AssignProcessToJobObject(IntPtr group, IntPtr process);
    [DllImport("kernel32.dll")]
    static extern bool GetProcessIoCounters(IntPtr process, long[] counts);

    // Everything in a window, or every window on the screen if it is none.
    static List<IntPtr> Inside(IntPtr window)
    {
        var found = new List<IntPtr>();
        EnumChildWindows(window, (w, b, c, d) => { found.Add(w); return (IntPtr)1; }, IntPtr.Zero);
        return found;
    }

    // Visible controls of one kind, from left to right.
    public static List<IntPtr> Controls(IntPtr window, string kind)
    {
        List<IntPtr> found = new List<IntPtr>(), all = Inside(window);
        for (int i = 0; i < all.Count; i++)
            if (IsWindowVisible(all[i]) && Kind(all[i]) == kind)
            {
                int at = 0;
                while (at < found.Count && Box(found[at])[0] <= Box(all[i])[0]) at++;
                found.Insert(at, all[i]);
            }
        return found;
    }
    public static int[] Box(IntPtr window) { var box = new int[4]; GetWindowRect(window, box); return box; }  // left, top, right, bottom
    static string Kind(IntPtr window) { var s = new StringBuilder(100); GetClassName(window, s, 100); return s.ToString(); }

    // Empty if the program is too busy to answer.
    public static string Text(IntPtr window, uint wait)
    {
        var s = new StringBuilder(300);
        IntPtr result;
        SendMessageTimeout(window, 0xD, (IntPtr)300, s, 3, wait, out result);  // WM_GETTEXT
        return s.ToString();
    }
    public static void Press(IntPtr button) { PostMessage(GetAncestor(button, 1), 0x111, IntPtr.Zero, button); }  // WM_COMMAND
    // Opens the second tab. Says whether that one is open now.
    public static bool SecondTab(IntPtr tabs)
    {
        IntPtr open;
        SendMessageTimeout(tabs, 0x1330, (IntPtr)1, null, 3, 1000, out open);
        SendMessageTimeout(tabs, 0x130B, IntPtr.Zero, null, 3, 1000, out open);
        return open == (IntPtr)1;
    }
    public static void Post(IntPtr window, uint message) { PostMessage(window, message, IntPtr.Zero, IntPtr.Zero); }
    // Moves it off screen and behind all others, or it would be next in line for the keyboard when he is minimized.
    // Doesn't ask the window first: a busy one would only answer after it has shown up.
    public static void Park(IntPtr window) { if (Box(window)[0] > -29000) SetWindowPos(window, (IntPtr)1, -30000, -30000, 0, 0, 0x411); }

    // Waits until the program is done. look gets each of its windows over and over and
    // returns null, or what went wrong, which stops the program.
    // After idle seconds without doing anything at all it counts as stuck, unless idle is 0.
    // The answer is null if all went well.
    public static string Run(ProcessStartInfo start, int seconds, int idle, Func<IntPtr, string, string> look)
    {
        string trouble = null;
        using (var p = Process.Start(start))
        {
            IntPtr handle = p.Handle, hook = IntPtr.Zero;
            bool pressed = false;
            AssignProcessToJobObject(Group, handle);
            // Windows reports each new window and progress bar, soon enough to move it before it can be seen.
            Procedure news = (a, b, w, part) =>
            {
                // A program that just started may take the keyboard from others, but not once a key has been pressed.
                // So this presses one that no keyboard has.
                if (!pressed)
                {
                    pressed = true;
                    keybd_event(0xE8, 0, 0, 0);
                    keybd_event(0xE8, 0, 2, 0);
                }
                IntPtr top = GetAncestor(w, 2);
                if ((int)(long)part == 0 && trouble == null && (w == top || Kind(w) == "msctls_progress32")) trouble = look(top, Kind(top));
                return top;  // nobody asks
            };
            try
            {
                hook = SetWinEventHook(0x8000, 0x8002, IntPtr.Zero, news, p.Id, 0, 0);  // made, gone, shown
                var message = new byte[48];
                int begun = Environment.TickCount, active = begun;
                var counts = new long[6];
                long files = 0;
                double used = 0;
                while (!p.WaitForExit(0))
                {
                    MsgWaitForMultipleObjects(1, ref handle, false, 15, 0x4FF);
                    while (PeekMessage(message, IntPtr.Zero, 0, 0, 1)) { }  // this is where news gets called
                    if (trouble == null && Environment.TickCount - begun > seconds * 1000) trouble = "took too long";
                    GetProcessIoCounters(handle, counts);
                    double now = p.TotalProcessorTime.TotalMilliseconds;
                    long sum = counts[0] + counts[1] + counts[2];
                    if (sum != files || now - used > 200)  // being looked at takes it a little time too
                    {
                        files = sum;
                        used = now;
                        active = Environment.TickCount;
                    }
                    else if (trouble == null && idle > 0 && Environment.TickCount - active > idle * 1000)
                    {
                        Log.Write("HiBit " + start.Arguments + " did nothing");
                        trouble = HiBit.Error;
                    }
                    var all = Inside(IntPtr.Zero);
                    for (int i = 0; i < all.Count && trouble == null; i++)
                    {
                        int owner;
                        GetWindowThreadProcessId(all[i], out owner);
                        if (owner == p.Id) trouble = look(all[i], Kind(all[i]));
                    }
                    if (trouble == null) continue;
                    try { p.Kill(); p.WaitForExit(5000); }
                    catch (Exception) { }  // it ended just now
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
        var limits = new int[36];
        limits[4] = 0x2000;  // the flags
        IntPtr group = CreateJobObject(IntPtr.Zero, IntPtr.Zero);
        SetInformationJobObject(group, 9, limits, 144);
        return group;
    }
}

class HiBit
{
    public static readonly string Error = "hit an error";
    static readonly string Key = @"Software\HiBit Uninstaller", Data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HiBit Uninstaller");

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr CreateFile(string name, uint access, uint share, IntPtr security, uint how, uint flags, IntPtr template);
    [DllImport("kernel32.dll")]
    public static extern bool CloseHandle(IntPtr handle);

    string exe, copyFolder;
    bool ourKey, ourFolder;
    readonly DateTime started = DateTime.Now;
    readonly List<object[]> undo = new List<object[]>();  // key, name and old value, newest first, since some are set twice

    // Next to this program, in a folder next to it, or installed.
    public static HiBit Find()
    {
        string here = Here.Folder;
        var places = new List<string> { here };
        places.AddRange(Directory.GetDirectories(here));
        places.Add(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) + @"\HiBit Uninstaller");
        places.Add(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) + @"\HiBit Uninstaller");
        for (int i = 0; i < places.Count; i++)
            try
            {
                foreach (var file in Directory.GetFiles(places[i], "HiBitUninstaller*.exe"))
                    if (Path.GetFileName(file).IndexOf("setup", StringComparison.OrdinalIgnoreCase) < 0) return new HiBit { exe = file };
            }
            catch (Exception) { }  // no such folder
        return null;
    }

    // Ticks every box. HiBit reads these settings when it starts.
    public void Prepare()
    {
        // With a data folder next to it, it would use the settings in there. Start it from elsewhere then.
        if (Directory.Exists(Path.Combine(Path.GetDirectoryName(exe), "HiBitUninstaller")))
        {
            copyFolder = Path.Combine(Here.Folder, "hibit-copy");
            Directory.CreateDirectory(copyFolder);
            string copy = Path.Combine(copyFolder, Path.GetFileName(exe));
            File.Copy(exe, copy, true);
            exe = copy;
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

#if TEST
        const int tick = 0;  // only the planted things, see below
#else
        const int tick = 1;
#endif
        foreach (var tool in new[] { "Registry Cleaner", "Junk Files Cleaner", "Empty Folder Cleaner" })
        {
            Set(tool, "LeftForm", -5000);
            Set(tool, "TopForm", -5000);
            for (int i = 0; i < 40; i++) Set(tool, (tool[0] == 'E' ? "CheckBoxD" : "CheckBox") + i, tick);
        }
        // It reads drives directly and stops with an error on ones that don't allow that, such as
        // cloud drives, so leave those out. In the empty folder list, box 0 comes before the drives.
        int n = 0;
        foreach (var drive in DriveInfo.GetDrives())
        {
            if (drive.DriveType != DriveType.Fixed) continue;
            IntPtr handle = CreateFile(@"\\.\" + drive.Name.Substring(0, 2), 0x80000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            CloseHandle(handle);
            bool ok = handle != (IntPtr)(-1) && drive.IsReady && drive.DriveFormat == "NTFS";
            if (!ok) Log.Write("HiBit can't read drive " + drive.Name);
            Set("Junk Files Cleaner", "CheckBoxD" + n, ok ? 1 : 0);
            Set("Empty Folder Cleaner", "CheckBoxD" + ++n, ok ? tick : 0);
        }
#if TEST
        Set("Registry Cleaner", "CheckBox6", 1);
        Set("Junk Files Cleaner", "CheckBox21", 1);
        Directory.CreateDirectory(Data + @"\Empty Folder Cleaner");
        Directory.CreateDirectory(Data + @"\Junk Files Cleaner");
        File.WriteAllText(Data + @"\Empty Folder Cleaner\FList.dbs", Here.Root + "\\empty\\\r\n" + Folders.Downloads() + "\\\r\n", Encoding.Unicode);
        Set("Empty Folder Cleaner", "CheckBoxD" + (n + 1), 1);  // those folders come after the drives
        Set("Empty Folder Cleaner", "CheckBoxD" + (n + 2), 1);
        File.WriteAllText(Data + @"\Junk Files Cleaner\Masklist.dbs", "*.tinycleanertest,Temporary file\r\n", Encoding.Default);
#endif
    }

    void Set(string tool, string name, int value)
    {
        string path = Key + "\\" + tool;
        using (var k = Registry.CurrentUser.CreateSubKey(path))
        {
            object was = k.GetValue(name);
            if (was is int && (int)was < -4000) was = null;  // never put a parked window back
            undo.Insert(0, new[] { path, name, was });
            k.SetValue(name, value);
        }
    }

    public void TidyUp()
    {
        if (ourFolder) Folders.Remove(Data);  // before the key: if this gets cut short, the mark in there tells the next run whose it is
        if (ourKey) Registry.CurrentUser.DeleteSubKeyTree(Key, false);
        else
            for (int i = 0; i < undo.Count; i++)
            {
                var old = undo[i];
                using (var k = Registry.CurrentUser.CreateSubKey((string)old[0]))
                    if (old[2] == null) k.DeleteValue((string)old[1], false); else k.SetValue((string)old[1], old[2]);
            }
        if (copyFolder != null) Folders.Remove(copyFolder);
        if (!ourFolder && Directory.Exists(Data))
            foreach (var file in Directory.GetFiles(Data, "Backup *", SearchOption.AllDirectories))
                if (File.GetLastWriteTime(file) >= started) File.Delete(file);
    }

    string Run(string arguments, int seconds, Func<IntPtr, string, string> drive)
    {
        var start = new ProcessStartInfo(exe, arguments) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe) };
        // Its taskbar button has to stay: it shows progress there and crashes if the button is gone.
        var since = new Dictionary<IntPtr, int>();
        bool starting = true;
        Monitor.Enter(this);  // they all write the same language file first, so the next one starts once this one's window is up
        try { return Helper.Run(start, seconds, 45, (w, kind) =>  // it can fail without a word: its window is up, but nothing ever starts
        {
            if (!Helper.IsWindowVisible(w) || kind == "TApplication") return null;
            if (kind != "TRegistryCleanerForm" && kind != "TJFCleanerForm" && kind != "TEmptyFolderForm")
            {
                int first;
                if (!since.TryGetValue(w, out first)) since[w] = first = Environment.TickCount;
                if (kind != "#32770" && (!kind.StartsWith("T") || Environment.TickCount - first < 5000)) return null;  // it may go away by itself
                var said = new StringBuilder(kind + " " + Helper.Text(w, 3000));  // it never asks anything in this mode, so this is an error
                var texts = Helper.Controls(w, "Static");
                for (int i = 0; i < texts.Count; i++) said.Append(" | " + Helper.Text(texts[i], 3000));
                Log.Write("HiBit " + arguments + " showed: " + said);
                return Error;
            }
            if (starting) { Monitor.Exit(this); starting = false; }
            Helper.Park(w);
            string title = Helper.Text(w, 200);
            if (title.Length > 1 && title[0] == '[' && char.IsDigit(title[1])) Helper.Post(w, 0x10);  // nothing found: it counts down from 10 before closing
            else if (drive != null) return drive(w, title);
            return null;
        }); }
        finally { if (starting) Monitor.Exit(this); }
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
        int last = Environment.TickCount;
        return Run("/JCLEAN RUN", 1800, (w, title) =>
        {
            if (step == 4 || Environment.TickCount - last < 150) return null;
            if (step == 0)
            {
                var tabs = Helper.Controls(w, "TPageControl");
                if (tabs.Count == 0) return null;
                if (Helper.SecondTab(tabs[0])) step = 1;
                last = Environment.TickCount;
                return null;
            }
            var buttons = Helper.Controls(w, "TButton");
            if (buttons.Count != 3) return null;
            string now = Helper.Text(buttons[0], 200);
            if (now == "") { last = Environment.TickCount; return null; }  // too busy to answer, maybe it hasn't even got to the click yet
            if (step == 1)
            {
                rest = now;
                Helper.Press(buttons[0]);
            }
            else
            {
                // The first button says Stop while it scans and is off while it cleans.
                // Clean goes off again when nothing is left. Files in use stay in the list.
                bool working = now != rest || !Helper.IsWindowEnabled(buttons[0]), left = Helper.IsWindowEnabled(buttons[1]);
                worked |= working;
                if (working || (!worked && (step == 2 || left) && Environment.TickCount - last < 1500)) return null;
                if (step == 2 && left) Helper.Press(buttons[1]);
                else { Helper.Post(w, 0x10); step = 3; }  // WM_CLOSE
            }
            step++;
            worked = false;
            last = Environment.TickCount;
            return null;
        });
    }
}

static class DiskCleanup
{
    // Ticks every box under a number of our own, runs that and takes the ticks away again.
    public static string Run()
    {
        string exe = Environment.GetFolderPath(Environment.SpecialFolder.System) + "\\cleanmgr.exe";
        if (!File.Exists(exe)) return "isn't on this PC";
        if (Process.GetProcessesByName("cleanmgr").Length > 0) return "was already open, so it was skipped";  // a second one quits right away
        try
        {
            EachBox(true);
            var start = new ProcessStartInfo(exe, "/sagerun:7710") { WindowStyle = ProcessWindowStyle.Hidden };
            var nudged = new Dictionary<IntPtr, int>();
            return Helper.Run(start, 3600, 0, (w, kind) =>  // old Windows updates can take very long, and it only waits for them
            {
                // Only its progress windows. If it ever asks something, that has to stay visible.
                if (Helper.FindWindowEx(w, IntPtr.Zero, "msctls_progress32", null) == IntPtr.Zero) return null;
                Helper.Park(w);
                if (Helper.IsWindowVisible(w)) Helper.ShowWindow(w, 0);
                // While hidden, a window can sleep through the news that it is done, and then this never ends.
                int last;
                if (nudged.TryGetValue(w, out last) && Environment.TickCount - last < 500) return null;
                Helper.Post(w, 0);  // an empty message
                nudged[w] = Environment.TickCount;
                return null;
            });
        }
        finally { EachBox(false); }
    }

    static void EachBox(bool tick)
    {
        string flag = "StateFlags7710";
        using (var boxes = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VolumeCaches"))
            foreach (var name in boxes.GetSubKeyNames())
                try
                {
                    using (var k = boxes.OpenSubKey(name, true))
                        if (!tick) k.DeleteValue(flag, false);
#if TEST
                        else k.SetValue(flag, name == "TinyCleanerTest" ? 2 : 0);
#else
                        else k.SetValue(flag, Here.Diet && name == "DownloadsFolder" ? 0 : 2);
#endif
                }
                catch (Exception) { Log.Write("no access to " + name); }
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
        // Each of these is -1 when it isn't in there.
        if (temp.IndexOf(@"\temp\", StringComparison.OrdinalIgnoreCase) + temp.IndexOf(@"\tmp\", StringComparison.OrdinalIgnoreCase) > -2) folders.Insert(0, temp);
        else Log.Write("left alone: " + temp);
        return folders;
#endif
    }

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
        var folders = ToEmpty();
        for (int i = 0; i < folders.Count; i++)
            if ((Here.Folder + "\\").StartsWith(Path.GetFullPath(folders[i]).TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    public static string Empty()
    {
        int kept = 0;
        var folders = ToEmpty();
        for (int i = 0; i < folders.Count; i++)
            if (!(Here.Diet && folders[i] == Downloads())) Empty(new DirectoryInfo(@"\\?\" + folders[i]), ref kept, "desktop.ini");  // that gives Downloads its name and icon
        if (kept > 0) Log.Write(kept + " in use, kept");
        return null;
    }

    // Deletes what is inside. Skips what is in use and never follows a link out of the folder.
    static void Empty(DirectoryInfo folder, ref int kept, string spare)
    {
        foreach (var item in Inside(folder))
        {
            if (item.Name.Equals(spare, StringComparison.OrdinalIgnoreCase)) continue;
            try
            {
                var sub = item as DirectoryInfo;
                bool link = (item.Attributes & FileAttributes.ReparsePoint) != 0;
                if (sub != null && !link) Empty(sub, ref kept, null);
                if (!link && (item.Attributes & FileAttributes.ReadOnly) != 0) item.Attributes = FileAttributes.Normal;
                item.Delete();
            }
            catch (Exception) { kept++; }
        }
    }

    static FileSystemInfo[] Inside(DirectoryInfo folder)
    {
        try { return folder.GetFileSystemInfos(); }
        catch (Exception) { return new FileSystemInfo[0]; }
    }

    public static void Remove(string folder)
    {
        int kept = 0;
        var all = new DirectoryInfo(folder);
        for (int i = 0; i < 20 && Directory.Exists(folder); i++)
        {
            if (i > 0) Thread.Sleep(100);  // something may still be letting go of a file
            Empty(all, ref kept, null);
            try { all.Delete(); }
            catch (Exception) { }
        }
        if (Directory.Exists(folder)) Log.Write("couldn't remove " + folder);
    }

    // With a list, it also keeps everything in there open. Nobody else can delete it then.
    public static void Measure(DirectoryInfo folder, ref int files, ref long bytes, List<object[]> held)
    {
        foreach (var item in Inside(folder))
        {
            if (held != null) held.Add(new object[] { item, HiBit.CreateFile(item.FullName, 0x10000, 3, IntPtr.Zero, 3, 0x2200000, IntPtr.Zero) });
            var file = item as FileInfo;
            if (file != null) { if ((file.Attributes & FileAttributes.System) == 0) { files++; bytes += file.Length; } }
            else if ((item.Attributes & FileAttributes.ReparsePoint) == 0) Measure((DirectoryInfo)item, ref files, ref bytes, held);
        }
    }

    public static string Size(long bytes)
    {
        double mb = bytes / 1048576.0;
        // A space that keeps the unit on the same line.
        return mb >= 1000 ? (mb / 1024).ToString("0.0") + "\u00A0GB" : mb >= 1 ? mb.ToString("0") + "\u00A0MB" : Math.Max(1, bytes / 1024) + "\u00A0KB";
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

    // Several threads use the lists, so only one at a time gets in here.
    [MethodImpl(MethodImplOptions.Synchronized)]
    public float Progress() { return Over ? 1 : (finished + busy.Count * 0.4f) / parts; }
    [MethodImpl(MethodImplOptions.Synchronized)]
    public string Busy() { return string.Join(", ", busy); }
    [MethodImpl(MethodImplOptions.Synchronized)]
    public string Problems()
    {
        return problems.Count < 4 ? string.Join("\n", problems)  // there is room for three lines
            : problems[0] + "\n" + problems[1] + "\nand " + (problems.Count - 2) + " more, see TinyCleaner.log";
    }
    [MethodImpl(MethodImplOptions.Synchronized)]
    public void Trouble(string what, Exception e)
    {
        Log.Write(what + (e == null ? "" : ": " + e));
        problems.Add(what);
    }

    public void Start(bool get)
    {
        if (get)
        {
            parts = 100;
            busy.Add("from hibitsoft.ir");
        }
        new Thread(get ? (ThreadStart)Get : Run) { IsBackground = true }.Start();
    }

#if TEST
    public void Pretend(int percent) { parts = 100; finished = percent; busy.Add("from hibitsoft.ir"); }
#endif

    // Gets the portable HiBit from its maker's site and puts it next to this program.
    void Get()
    {
        try
        {
            string site = "https://www.hibitsoft.ir/";
#if TEST
            site = Environment.GetEnvironmentVariable("TINYCLEANER_SITE") ?? site;
#endif
            string link = site + Regex.Match(new WebClient().DownloadString(site + "Uninstaller.html"), @"HiBitUninstaller/[\w.-]*Portable[\w.-]*zip").Value;
            using (var answer = WebRequest.Create(link).GetResponse())
            using (var from = answer.GetResponseStream())
            {
                from.ReadTimeout = 20000;  // in case the Wi-Fi goes away meanwhile
                var zip = new MemoryStream();
                var some = new byte[65536];
                for (int n; (n = from.Read(some, 0, some.Length)) > 0; finished = (int)(zip.Length * 100 / answer.ContentLength)) zip.Write(some, 0, n);
                var files = new ZipArchive(zip).Entries;
                for (int i = 0; i < files.Count; i++)
                    if (files[i].Name.EndsWith(".exe"))
                    {
                        string to = Path.Combine(Here.Folder, files[i].Name);
                        using (var packed = files[i].Open())
                        using (var half = File.Create(to + "~")) packed.CopyTo(half);
                        File.Move(to + "~", to);  // so there is never half a program
                    }
            }
            if (HiBit.Find() == null) throw new IOException(link);
            Log.Write("got " + link);
        }
        catch (Exception e) { Trouble("couldn't get HiBit", e); }
        Over = true;
    }

    Thread Go(string name, Func<string> work)
    {
        lock (this) busy.Add(name);
        var t = new Thread(() =>
        {
            int begun = Environment.TickCount;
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
            Log.Write(name + ": " + (trouble ?? "done") + ", " + ((Environment.TickCount - begun) / 1000.0).ToString("0.0") + " s");
            lock (this)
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

    static long Free()
    {
        long sum = 0;
        foreach (var d in DriveInfo.GetDrives())
            try { if (d.DriveType == DriveType.Fixed && d.IsReady) sum += d.AvailableFreeSpace; }
            catch (Exception) { }  // unplugged just now
        return sum;
    }

    void Run()
    {
        int begun = Environment.TickCount;
        long before = Free();
        Log.Write("started");
        HiBit hibit = null;
        bool ready = false;
        var held = new List<object[]>();  // everything in Downloads, each with the handle that keeps it there
        int files = 0;
        long bytes = 0;
        if (Here.Diet) Folders.Measure(new DirectoryInfo(@"\\?\" + Folders.Downloads()), ref files, ref bytes, held);  // the helpers search there too
        try
        {
            hibit = HiBit.Find();
            if (hibit != null) { hibit.Prepare(); ready = true; }
            else Trouble("HiBit isn't here, so the registry, junk and empty folders were skipped", null);
        }
        catch (Exception e) { Trouble("HiBit couldn't be set up", e); }
        parts = ready ? 6 : 2;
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
            Go("Temp folders" + (Here.Diet ? null : ", Downloads"), Folders.Empty).Join();  // not before the others are done, because they use %TEMP% too
            if (ready) Go("Empty folders", hibit.CleanEmptyFolders).Join();  // last, since the rest leaves some behind
        }
        catch (Exception e) { Trouble("Something went wrong, see the log", e); }
        try { if (hibit != null) hibit.TidyUp(); }
        catch (Exception e) { Trouble("HiBit's settings couldn't be tidied up", e); }
        for (int i = 0; i < held.Count; i++)
            try
            {
                var item = (FileSystemInfo)held[i][0];
                HiBit.CloseHandle((IntPtr)held[i][1]);
                // HiBit couldn't delete it, but it may have taken away that it is hidden or read-only.
                if (new FileInfo(item.FullName).Attributes != item.Attributes) item.Attributes = item.Attributes;
            }
            catch (Exception) { }  // gone, such as a download that got its real name meanwhile
        Freed = Free() - before;
        Seconds = (Environment.TickCount - begun + 500) / 1000;
        Log.Write("finished, freed " + Folders.Size(Math.Max(0, Freed)).Replace('\u00A0', ' ') + " in " + Seconds + " s");
        Over = true;
    }
}

class Window
{
    static readonly Random Dice = new Random();

    // Plain Windows calls. Windows Forms takes half a second to load on a PC without its precompiled files.
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Kind { public uint Style; public Procedure Procedure; public long Extra; public IntPtr Program, Icon, Cursor, Back; public string Menu, Name; }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr GetModuleHandle(string name);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern ushort RegisterClass(ref Kind kind);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr CreateWindowEx(uint extra, string kind, string title, uint style, int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr program, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr DefWindowProc(IntPtr window, uint message, IntPtr w, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetMessage(byte[] message, IntPtr window, uint from, uint to);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr DispatchMessage(byte[] message);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr LoadIcon(IntPtr program, IntPtr name);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr LoadCursor(IntPtr program, IntPtr name);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool SystemParametersInfo(uint what, uint size, int[] box, uint flags);

    [DllImport("user32.dll")]
    static extern void PostQuitMessage(int code);
    [DllImport("user32.dll")]
    static extern bool DestroyWindow(IntPtr window);
    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")]
    static extern IntPtr SetTimer(IntPtr window, IntPtr id, uint wait, IntPtr procedure);
    [DllImport("user32.dll")]
    static extern bool InvalidateRect(IntPtr window, int[] box, bool erase);
    [DllImport("user32.dll")]
    static extern IntPtr BeginPaint(IntPtr window, int[] paint);
    [DllImport("user32.dll")]
    static extern bool EndPaint(IntPtr window, int[] paint);
    [DllImport("user32.dll")]
    static extern bool GetCursorPos(out Point at);

    [DllImport("user32.dll")]
    static extern IntPtr WindowFromPoint(Point at);
    [DllImport("user32.dll")]
    static extern IntPtr SetCursor(IntPtr cursor);
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr window, int what, ref int value, int size);

    readonly float s;  // screen scaling, 1.5 at 150%
    readonly Rectangle whole;
    readonly int split;  // the blob is above this height, the text and button are below it
    readonly Blob blob = new Blob();
    readonly Procedure procedure;  // kept here, because Windows goes on calling it
    IntPtr window, hand;
    Cleaner cleaner;  // null until he starts
    bool finished, looked, asked, noHiBit, getting, failed, inTheWay;
    volatile bool news;
    string inDownloads, openBrowser;
    int hover, line, tall;  // what the mouse is on, and where the text about Downloads is, which can be clicked like the folder
    int opened, last, blinkAt, happyUntil, feedAt;
    uint wait;
    float bar;

    Window(float scale)
    {
        s = scale;
        whole = new Rectangle(0, 0, (int)(280 * s), (int)(336 * s));
        split = (int)(180 * s);
        procedure = Answer;
    }

    // Opens the window and comes back when it is closed.
    public static void Run()
    {
        var w = new Window(new Bitmap(1, 1).HorizontalResolution / 96);  // a new picture gets the scaling of the screen
        w.Open();
        var message = new byte[48];
        while (GetMessage(message, IntPtr.Zero, 0, 0) > 0) DispatchMessage(message);
        GC.KeepAlive(w);  // Windows calls into it, which the garbage collector can't see
    }

    void Open()
    {
        inTheWay = Folders.InTheWay();
        var fonts = new Thread(() =>  // getting the fonts ready takes as long as drawing him, so do both at once
        {
            using (var b = new Bitmap(1, 1))
            using (var g = Graphics.FromImage(b)) Write(g, "a", 14, 0, 0, true);
        });
        fonts.Start();
        IntPtr program = GetModuleHandle(null);
        hand = LoadCursor(IntPtr.Zero, (IntPtr)32649);
        var kind = new Kind { Procedure = procedure, Program = program, Icon = LoadIcon(program, (IntPtr)32512), Cursor = LoadCursor(IntPtr.Zero, (IntPtr)32512), Name = Here.Name };
        RegisterClass(ref kind);
        var area = new int[4];
        SystemParametersInfo(0x30, 0, area, 0);  // the screen without the taskbar: left, top, right, bottom
        window = CreateWindowEx(0, kind.Name, "TinyCleaner", 0x800A0000,  // no frame, but can be minimized
            (area[0] + area[2] - whole.Width) / 2, (area[1] + area[3] - whole.Height) / 2, whole.Width, whole.Height,
            IntPtr.Zero, IntPtr.Zero, program, IntPtr.Zero);
        int round = 2;
        DwmSetWindowAttribute(window, 33, ref round, 4);
        using (var warm = new Bitmap(whole.Width, whole.Height))
        using (var g = Graphics.FromImage(warm)) Render(g, 0, 999);  // the first drawing is slow, so do that before anyone sees the window
        fonts.Join();
        blob.Open();
        last = Environment.TickCount;
        blinkAt = last + 2500;
#if TEST
        string quiet = Environment.GetEnvironmentVariable("TINYCLEANER_QUIET");  // where to show it without taking the keyboard
        if (quiet != null)
        {
            Helper.SetWindowPos(window, IntPtr.Zero, int.Parse(quiet), int.Parse(quiet), 0, 0, 0x15);
            Helper.ShowWindow(window, 4);
            Look();
        }
        else
#endif
        {
            Helper.ShowWindow(window, 5);
            SetForegroundWindow(window);
        }
        Every(15);
        opened = Environment.TickCount;
    }

    // Someone started it a second time.
    public static void ShowFirst()
    {
        IntPtr first = Helper.FindWindowEx(IntPtr.Zero, IntPtr.Zero, Here.Name, null);
        Helper.ShowWindow(first, 9);  // it may be minimized
        SetForegroundWindow(first);
    }

    void Every(uint time)
    {
        if (wait != time) SetTimer(window, (IntPtr)1, wait = time, IntPtr.Zero);
    }

    void Redraw() { InvalidateRect(window, null, false); }

    IntPtr Answer(IntPtr w, uint message, IntPtr wp, IntPtr lp)
    {
        switch (message)
        {
            case 0x0F: Show(); break;                                            // WM_PAINT
            case 0x14: return (IntPtr)1;                                         // WM_ERASEBKGND
            case 0x113: Frame(Environment.TickCount); break;                     // WM_TIMER
            case 0x05: if (wait > 0) Every((int)wp == 1 ? 500u : 15); goto default;  // WM_SIZE: minimized, or back again
            case 0x06: if (((long)wp & 0xFFFF) != 0 && cleaner == null) Look(); goto default;  // WM_ACTIVATE
            case 0x84: return (IntPtr)(Hit(Mouse()) == 0 ? 2 : 1);               // WM_NCHITTEST: drag the window by anything that isn't clickable
            case 0x20: if (hover == 0) goto default; SetCursor(hand); return (IntPtr)1;  // WM_SETCURSOR
            case 0x201: Press(Hit(new Point((short)(long)lp, (short)((long)lp >> 16)))); break;  // WM_LBUTTONDOWN
            case 0x100:                                                          // WM_KEYDOWN
                int key = (int)wp;
                if (((long)lp & 0x40000000) == 0)                                // or it is still held down, perhaps from opening him
                    Press(key == 0x1B ? 'x' : key == 0x0D || key == 0x20 ? 'c' : 0);
                break;
            case 0x10: if (Idle()) DestroyWindow(window); break;                 // WM_CLOSE
            case 0x02: PostQuitMessage(0); break;                                // WM_DESTROY
            default: return DefWindowProc(w, message, wp, lp);
        }
        return IntPtr.Zero;
    }

    Point Mouse()
    {
        Point at;
        GetCursorPos(out at);
        var box = Helper.Box(window);  // he has no frame, so this is where his drawing starts
        return new Point(at.X - box[0], at.Y - box[1]);
    }

    // What to mention before he starts: files in Downloads, an open browser, no HiBit.
    void Look()
    {
        new Thread(() =>
        {
            try
            {
                noHiBit = HiBit.Find() == null;
                string browser = null, names = " Brave Chrome MSEdge Firefox Opera Vivaldi ";
                foreach (var p in Process.GetProcesses())
                    using (p)
                    {
                        int at = names.IndexOf(" " + p.ProcessName + " ", StringComparison.OrdinalIgnoreCase);
                        if (at >= 0 && p.MainWindowHandle != IntPtr.Zero) browser = names.Substring(at + 1, p.ProcessName.Length).Replace("MS", null);
                    }
                openBrowser = browser;
                int files = 0;
                long bytes = 0;
                Folders.Measure(new DirectoryInfo(Folders.Downloads()), ref files, ref bytes, null);
                inDownloads = files == 0 || inTheWay ? null : files + (files == 1 ? " file, " : " files, ") + Folders.Size(bytes);
                looked = news = true;
            }
            catch (Exception e) { Log.Write(e.ToString()); }  // such as a browser that closes just then
        }) { IsBackground = true }.Start();
    }

    // Whether he cleans or gets HiBit.
    bool Busy() { return cleaner != null && !finished; }

    // Whether he can be closed. In the middle of a clean he has to finish first, so he can only be minimized.
    bool Idle() { return !Busy() || getting; }

    // Cleans, or gets HiBit.
    void Work(bool get)
    {
        getting = get;
        line = 0;  // from here on the folder can't be clicked
        cleaner = new Cleaner();
        cleaner.Start(get);
        if (!get) Helper.SetWindowPos(window, (IntPtr)(-1), 0, 0, 0, 0, 0x13);  // on top, since HiBit's windows come and go meanwhile
        blob.Busy = true;
        blob.Happy = false;
        blob.Lid(1.75f);
        blob.Kick(3.2f, Side(1.5f));
        feedAt = Environment.TickCount + 450;
        Redraw();
    }

    void Finish(int now)
    {
        failed = getting && cleaner.Problems() != "";
        finished = !getting;
        if (getting)  // from here on he can clean
        {
            noHiBit = failed;
            getting = false;
            cleaner = null;
            bar = 0;
        }
        if (wait > 40)  // minimized, so he comes back, but without taking the keyboard
        {
            Helper.ShowWindow(window, 0);  // or he would take it if he was minimized from the taskbar
            Helper.ShowWindow(window, 4);
        }
        Helper.SetWindowPos(window, (IntPtr)(-2), 0, 0, 0, 0, 0x13);  // no longer on top
        blob.Busy = false;
        blob.Happy = !failed;
        blob.Lid(0);
        blob.Kick(3.2f, Side(2.2f));
        happyUntil = now + 4000;
        opened = now;  // a click that was on its way would close him unseen
        if (!failed) blob.Sparkle(Dice, 6);
        Redraw();
    }

    void Frame(int now)
    {
        bool redraw = blob.Moving;
        if (Busy() && cleaner.Over) { Finish(now); return; }
        if (wait > 40) return;  // minimized, so nobody would see the rest
        blob.HopWanted = inDownloads == null ? -0.34f : Here.Diet ? 1 : cleaner == null || getting ? 0 : -0.34f;
        if (blob.Moving) blob.Step(Math.Min(now - last, 50) / 1000f);
        last = now;
        if (news) { news = false; blob.Moving = true; Redraw(); }

        if (Busy())
        {
            if (now - feedAt >= 0) { blob.Feed(Dice); feedAt = now + Dice.Next(330, 560); }
            bar += (cleaner.Progress() - bar) * 0.06f;
            Redraw();
        }

        Point mouse = Mouse(), screen;
        GetCursorPos(out screen);
        Hover(WindowFromPoint(screen) == window ? Hit(mouse) : 0);
        if (!blob.Watch())
        {
            float x = Blob.Limit((mouse.X / s - 140) * 12 / 140, 12), y = Blob.Limit((mouse.Y / s - 127) * 8 / 90, 8);
            if (Math.Abs(x - blob.EyeX) + Math.Abs(y - blob.EyeY) > 0.3f) { blob.EyeX = x; blob.EyeY = y; redraw = true; }
        }

        if ((blob.Happy || blob.Sad) && now - happyUntil >= 0) { blob.Happy = blob.Sad = false; redraw = true; }
        if (now - blinkAt >= 0)
        {
            blob.Blink = !blob.Blink;
            blinkAt = now + (blob.Blink ? 120 : Dice.Next(2500, 7000));
            if (blob.Blink && Dice.Next(4) == 0) blob.Kick(0.5f, Side(1.2f));  // a little idle wiggle
            redraw = true;
        }
        if (redraw) InvalidateRect(window, new[] { 0, 0, 9999, split }, false);
        Every(blob.Moving ? 15u : 40u);  // slower when he is only watching the mouse
    }
    static float Side(float push) { return Dice.Next(2) == 0 ? push : -push; }

    // What is there: x is the cross, c the Clean button, b the blob, f the Downloads folder or the line about it, and 0 nothing.
    int Hit(Point p)
    {
        int x = (int)(p.X / s), y = (int)(p.Y / s);
        var folder = blob.Folder();
        // As uint, everything left of or above something is far away from it too.
        if (line > 0 && ((uint)(x - 24) < 232 && (uint)(y - line) < (uint)tall ||
            (uint)(int)(x - 44 - 1.56f * folder.X) < 36 && (uint)(int)(y - 14 - 1.56f * folder.Y) < 32)) return 'f';
        if ((uint)(x - 242) < 30 && (uint)(y - 8) < 30) return 'x';
        if ((uint)(x - 24) < 232 && (uint)(y - 280) < 38 && !Busy()) return 'c';
        return (uint)(x - 84) < 112 && (uint)(y - 70) < 104 ? 'b' : 0;
    }

    void Hover(int now)
    {
        if (now == hover) return;
        hover = now;
        if (now == 'b') blob.Kick(0.85f, 0.7f);
        if (cleaner == null) blob.Lid(asked ? 0.5f : now == 'b' || now == 'c' ? 0.28f : 0);  // he peeks out
        Redraw();
    }

    void Press(int at)
    {
        if (at == 0 || Environment.TickCount - opened < 400) return;  // that soon, the click was still for opening him
        if (at == 'x' || (at == 'c' && (finished || inTheWay)))
        {
            if (Idle()) DestroyWindow(window); else Helper.ShowWindow(window, 6);  // minimizes him
            return;
        }
        bool folder = at == 'f';
        if (folder)  // in or out
        {
            Here.Diet = !Here.Diet;
            try { if (Here.Diet) File.AppendAllText(Here.Note, "Downloads stays: " + inDownloads); else File.Delete(Here.Note); }
            catch (Exception) { }  // then he forgets it when he is closed
            asked = false;
            opened = Environment.TickCount + 300;  // or a slow double click would start him
            blob.Lid(0);
            Redraw();
        }
        if (folder || cleaner != null || inTheWay)  // he only wiggles
        {
            blob.Happy = folder ? !Here.Diet : finished;
            blob.Sad = folder && Here.Diet;
            if (finished) blob.Sparkle(Dice, 4);
            happyUntil = Environment.TickCount + 900;
            blob.Kick(3.2f, Side(2.2f));
            return;
        }
        // A poke is harmless in the other Tiny apps, so when there are files to lose, only the button starts.
        if (at == 'b' && !Here.Diet && (inDownloads != null || !looked))
        {
            asked = true;
            blob.Lid(0.5f);
            blob.Kick(2.2f, Side(2.2f));
            Redraw();
            return;
        }
        Work(at == 'c' && noHiBit && !asked);
    }

    void Show()
    {
        var paint = new int[18];
        IntPtr dc = BeginPaint(window, paint);
        if (paint[6] > 0)  // or nothing of it can be seen
            using (var buffer = BufferedGraphicsManager.Current.Allocate(dc, whole))
            {
                var g = buffer.Graphics;
                g.Clear(Blob.Hex(0xFF202020));
                Render(g, paint[4], paint[6]);
                buffer.Render(dc);
            }
        EndPaint(window, paint);
    }
    // Draws what is needed between these two heights.
    void Render(Graphics g, int top, int bottom)
    {
        if (top < split)
        {
            var all = g.Save();
            g.IntersectClip(new Rectangle(0, 0, 9999, split));  // a star outside of it would not be wiped away again
            blob.Draw(g, 62 * s, 30 * s, 156 * s, false);
            g.Restore(all);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var pen = Blob.Line(hover == 'x' ? 0xFFFFFFFF : 0xFF7D7D7D, 1.4f * s, LineCap.Flat);
            float x = 257 * s, y = 23 * s, d = 5 * s, up = Idle() ? d : 0;  // a flat cross is the sign for minimizing
            g.DrawLine(pen, x - d, y - up, x + d, y + up);
            g.DrawLine(pen, x + d, y - up, x - d, y + up);
        }
        if (bottom <= split) return;  // just an animation frame

        string title = "TinyCleaner", warn = null, say = null, button = "Clean";
        bool stays = inDownloads != null && Here.Diet, goes = inDownloads != null && cleaner == null;
        line = 0;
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
                warn = (inDownloads == null ? null : "Downloads gets emptied too: " + inDownloads + ". ") + "Gone for good.";
                button = "Yes, clean it all";
            }
            else
            {
                if (goes) warn = (stays ? "Downloads stays: " : "Also empties Downloads: ") + inDownloads;
                if (noHiBit) button = "Get HiBit";
                say = noHiBit ? (failed ? "Couldn't get HiBit. Is the internet on?" : "My helper HiBit isn't here.") + " Click me to clean without it."
                    : openBrowser != null ? "Close " + openBrowser + " first to clean its cache too" : !looked ? null : goes && !stays ? "Click the folder to keep it" : "Click me or the button";
            }
        }
        else if (!finished) { title = getting ? "Getting HiBit\u2026" : "Cleaning\u2026"; say = cleaner.Busy(); }
        else
        {
            say = cleaner.Problems();
            title = say == "" ? "All clean!" : "Mostly clean";
            warn = (cleaner.Freed < 1048576 ? "Nothing big left to free, took " : "Freed " + Folders.Size(cleaner.Freed) + " in ")
                + (cleaner.Seconds < 100 ? cleaner.Seconds + " s" : cleaner.Seconds / 60 + " min " + cleaner.Seconds % 60 + " s");
            button = "Close";
        }

        // The text goes halfway between his feet and what is below it, going by the letters
        // themselves: a line has some empty space above its capitals and below its baseline.
        const uint white = 0xFFFFFFFF, grey = 0xFFB3B3B3, orange = 0xFFFFCA84, blue = 0xFF2480E8;
        float at = 0;
        for (bool draw = false; ; draw = true)  // measures it all first
        {
            at += Write(g, title, 14, white, at, draw) + 4;
            float h = Write(g, warn, 10, hover == 'f' ? white : stays || finished ? grey : orange, at, draw);
            if (goes) { line = (int)at; tall = (int)h; }
            at += h;
            at += Write(g, say, 10, finished ? orange : grey, at, draw);
            if (draw) break;
            at = ((Busy() ? 467 : 452) - at - 1) / 2;
        }
        if (Busy())
        {
            Pill(g, 295, 232, 8, 8, 0xFF383838);
            Pill(g, 295, Math.Max(8, 232 * bar), 8, 8, blue);
        }
        else
        {
            Pill(g, 280, 232, 38, 16, hover == 'c' ? 0xFF4298F8 : blue);
            Write(g, button, 11, white, 280 + (38 - Write(g, button, 11, white, 0, false)) / 2, true);
        }
    }

    // The button, or the bar. d is how wide the circles in its corners are.
    void Pill(Graphics g, float y, float width, float height, float d, uint c)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        d *= s;
        float left = 24 * s, top = y * s, right = left + width * s - d, bottom = top + height * s - d;
        using (var path = new GraphicsPath())
        {
            path.AddArc(left, top, d, d, 180, 90);
            path.AddArc(right, top, d, d, 270, 90);
            path.AddArc(right, bottom, d, d, 0, 90);
            path.AddArc(left, bottom, d, d, 90, 90);
            g.FillPath(Blob.Solid(c), path);
        }
    }

    // Draws centred text from y down, or only measures it. Returns how tall it is, 0 without any text.
    float Write(Graphics g, string text, float size, uint c, float y, bool draw)
    {
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        using (var f = new Font(size == 10 ? "Segoe UI" : "Segoe UI Semibold", size * s * 4 / 3, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(Blob.Hex(c)))  // one of its own, since the fonts get ready on another thread
        using (var format = new StringFormat { Alignment = StringAlignment.Center })
        {
            if (draw) g.DrawString(text, f, b, new RectangleF(14 * s, y * s, 252 * s, 200 * s), format);
            return g.MeasureString(text, f, (int)(252 * s), format).Height / s;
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
                using (var g = Graphics.FromImage(b)) { g.Clear(Blob.Hex(0xFF202020)); w.Render(g, 0, 999); }
                b.Save(Path.Combine(folder, name + ".png"));
            }
        };
        Action<int> run = ms =>
        {
            w.blob.HopWanted = w.inDownloads == null ? -0.34f : Here.Diet ? 1 : w.cleaner == null || w.getting ? 0 : -0.34f;
            for (int t = 0; t < ms; t += 15) { now += 15; w.blob.Step(0.015f); w.blob.Watch(); }
        };
        w.blob.Open();
        for (int i = 0; i < 6; i++) { shot("open" + i); run(60); }
        run(2000);
        w.blob.EyeX = 5; w.blob.EyeY = 6;
        shot("ready");
        w.inDownloads = "3 files, " + Folders.Size(4617089843); w.openBrowser = "Brave";
        w.hover = 'c'; w.blob.Lid(0.28f); run(700);
        shot("ready-files");
        w.asked = true; w.blob.Lid(0.5f); run(700);
        shot("sure");
        w.asked = false; w.hover = 0; w.noHiBit = true; w.openBrowser = null; w.blob.Lid(0); run(700);
        shot("no-hibit");
        w.inDownloads = null; run(3000);
        shot("no-hibit-empty");
        w.cleaner = new Cleaner(); w.cleaner.Pretend(45); w.getting = true; w.bar = 0.45f;
        w.blob.Busy = true; w.blob.Lid(1.75f); w.blob.Kick(3.2f, 1.5f); run(300); w.blob.Feed(Dice); run(420); w.blob.Feed(Dice); run(150);
        shot("getting");
        w.cleaner.Trouble("couldn't get HiBit", null);
        w.Finish(now); run(1500);
        shot("get-failed");
        w.cleaner = new Cleaner(); w.cleaner.Pretend(100); w.getting = true;
        w.Finish(now); run(250);
        shot("got-it");
        run(2500); w.blob.Happy = false;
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
        // the folder: in his mouth, out, next to him, and in again
        Here.Diet = false;
        w = new Window(scale) { looked = true, inDownloads = "3 files, " + Folders.Size(4617089843) };
        w.blob.Open(); run(1500);
        shot("folder-in");
        w.hover = 'f';
        shot("folder-hover");
        w.hover = 0;
        for (int way = 0; way < 2; way++)
        {
            w.opened -= 1000;
            w.Press('f');
            for (int i = 0; i < 10; i++) { run(60); shot((way == 0 ? "folder-out" : "folder-back") + i); }
            run(900); w.blob.Happy = w.blob.Sad = false; run(900);
            shot(way == 0 ? "stays" : "folder-in-again");
        }
        Here.Diet = true; run(1500);
        w.openBrowser = "Brave"; shot("stays-browser"); w.openBrowser = null;
        w.noHiBit = true; shot("stays-no-hibit"); w.noHiBit = false;
        w.cleaner = new Cleaner(); w.blob.Busy = true; w.blob.Lid(1.75f); w.blob.Kick(3.2f, 1.5f);
        run(400); w.blob.Feed(Dice); run(400); w.bar = 0.4f;
        shot("stays-cleaning");
        w.cleaner.Over = true; w.cleaner.Freed = 1234567890; w.cleaner.Seconds = 14;
        w.Finish(now); run(700);
        shot("stays-done");
        w.cleaner = null; w.finished = false; w.blob.Happy = false; Here.Diet = false; run(1500);
        w.inDownloads = "12345 files, " + Folders.Size(912 << 20); shot("folder-long");
        w.cleaner = new Cleaner(); w.blob.Busy = true; w.blob.Lid(1.75f); w.blob.Kick(3.2f, 1.5f);
        for (int i = 0; i < 4; i++) { run(60); shot("swallow" + i); }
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
    static void Main()
    {
#if TEST
        var args = Environment.GetCommandLineArgs();
        if (args.Length == 4 && args[1] == "/pictures") { Window.Pictures(args[2], float.Parse(args[3])); return; }
        if (args.Length == 3 && args[1] == "/icon") { Window.MakeIcon(args[2]); return; }
#endif
        bool first;
        using (new Mutex(true, Here.Name, out first))
            try
            {
                if (first) Window.Run();
                else Window.ShowFirst();
            }
            catch (Exception e)
            {
                Log.Write("crashed: " + e);
                throw;
            }
    }
}
