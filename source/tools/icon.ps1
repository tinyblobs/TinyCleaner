# Makes TinyCleaner.ico out of the way he draws himself:  icon.ps1 path\to\a\test\build.exe
# The test build draws him in every size. Few colours keep the file small.
param([Parameter(Mandatory)][string]$exe, [string]$out = "$PSScriptRoot\..\TinyCleaner.ico", [string]$sizes = '16:34 24:36 32:38 48:36 72:46') # size:colours
$ErrorActionPreference = 'Stop'

Add-Type -ReferencedAssemblies System.Drawing @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Text;

public static class SmallIcon {
    public static byte[] Make(byte[] png, int colours) {
        using (var b = new Bitmap(new MemoryStream(png))) {
            var px = new int[b.Width * b.Width];
            for (int i = 0; i < px.Length; i++) px[i] = b.GetPixel(i % b.Width, i / b.Width).ToArgb();
            Reduce(px, colours);
            return Png(px, b.Width);
        }
    }

    static double Distance(double[] a, double[] b) {
        double s = 0;
        for (int i = 0; i < 4; i++) s += (a[i] - b[i]) * (a[i] - b[i]);
        return s;
    }

    /// Gives every pixel the best of a few colours (k-means, the eye's favourite green counts more).
    /// Each new colour goes where the picture is off the most, so his smooth belly gets its share.
    static void Reduce(int[] px, int count) {
        int len = px.Length;
        var v = new double[len][];
        for (int i = 0; i < len; i++) {
            double a = px[i] >> 24 & 255;
            v[i] = new double[] { a, (px[i] >> 16 & 255) * a / 255, (px[i] >> 8 & 255) * a / 255 * 1.3, (px[i] & 255) * a / 255 * 0.8 };
        }
        var c = new List<double[]> { new double[4] }; // the first one is nothing at all, and stays
        var to = new int[len];
        for (int round = 0; round < count * 2 + 40; round++) {
            int n = c.Count;
            var sum = new double[n][];
            var members = new int[n];
            var off = new double[n];
            var far = new double[n];
            var farthest = new int[n];
            for (int j = 0; j < n; j++) sum[j] = new double[4];
            for (int i = 0; i < len; i++) {
                double least = double.MaxValue;
                for (int j = 0; j < n; j++) {
                    double d = Distance(v[i], c[j]);
                    if (d < least) { least = d; to[i] = j; }
                }
                int k = to[i];
                members[k]++;
                off[k] += least;
                if (least > far[k]) { far[k] = least; farthest[k] = i; }
                for (int e = 0; e < 4; e++) sum[k][e] += v[i][e];
            }
            for (int j = 1; j < n; j++)
                if (members[j] > 0) for (int e = 0; e < 4; e++) c[j][e] = sum[j][e] / members[j];
            if (round % 2 == 1 && n < count) {
                int most = 0;
                for (int j = 1; j < n; j++) if (off[j] > off[most]) most = j;
                if (off[most] > 0) c.Add((double[])v[farthest[most]].Clone());
            }
        }
        for (int i = 0; i < len; i++) {
            var k = c[to[i]];
            int a = (int)Math.Round(k[0]);
            Func<double, int> full = x => Math.Max(0, Math.Min(255, (int)Math.Round(x * 255 / k[0])));
            px[i] = a < 4 ? 0 : a << 24 | full(k[1]) << 16 | full(k[2] / 1.3) << 8 | full(k[3] / 0.8);
        }
    }

    /// The smallest of seven PNGs: each line filter on its own, the one with the smallest numbers
    /// line by line, and the one that really packs best after the lines before it.
    static byte[] Png(int[] px, int n) {
        byte[] best = null;
        for (int mode = 0; mode < 7; mode++) {
            var raw = new MemoryStream();
            var old = new byte[n * 4];
            for (int y = 0; y < n; y++) {
                var line = new byte[n * 4];
                for (int x = 0; x < n; x++) {
                    int q = px[y * n + x];
                    line[x * 4] = (byte)(q >> 16);
                    line[x * 4 + 1] = (byte)(q >> 8);
                    line[x * 4 + 2] = (byte)q;
                    line[x * 4 + 3] = (byte)(q >> 24);
                }
                byte[] pick = null;
                long least = long.MaxValue;
                for (int filter = 0; filter < 5; filter++) {
                    if (mode < 5 && filter != mode) continue;
                    var o = new byte[n * 4 + 1];
                    o[0] = (byte)filter;
                    long size = 0;
                    for (int i = 0; i < n * 4; i++) {
                        byte b = o[i + 1] = (byte)(line[i] - Guess(filter, i >= 4 ? line[i - 4] : 0, old[i], i >= 4 ? old[i - 4] : 0));
                        size += Math.Min(b, 256 - b);
                    }
                    if (mode == 6) size = Squeeze(raw.ToArray(), o).Length;
                    if (size < least) { least = size; pick = o; }
                }
                raw.Write(pick, 0, pick.Length);
                old = line;
            }
            var file = Pack(raw.ToArray(), n);
            if (best == null || file.Length < best.Length) best = file;
        }
        return best;
    }
    static int Guess(int filter, int left, int up, int corner) {
        if (filter < 4) return filter == 0 ? 0 : filter == 1 ? left : filter == 2 ? up : (left + up) / 2;
        int e = left + up - corner, a = Math.Abs(e - left), b = Math.Abs(e - up), c = Math.Abs(e - corner);
        return a <= b && a <= c ? left : b <= c ? up : corner;
    }
    static byte[] Squeeze(params byte[][] parts) {
        var m = new MemoryStream();
        using (var z = new DeflateStream(m, CompressionLevel.Optimal, true)) foreach (var p in parts) z.Write(p, 0, p.Length);
        return m.ToArray();
    }
    static byte[] Pack(byte[] raw, int n) {
        var data = new MemoryStream();
        data.WriteByte(0x78);
        data.WriteByte(0xDA);
        var small = Squeeze(raw);
        data.Write(small, 0, small.Length);
        uint s1 = 1, s2 = 0;
        foreach (byte b in raw) { s1 = (s1 + b) % 65521; s2 = (s2 + s1) % 65521; }
        data.Write(Number(s2 << 16 | s1), 0, 4);
        var head = new MemoryStream();
        head.Write(Number((uint)n), 0, 4);
        head.Write(Number((uint)n), 0, 4);
        head.Write(new byte[] { 8, 6, 0, 0, 0 }, 0, 5); // 8 bits each of red, green, blue and alpha
        var m = new MemoryStream();
        m.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 13, 10, 26, 10 }, 0, 8);
        Chunk(m, "IHDR", head.ToArray());
        Chunk(m, "IDAT", data.ToArray());
        Chunk(m, "IEND", new byte[0]);
        return m.ToArray();
    }
    static byte[] Number(uint v) { return new byte[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v }; }
    static void Chunk(Stream m, string name, byte[] data) {
        var all = new byte[data.Length + 4];
        Encoding.ASCII.GetBytes(name, 0, 4, all, 0);
        data.CopyTo(all, 4);
        uint crc = 0xffffffff;
        foreach (byte b in all) {
            crc ^= b;
            for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? crc >> 1 ^ 0xEDB88320 : crc >> 1;
        }
        m.Write(Number((uint)data.Length), 0, 4);
        m.Write(all, 0, all.Length);
        m.Write(Number(~crc), 0, 4);
    }
}
'@

$big = Join-Path ([IO.Path]::GetTempPath()) 'TinyCleaner big.ico'
Start-Process (Resolve-Path $exe).Path -ArgumentList '/icon', "`"$big`"" -Wait
$b = [IO.File]::ReadAllBytes($big)
Remove-Item $big
$images = @(foreach ($s in $sizes -split ' ') {
    $n, $colours = [int[]]($s -split ':')
    for ($o = 6; $b[$o] -ne $n; $o += 16) { if ($o -gt 6 + 16 * $b[4]) { throw "he doesn't draw himself in $n" } }
    $png = New-Object byte[] ([BitConverter]::ToInt32($b, $o + 8))
    [Array]::Copy($b, [BitConverter]::ToInt32($b, $o + 12), $png, 0, $png.Length)
    @{ n = $n; png = [SmallIcon]::Make($png, $colours) }
})
$file = New-Object IO.MemoryStream
$w = New-Object IO.BinaryWriter $file
foreach ($n in 0, 1, $images.Count) { $w.Write([uint16]$n) }
$at = 6 + 16 * $images.Count
foreach ($i in $images) {
    foreach ($v in $i.n, $i.n, 0, 0) { $w.Write([byte]$v) }
    foreach ($v in 1, 32) { $w.Write([uint16]$v) }
    foreach ($v in $i.png.Length, $at) { $w.Write([uint32]$v) }
    $at += $i.png.Length
}
foreach ($i in $images) { $w.Write([byte[]]$i.png) }
[IO.File]::WriteAllBytes($out, $file.ToArray())
"$out is $($file.Length) bytes: $(($images | ForEach-Object { "$($_.n) px $($_.png.Length)" }) -join ', ')"
