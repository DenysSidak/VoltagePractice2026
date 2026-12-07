using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VoltagePractice2026.Models;

namespace VoltagePractice2026.Database
{
    internal class DatabaseService
    {
        // Читання останніх 100 вимірювань
        public async Task<List<Measurement>> ReadAsync()
        {
            await using var db = new AppDbContext();

            return await db.Measurements
                .AsNoTracking()
                .OrderByDescending(m => m.RecordedAt)
                .Take(100)
                .ToListAsync();
        }

        // Читання історії вимірювань
        public async Task<List<HistoryRow>> ReadHistoryAsync(DateTime date, string[] deviceNames)
        {
            await using var db = new AppDbContext();

            // Початок і кінець вибраного дня
            DateTime start = date.Date.ToUniversalTime();
            DateTime end = date.Date.AddDays(1).ToUniversalTime();

            // Фільтрація записів за датою
            var query = db.Measurements
                .AsNoTracking()
                .Where(m => m.RecordedAt >= start
                         && m.RecordedAt < end);

            // Фільтрація за вибраним пристроєм
            if (deviceNames.Length == 0)
            {
                return new List<HistoryRow>();
            }

            query = query.Where(m => deviceNames.Contains(m.DeviceName));

            // Групування показників за пристроєм та часом
            return await query.GroupBy(m => new
                {
                    m.DeviceName,
                    m.RecordedAt
                })
                .Select(g => new HistoryRow
                {
                    DeviceName = g.Key.DeviceName,
                    RecordedAt = g.Key.RecordedAt,

                    // Струм
                    Current_A = g.Max(m => m.ParameterName == "Current_A" ? (double?)m.Value : null),

                    Current_B = g.Max(m => m.ParameterName == "Current_B" ? (double?)m.Value : null),

                    Current_C = g.Max(m => m.ParameterName == "Current_C" ? (double?)m.Value : null),

                    // Міжфазна напруга
                    Voltage_A_B = g.Max(m => m.ParameterName == "Voltage_A_B" ? (double?)m.Value : null),

                    Voltage_B_C = g.Max(m => m.ParameterName == "Voltage_B_C" ? (double?)m.Value : null),

                    Voltage_C_A = g.Max(m => m.ParameterName == "Voltage_C_A" ? (double?)m.Value : null),

                    // Фазна напруга
                    Voltage_A_N = g.Max(m => m.ParameterName == "Voltage_A_N" ? (double?)m.Value : null),

                    Voltage_B_N = g.Max(m => m.ParameterName == "Voltage_B_N" ? (double?)m.Value : null),

                    Voltage_C_N = g.Max(m => m.ParameterName == "Voltage_C_N" ? (double?)m.Value : null),

                    // Активна потужність
                    Active_Power_Total = g.Max(m => m.ParameterName == "Active_Power_Total" ? (double?)m.Value : null),

                    // Реактивна потужність
                    Reactive_Power_Total = g.Max(m => m.ParameterName == "Reactive_Power_Total" ? (double?)m.Value : null),

                    // Повна потужність
                    Apparent_Power_Total = g.Max(m => m.ParameterName == "Apparent_Power_Total" ? (double?)m.Value : null),

                    // Коефіцієнт потужності
                    Power_Factor_Total = g.Max(m => m.ParameterName == "Power_Factor_Total" ? (double?)m.Value : null),

                    // Частота
                    Frequency = g.Max(m => m.ParameterName == "Frequency" ? (double?)m.Value : null),

                    // Отримана енергія
                    Active_Energy_Received_Out_OF_Load = g.Max(m => m.ParameterName == "Active_Energy_Received_Out_OF_Load" ? (double?)m.Value : null),

                    // Віддана енергія
                    Active_Energy_Delivered_Into_Load = g.Max(m => m.ParameterName == "Active_Energy_Delivered_Into_Load" ? (double?)m.Value : null)
                })

                // Сортування від нових записів до старих
                .OrderByDescending(m => m.RecordedAt)
                .ThenBy(m => m.DeviceName)

                // Обмеження кількості рядків
                .Take(500)

                // Виконання LINQ-запиту
                .ToListAsync();
        }
    }
}
