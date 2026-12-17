using AndroidX.CardView.Widget;
using Microsoft.Maui.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using VoltagePractice2026.Constants;
using VoltagePractice2026.Models;

namespace VoltagePractice2026.Mobile;

public partial class GraphPage : ContentPage
{
    private readonly List<HistoryRow> history;

    private readonly ChartDrawable chart = new();

    private readonly (string Name,
        Func<HistoryRow, double?> Read)[] parameters =
    {
        ("Струм A (А)", x => x.Current_A),
        ("Струм B (А)", x => x.Current_B),
        ("Струм C (А)", x => x.Current_C),

        ("Напруга A-B (В)", x => x.Voltage_A_B),
        ("Напруга B-C (В)", x => x.Voltage_B_C),
        ("Напруга C-A (В)", x => x.Voltage_C_A),

        ("Напруга A-N (В)", x => x.Voltage_A_N),
        ("Напруга B-N (В)", x => x.Voltage_B_N),
        ("Напруга C-N (В)", x => x.Voltage_C_N),

        ("Активна потужність", x => x.Active_Power_Total),

        ("Реактивна потужність", x => x.Reactive_Power_Total),

        ("Повна потужність", x => x.Apparent_Power_Total),

        ("Коефіцієнт потужності", x => x.Power_Factor_Total),

        ("Частота (Гц)", x => x.Frequency),

        ("Енергія отримана", x => x.Active_Energy_Received_Out_OF_Load),

        ("Енергія віддана", x => x.Active_Energy_Delivered_Into_Load)
    };

    public GraphPage(IEnumerable<HistoryRow> rows)
    {
        history = rows.ToList();

        InitializeComponent();

        ChartView.Drawable = chart;

        DevicePicker.ItemsSource = DeviceNames.All.Where(name => history.Any(row => row.DeviceName == name)).ToList();

        ParameterPicker.ItemsSource = parameters.Select(p => p.Name).ToList();

        if (DevicePicker.ItemsSource.Count > 0)
            DevicePicker.SelectedIndex = 0;

        ParameterPicker.SelectedIndex = 0;

        UpdateChart();
    }

    private void Filter_Changed(object sender, EventArgs e)
    {
        UpdateChart();
    }

    private void UpdateChart()
    {
        if (DevicePicker.SelectedItem is not string device || ParameterPicker.SelectedIndex < 0)
        {
            return;
        }

        var parameter = parameters[ParameterPicker.SelectedIndex];

        var points = history.Where(row => row.DeviceName == device).OrderBy(row => row.RecordedAt).Select(row => (Time: row.LocalTime, Value: parameter.Read(row))).ToList();

        chart.Points = points;

        ChartView.Invalidate();

        var values = points.Where(p => p.Value.HasValue && double.IsFinite(p.Value.Value)).Select(p => p.Value!.Value).ToList();

        CountLabel.Text = $"Кількість вимірювань: {values.Count}";

        if (values.Count == 0)
        {
            MinLabel.Text = "—";
            AverageLabel.Text = "—";
            MaxLabel.Text = "—";

            return;
        }

        MinLabel.Text = values.Min().ToString("F2");
        AverageLabel.Text = values.Average().ToString("F2");
        MaxLabel.Text = values.Max().ToString("F2");
    }

    private async void BackButton_Clicked(object sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }

    private class ChartDrawable : IDrawable
    {
        public List<(DateTime Time, double? Value)> Points
        { get; set; } = new();

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            canvas.FontColor = Color.FromArgb("#A0AABD");
            canvas.FontSize = 10;

            var values = Points.Where(p => p.Value.HasValue && double.IsFinite(p.Value.Value)).Select(p => p.Value!.Value).ToList();

            if (values.Count == 0)
            {
                canvas.DrawString(
                    "Немає даних",
                    0, 0,
                    dirtyRect.Width,
                    dirtyRect.Height,
                    HorizontalAlignment.Center,
                    VerticalAlignment.Center);

                return;
            }

            float left = 58;
            float top = 20;

            float width = dirtyRect.Width - left - 15;
            float height = dirtyRect.Height - top - 40;

            if (width <= 0 || height <= 0)
                return;

            double min = values.Min();
            double max = values.Max();

            if (min == max)
            {
                double padding = Math.Max(Math.Abs(min) * 0.05, 0.1);

                min -= padding;
                max += padding;
            }

            double range = max - min;

            DateTime start = Points.First().Time;
            DateTime end = Points.Last().Time;

            double totalSeconds = (end - start).TotalSeconds;

            for (int i = 0; i <= 4; i++)
            {
                float y = top + height * i / 4;

                double value = max - range * i / 4;

                canvas.StrokeColor = Color.FromArgb("#303B4C");

                canvas.StrokeSize = 1;

                canvas.DrawLine(left, y, left + width, y);

                canvas.DrawString(
                    value.ToString("G4"),
                    0, y - 8,
                    left - 5, 16,
                    HorizontalAlignment.Right,
                    VerticalAlignment.Center);
            }

            canvas.StrokeColor = Color.FromArgb("#A0AABD");

            canvas.DrawLine(left, top, left, top + height);

            canvas.DrawLine(left, top + height, left + width, top + height);

            for (int i = 0; i <= 3; i++)
            {
                float x = left + width * i / 3;

                DateTime time = start.AddSeconds(totalSeconds * i / 3);

                canvas.DrawString(
                    time.ToString("HH:mm"),
                    x - 25,
                    top + height + 5,
                    50, 20,
                    HorizontalAlignment.Center,
                    VerticalAlignment.Center);
            }

            canvas.StrokeColor = Color.FromArgb("#58AFFF");

            canvas.FillColor = Color.FromArgb("#58AFFF");

            canvas.StrokeSize = 2;

            PointF? previous = null;

            foreach (var point in Points)
            {
                if (!point.Value.HasValue || !double.IsFinite(point.Value.Value))
                {
                    previous = null;
                    continue;
                }

                double timePosition = totalSeconds > 0 ? (point.Time - start).TotalSeconds / totalSeconds : 0.5;

                float x = left + (float)(width * timePosition);

                float y = top + height - (float)((point.Value.Value - min) / range * height);

                if (previous.HasValue)
                {
                    canvas.DrawLine(
                        previous.Value.X,
                        previous.Value.Y,
                        x, y);
                }

                canvas.FillCircle(x, y, 2);

                previous = new PointF(x, y);
            }
        }
    }
}
