using Microsoft.Maui.Graphics;

namespace FocusLog.Views;

/// <summary>
/// Draws the circular timer track, an always-visible accent stroke and the elapsed-progress arc starting at 12 o'clock.
/// </summary>
public sealed class CircularTimerDrawable : IDrawable
{
    public double Progress { get; set; }

    public Color TrackColor { get; set; } = Colors.Transparent;

    /// <summary>
    /// Muted accent hairline drawn along the track so the ring reads as a timer even at 0% progress.
    /// </summary>
    public Color TrackAccentColor { get; set; } = Colors.Transparent;

    public Color ProgressColor { get; set; } = Colors.Transparent;

    public float StrokeThickness { get; set; } = 14f;

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (dirtyRect.Width <= 0 || dirtyRect.Height <= 0)
        {
            return;
        }

        var size = Math.Min(dirtyRect.Width, dirtyRect.Height);
        var thickness = Math.Min(StrokeThickness, size * 0.1f);
        var radius = (size - thickness) / 2f - 2f;

        if (radius <= 0)
        {
            return;
        }

        var centerX = dirtyRect.Center.X;
        var centerY = dirtyRect.Center.Y;

        canvas.SaveState();
        canvas.Antialias = true;
        canvas.StrokeLineCap = LineCap.Round;

        // Base track rail.
        canvas.StrokeSize = thickness;
        canvas.StrokeColor = TrackColor;
        canvas.DrawCircle(centerX, centerY, radius);

        // Subtle accent stroke along the track, visible even when idle.
        if (TrackAccentColor.Alpha > 0f)
        {
            canvas.StrokeSize = Math.Max(2f, thickness * 0.28f);
            canvas.StrokeColor = TrackAccentColor;
            canvas.DrawCircle(centerX, centerY, radius);
        }

        canvas.StrokeSize = thickness;

        var progress = Math.Clamp(Progress, 0d, 1d);
        if (progress > 0.0005)
        {
            canvas.StrokeColor = ProgressColor;

            var path = new PathF();
            var sweep = progress * 360d;
            var steps = Math.Max(8, (int)Math.Ceiling(sweep / 2d));

            for (var i = 0; i <= steps; i++)
            {
                var angle = (-90d + sweep * i / steps) * Math.PI / 180d;
                var x = centerX + radius * Math.Cos(angle);
                var y = centerY + radius * Math.Sin(angle);

                if (i == 0)
                {
                    path.MoveTo((float)x, (float)y);
                }
                else
                {
                    path.LineTo((float)x, (float)y);
                }
            }

            canvas.DrawPath(path);
        }
        else if (ProgressColor.Alpha > 0f)
        {
            // Idle start marker at 12 o'clock so the ring still reads as an active progress control.
            canvas.FillColor = ProgressColor;
            canvas.FillCircle(centerX, centerY - radius, thickness / 2f);
        }

        canvas.RestoreState();
    }
}
