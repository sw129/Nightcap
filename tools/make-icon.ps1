# Generates app.ico (navy disc with a pale-gold crescent) without external dependencies.
# Usage: powershell -ExecutionPolicy Bypass -File tools/make-icon.ps1
$src = @'
using System;
using System.IO;

public static class IconGen
{
    static bool In(double u, double v, double cx, double cy, double r)
    {
        double dx = u - cx, dy = v - cy;
        return dx * dx + dy * dy <= r * r;
    }

    // 32bpp BGRA, bottom-up rows (DIB order).
    static byte[] Pixels(int n)
    {
        const int ss = 4;
        byte[] px = new byte[n * n * 4];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            int bg = 0, moon = 0;
            for (int sy = 0; sy < ss; sy++)
            for (int sx = 0; sx < ss; sx++)
            {
                double u = (x + (sx + 0.5) / ss) / n, v = (y + (sy + 0.5) / ss) / n;
                if (In(u, v, 0.5, 0.5, 0.47)) bg++;
                if (In(u, v, 0.46, 0.53, 0.30) && !In(u, v, 0.60, 0.41, 0.25)) moon++;
            }
            double ab = bg / (double)(ss * ss), am = moon / (double)(ss * ss);
            double a = am + ab * (1 - am);
            double r = 0, g = 0, b = 0;
            if (a > 0)
            {
                r = (245 * am + 30 * ab * (1 - am)) / a;
                g = (215 * am + 42 * ab * (1 - am)) / a;
                b = (110 * am + 74 * ab * (1 - am)) / a;
            }
            int i = ((n - 1 - y) * n + x) * 4;
            px[i] = (byte)Math.Round(b);
            px[i + 1] = (byte)Math.Round(g);
            px[i + 2] = (byte)Math.Round(r);
            px[i + 3] = (byte)Math.Round(a * 255);
        }
        return px;
    }

    static byte[] Dib(int n)
    {
        byte[] px = Pixels(n);
        int maskRow = ((n + 31) / 32) * 4;
        using (var ms = new MemoryStream())
        using (var w = new BinaryWriter(ms))
        {
            w.Write(40); w.Write(n); w.Write(n * 2);
            w.Write((short)1); w.Write((short)32);
            w.Write(0); w.Write(px.Length + maskRow * n);
            w.Write(0); w.Write(0); w.Write(0); w.Write(0);
            w.Write(px);
            w.Write(new byte[maskRow * n]);
            w.Flush();
            return ms.ToArray();
        }
    }

    public static void Write(string path, int[] sizes)
    {
        byte[][] images = new byte[sizes.Length][];
        for (int k = 0; k < sizes.Length; k++) images[k] = Dib(sizes[k]);
        using (var fs = File.Create(path))
        using (var w = new BinaryWriter(fs))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int k = 0; k < sizes.Length; k++)
            {
                byte dim = (byte)(sizes[k] >= 256 ? 0 : sizes[k]);
                w.Write(dim); w.Write(dim); w.Write((byte)0); w.Write((byte)0);
                w.Write((short)1); w.Write((short)32);
                w.Write(images[k].Length); w.Write(offset);
                offset += images[k].Length;
            }
            foreach (var img in images) w.Write(img);
        }
    }
}
'@
Add-Type -TypeDefinition $src -Language CSharp
$out = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\app.ico'))
[IconGen]::Write($out, [int[]](16, 20, 24, 32, 40, 48, 64, 256))
Write-Host "Written $out"
