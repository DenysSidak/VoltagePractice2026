using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using VoltagePractice2026.Database;
using VoltagePractice2026.Models;

namespace VoltagePractice2026
{
    public partial class HistoryWindow : Window
    {
        private readonly DatabaseService databaseService = new();

        private readonly Dictionary<DataGridTextColumn, Binding> originalBindings = new();

        private bool isLoading;

        public HistoryWindow()
        {
            InitializeComponent();

            HistoryDate.SelectedDate = DateTime.Today;

            HistoryEndDate.SelectedDate = DateTime.Today;

            SaveOriginalBindings();

            UpdateDeviceCount();
        }

        private async void HistoryWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadHistoryAsync();
        }

        private async void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            await LoadHistoryAsync();
        }

        // Перемикання періоду
        private async void PeriodFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded)
                return;

            MinimumButton.IsChecked = false;

            MaximumButton.IsChecked = false;

            await LoadHistoryAsync();
        }

        // Перемикання мінімуму та максимуму
        private void StatisticButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender == MinimumButton)
            {
                MaximumButton.IsChecked = false;
            }
            else
            {
                MinimumButton.IsChecked = false;
            }

            UpdateHistoryColumns(PeriodFilter.SelectedIndex);
        }

        private void SelectAllDevices_Click(
            object sender, RoutedEventArgs e)
        {
            foreach (var checkBox in DeviceFilterPanel.Children.OfType<CheckBox>())
            {
                checkBox.IsChecked = SelectAllDevices.IsChecked;
            }

            UpdateDeviceCount();
        }

        private void DeviceCheckBox_Click(
            object sender, RoutedEventArgs e)
        {
            SelectAllDevices.IsChecked = DeviceFilterPanel.Children
                .OfType<CheckBox>()
                .All(c => c.IsChecked == true);

            UpdateDeviceCount();
        }

        private void UpdateDeviceCount()
        {
            int count = DeviceFilterPanel.Children
                .OfType<CheckBox>()
                .Count(c => c.IsChecked == true);

            DeviceFilterButton.Content = $"Вибрано пристроїв: {count}";
        }

        private string[] GetSelectedDevices()
        {
            return DeviceFilterPanel.Children
                .OfType<CheckBox>()
                .Where(c => c.IsChecked == true)
                .Select(c => (string)c.Tag)
                .ToArray();
        }

        // Збереження початкових Binding
        private void SaveOriginalBindings()
        {
            foreach (var column in HistoryGrid.Columns.OfType<DataGridTextColumn>())
            {
                if (column.Binding is Binding binding &&
                    binding.Path?.Path is string parameterName &&
                    typeof(NetworkAnalyzerDto)
                        .GetProperty(parameterName)?.PropertyType == typeof(double?))
                {
                    originalBindings[column] = binding;
                }
            }
        }

        // Перемикання значень у наявних колонках
        private void UpdateHistoryColumns(int mode)
        {
            string prefix = "";

            if (mode == 1 || mode == 2)
            {
                if (MinimumButton.IsChecked == true)
                    prefix = "Minimum.";

                else if (MaximumButton.IsChecked == true)
                    prefix = "Maximum.";
            }

            foreach (var item in originalBindings)
            {
                if (prefix == "")
                {
                    item.Key.Binding = item.Value;
                }
                else
                {
                    item.Key.Binding = new Binding(prefix + item.Value.Path.Path)
                    {
                        StringFormat = item.Value.StringFormat ?? "{0:F2}",
                        TargetNullValue = "—",
                        Mode = BindingMode.OneWay
                    };
                }
            }

            // Формат часу відповідно до періоду
            if (HistoryGrid.Columns[0] is DataGridTextColumn timeColumn)
            {
                timeColumn.Binding = new Binding(nameof(HistoryRow.LocalTime))
                {
                    StringFormat = mode switch
                    {
                        1 => "{0:dd.MM.yyyy HH:mm}",
                        2 => "{0:dd.MM.yyyy}",
                        _ => "{0:dd.MM.yyyy HH:mm:ss}"
                    }
                };
            }
        }

        // Завантаження історії
        private async Task LoadHistoryAsync()
        {
            if (isLoading)
                return;

            isLoading = true;

            try
            {
                RefreshButton.IsEnabled = false;
                PeriodFilter.IsEnabled = false;
                MinimumButton.IsEnabled = false;
                MaximumButton.IsEnabled = false;

                StatusText.Text = "Завантаження даних...";

                DateTime date = HistoryDate.SelectedDate ?? DateTime.Today;

                string[] selectedDevices = GetSelectedDevices();

                int mode = PeriodFilter.SelectedIndex;

                HistoryGrid.ItemsSource = null;

                UpdateHistoryColumns(mode);

                if (selectedDevices.Length == 0)
                {
                    StatusText.Text = "Не вибрано жодного пристрою";

                    return;
                }

                List<HistoryRow> history;

                if (mode == 1 || mode == 2)
                {
                    DateTime endDate = mode == 2
                        ? HistoryEndDate.SelectedDate ?? date
                        : date;

                    if (endDate.Date < date.Date)
                    {
                        StatusText.Text = "Некоректний період";

                        return;
                    }

                    HistoryPeriod period = mode == 1
                        ? HistoryPeriod.Hour
                        : HistoryPeriod.Day;

                    history = (await databaseService.ReadAggregatedHistoryAsync(
                            date,
                            endDate,
                            selectedDevices,
                            period))
                        .Cast<HistoryRow>()
                        .ToList();
                }
                else
                {
                    history = await databaseService.ReadHistoryAsync(date, selectedDevices);
                }

                HistoryGrid.ItemsSource = history;

                StatusText.Text = history.Count == 0
                    ? "За вибраний період записів немає"
                    : $"Показано записів: {history.Count}";
            }
            catch (Exception ex)
            {
                HistoryGrid.ItemsSource = null;

                StatusText.Text = "Помилка завантаження даних: " + ex.Message;
            }
            finally
            {
                isLoading = false;

                RefreshButton.IsEnabled = true;
                PeriodFilter.IsEnabled = true;
                MinimumButton.IsEnabled = true;
                MaximumButton.IsEnabled = true;

                if (Owner is MainWindow mainWindow)
                {
                    mainWindow.SetGraphHistory(HistoryGrid.Items.OfType<HistoryRow>());
                }
            }
        }
    }
}