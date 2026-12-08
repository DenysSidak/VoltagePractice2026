
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using OxyPlot.Legends;
using VoltagePractice2026.Models;

namespace VoltagePractice2026
{
    public partial class GraphWindow : Window
    {
        // Список записів, отриманих із вікна історії
        private readonly List<HistoryRow> history;

        public GraphWindow(List<HistoryRow> history)
        {
            this.history = history;

            InitializeComponent();

            // Побудова графіка при відкритті вікна
            BuildGraph();
        }

        private void BuildButton_Click(object sender, RoutedEventArgs e)
        {
            BuildGraph();
        }

        // Метод побудови графіка
        private void BuildGraph()
        {
            // Отримуємо вибраний параметр
            if (ParameterFilter.SelectedItem
                is not ComboBoxItem parameter)
            {
                return;
            }

            string parameterName = (string)parameter.Tag;

            // Створюємо модель графіка
            var plotModel = new PlotModel
            {
                Title = parameter.Content.ToString(),

                Background = OxyColor.Parse("#171D29"),

                TextColor = OxyColors.White,

                TitleColor = OxyColor.Parse("#58AFFF"),

                PlotAreaBorderColor = OxyColor.Parse("#303B4C")
            };

            // Горизонтальна вісь X — час
            plotModel.Axes.Add(new DateTimeAxis
            {
                Position = AxisPosition.Bottom,

                Title = "Час вимірювання (UTC)",

                StringFormat = "HH:mm:ss",

                MajorGridlineStyle = LineStyle.Solid,

                MajorGridlineColor = OxyColor.Parse("#303B4C")
            });

            // Вертикальна вісь Y — значення
            plotModel.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Left,

                Title = parameter.Content.ToString(),

                MajorGridlineStyle = LineStyle.Solid,

                MajorGridlineColor = OxyColor.Parse("#303B4C")
            });

            // Легенда з назвами пристроїв
            plotModel.Legends.Add(new Legend());

            // Групування записів за пристроями
            var devices = history.GroupBy(m => m.DeviceName);

            int pointCount = 0;

            // Створюємо окрему лінію для кожного пристрою
            foreach (var device in devices)
            {
                var lineSeries = new LineSeries
                {
                    Title = device.Key,

                    StrokeThickness = 2,

                    MarkerType = MarkerType.Circle,

                    MarkerSize = 3
                };

                int validPoints = 0;

                // Сортуємо записи за часом
                foreach (var measurement in device.OrderBy(m => m.RecordedAt))
                {
                    // Отримуємо значення вибраного параметра
                    double? value = GetParameterValue(measurement,parameterName);

                    // Перевіряємо наявність значення
                    if (!value.HasValue || !double.IsFinite(value.Value))
                    {
                        lineSeries.Points.Add(DataPoint.Undefined);

                        continue;
                    }

                    // Координата X — час
                    double x = DateTimeAxis.ToDouble(measurement.RecordedAt);

                    // Координата Y — значення
                    double y = value.Value;

                    // Додаємо точку до лінії
                    lineSeries.Points.Add(new DataPoint(x, y));

                    validPoints++;
                    pointCount++;
                }

                // Додаємо лінію пристрою до графіка
                if (validPoints > 0)
                {
                    plotModel.Series.Add(lineSeries);
                }
            }

            // Передаємо готовий графік у PlotView
            GraphPlot.Model = plotModel;

            // Виводимо інформацію про графік
            StatusText.Text = pointCount == 0 ? "Немає значень вибраного параметра" : $"Пристроїв: {plotModel.Series.Count} | " + $"Точок: {pointCount}";
        }

        // Отримання значення вибраного параметра
        private double? GetParameterValue(HistoryRow row, string parameterName)
        {
            return parameterName switch
            {
                "Current_A" => row.Current_A,

                "Current_B" => row.Current_B,

                "Current_C" => row.Current_C,

                "Voltage_A_B" => row.Voltage_A_B,

                "Voltage_B_C" => row.Voltage_B_C,

                "Voltage_C_A" => row.Voltage_C_A,

                "Voltage_A_N" => row.Voltage_A_N,

                "Voltage_B_N" => row.Voltage_B_N,

                "Voltage_C_N" => row.Voltage_C_N,

                "Active_Power_Total" => row.Active_Power_Total,

                "Reactive_Power_Total" => row.Reactive_Power_Total,

                "Apparent_Power_Total" => row.Apparent_Power_Total,

                "Power_Factor_Total" => row.Power_Factor_Total,

                "Frequency" => row.Frequency,

                "Active_Energy_Received_Out_OF_Load" => row.Active_Energy_Received_Out_OF_Load,

                "Active_Energy_Delivered_Into_Load" => row.Active_Energy_Delivered_Into_Load, _ => null
            };
        }
    }
}
