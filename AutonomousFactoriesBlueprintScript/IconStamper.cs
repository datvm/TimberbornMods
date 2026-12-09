using Microsoft.Win32;
using SkiaSharp;

sealed class IconStamper(string projectDir, string buildingsDir)
{
    static readonly SKColor MarkColor = new(0xBC, 0xA2, 0x6C);

    public void Write(IReadOnlyList<(string Id, BuildingConfig Config)> buildings)
    {
        using var typeface = SKTypeface.FromFile(InstalledFont("Roboto Black"))
            ?? throw new InvalidOperationException("Could not read the installed Roboto Black font.");

        Dictionary<string, SKBitmap> templates = new(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var (id, _) in buildings)
            {
                var (family, mark) = Parse(id);
                if (!templates.TryGetValue(family, out var template))
                {
                    template = Load(family);
                    templates[family] = template;
                }

                var dest = Path.Combine(buildingsDir, id, id + "Icon.png");
                Stamp(template, typeface, dest, mark);
                Console.WriteLine($"Icon {Path.GetRelativePath(buildingsDir, dest)} ({mark})");
            }
        }
        finally
        {
            foreach (var bitmap in templates.Values)
            {
                bitmap.Dispose();
            }
        }
    }

    SKBitmap Load(string family)
    {
        var path = Path.Combine(projectDir, family + "Icon.png");
        return SKBitmap.Decode(path) ?? throw new InvalidOperationException($"Could not read {path}.");
    }

    static (string Family, string Mark) Parse(string id)
    {
        var i = id.Length - 1;
        while (i >= 0 && char.IsDigit(id[i]))
        {
            i--;
        }

        if (i < 0 || i == id.Length - 1)
        {
            throw new InvalidOperationException($"Building {id} has no Mk number.");
        }

        return (id[..(i + 1)], Roman(int.Parse(id[(i + 1)..])));
    }

    static string Roman(int n) => n switch
    {
        1 => "I",
        2 => "II",
        3 => "III",
        4 => "IV",
        5 => "V",
        6 => "VI",
        7 => "VII",
        8 => "VIII",
        9 => "IX",
        10 => "X",
        _ => throw new InvalidOperationException($"No Mk numeral for {n}."),
    };

    static void Stamp(SKBitmap template, SKTypeface typeface, string path, string mark)
    {
        using var bitmap = template.Copy();
        using var canvas = new SKCanvas(bitmap);
        using var font = new SKFont(typeface, 90);
        using var paint = new SKPaint { Color = MarkColor, IsAntialias = true };
        font.MeasureText(mark, out var bounds);
        const float pad = 8f;
        var x = pad - bounds.Left;
        var y = pad - bounds.Top;
        while (font.Size > 32f && Hits(template, x, y, bounds))
        {
            font.Size -= 2f;
            font.MeasureText(mark, out bounds);
            x = pad - bounds.Left;
            y = pad - bounds.Top;
        }

        canvas.DrawText(mark, x, y, font, paint);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100)
            ?? throw new InvalidOperationException($"Could not encode {path}.");
        File.WriteAllBytes(path, data.ToArray());
    }

    static bool Hits(SKBitmap bitmap, float x, float y, SKRect bounds)
    {
        var left = Math.Max(0, (int)MathF.Floor(x + bounds.Left));
        var top = Math.Max(0, (int)MathF.Floor(y + bounds.Top));
        var right = Math.Min(bitmap.Width - 1, (int)MathF.Ceiling(x + bounds.Right));
        var bottom = Math.Min(bitmap.Height - 1, (int)MathF.Ceiling(y + bounds.Bottom));
        for (var py = top; py <= bottom; py++)
        {
            for (var px = left; px <= right; px++)
            {
                if (Ink(bitmap.GetPixel(px, py)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    static bool Ink(SKColor color) => color.Alpha > 20 && color.Red + color.Green + color.Blue > 40;

    static string InstalledFont(string family)
    {
        foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
        {
            using var key = hive.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts");
            if (key?.GetValue($"{family} (TrueType)") is not string file)
            {
                continue;
            }

            if (!Path.IsPathRooted(file))
            {
                file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Fonts", file);
            }

            if (File.Exists(file))
            {
                return file;
            }
        }

        throw new InvalidOperationException($"{family} is not installed.");
    }
}
