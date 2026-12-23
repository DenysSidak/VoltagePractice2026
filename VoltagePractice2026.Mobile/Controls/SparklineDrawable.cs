using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Maui.Graphics;

namespace VoltagePractice2026.Mobile.Controls;

public class SparklineDrawable : IDrawable
{
    private const int MaxPoints = 60;

    private readonly Queue<double> values = new();

    private DateTime lastSample;

    public void AddValue(double? value)
    {
        if (!value.HasValue || !double.IsFinite(value.Value))
        {
            values.Clear();
            return;
        }

        var now = DateTime.UtcNow;

        // Очищення після тривалої перерви
        if ((now - lastSample).TotalSeconds > 5)
        {
            values.Clear();
        }

        lastSample = now;

        values.Enqueue(value.Value);

        while (values.Count > MaxPoints)
        {
            values.Dequeue();
        }
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        if (values.Count == 0)
            return;

        var points = values.ToArray();

        double min = points.Min();
        double max = points.Max();

        float width = dirtyRect.Width - 10;
        float height = dirtyRect.Height - 10;

        if (width <= 0 || height <= 0)
            return;

        var path = new PathF();

        PointF lastPoint = new();

        for (int i = 0; i < points.Length; i++)
        {
            float x = 5 + width -
                (points.Length - 1 - i) *
                width / (MaxPoints - 1);

            float y = min == max
                ? 5 + height / 2
                : 5 + height -
                  (float)((points[i] - min) /
                  (max - min) * height);

            if (i == 0)
            {
                path.MoveTo(x, y);
            }
            else
            {
                path.LineTo(x, y);
            }

            lastPoint = new PointF(x, y);
        }

        // Заливка під графіком
        var area = new PathF();

        float startX = 5 + width -
            (points.Length - 1) * width / (MaxPoints - 1);

        area.MoveTo(startX, 5 + height);

        for (int i = 0; i < points.Length; i++)
        {
            float x = 5 + width -
                (points.Length - 1 - i) *
                width / (MaxPoints - 1);

            float y = min == max
                ? 5 + height / 2
                : 5 + height -
                  (float)((points[i] - min) /
                  (max - min) * height);

            area.LineTo(x, y);
        }

        area.LineTo(lastPoint.X, 5 + height);
        area.Close();

        canvas.FillColor = Color.FromArgb("#2058AFFF");
        canvas.FillPath(area);

        // Лінія графіка
        canvas.StrokeColor = Color.FromArgb("#58AFFF");
        canvas.StrokeSize = 2;

        canvas.DrawPath(path);

        canvas.FillColor = Color.FromArgb("#58AFFF");

        canvas.FillCircle(
            lastPoint.X,
            lastPoint.Y,
            3);
    }
}
