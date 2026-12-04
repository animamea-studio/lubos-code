using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace joi_gtk.Services;

/// <summary>Versioned, normalized screen calibration used for Atari observations.</summary>
public sealed class AtariCameraCalibration
{
    public string Version { get; set; } = "default-full-frame";
    public AtariNormalizedRectangle Crop { get; set; } = new();
    public AtariNormalizedPoint[] ScreenCorners { get; set; } =
    {
        new() { X = 0, Y = 0 }, new() { X = 1, Y = 0 },
        new() { X = 1, Y = 1 }, new() { X = 0, Y = 1 }
    };

    public static AtariCameraCalibration Load(out string path)
    {
        path = Path.Combine(AppContext.BaseDirectory, "config", "atari-camera-calibration.json");
        if (!File.Exists(path)) return new AtariCameraCalibration();

        AtariCameraCalibration calibration = JsonSerializer.Deserialize<AtariCameraCalibration>(File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new AtariCameraCalibration();
        calibration.Validate();
        return calibration;
    }

    // ffmpeg rectifies the calibrated display before both preview and policy receive it.
    public string ToFfmpegVideoFilter()
    {
        Validate();
        AtariNormalizedPoint[] p = ScreenCorners;
        return $"perspective=x0={N(p[0].X)}*W:y0={N(p[0].Y)}*H:x1={N(p[1].X)}*W:y1={N(p[1].Y)}*H:x2={N(p[2].X)}*W:y2={N(p[2].Y)}*H:x3={N(p[3].X)}*W:y3={N(p[3].Y)}*H,crop=w=iw*{N(Crop.Width)}:h=ih*{N(Crop.Height)}:x=iw*{N(Crop.X)}:y=ih*{N(Crop.Y)}";
    }

    void Validate()
    {
        if (Crop == null || Crop.X < 0 || Crop.Y < 0 || Crop.Width <= 0 || Crop.Height <= 0 ||
            Crop.X + Crop.Width > 1 || Crop.Y + Crop.Height > 1)
            throw new InvalidDataException("Atari camera calibration crop must be inside the normalized image.");
        if (ScreenCorners == null || ScreenCorners.Length != 4 || ScreenCorners.Any(p => p == null || p.X < 0 || p.X > 1 || p.Y < 0 || p.Y > 1))
            throw new InvalidDataException("Atari camera calibration must contain four normalized screen corners.");
    }

    static string N(double value) => value.ToString("0.########", CultureInfo.InvariantCulture);
}

public sealed class AtariNormalizedRectangle { public double X { get; set; } public double Y { get; set; } public double Width { get; set; } = 1; public double Height { get; set; } = 1; }
public sealed class AtariNormalizedPoint { public double X { get; set; } public double Y { get; set; } }
