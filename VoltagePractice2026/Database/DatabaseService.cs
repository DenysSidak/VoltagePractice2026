using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using VoltagePractice2026.Models;
using System.Threading;
using System.Reflection;

namespace VoltagePractice2026.Database;

internal class DatabaseService
{
    private static readonly Dictionary<string, PropertyInfo> historyParameters = typeof(NetworkAnalyzerDto)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.PropertyType == typeof(double?) && p.CanWrite)
            .ToDictionary(p => p.Name);

    public async Task<List<Measurement>> ReadAsync()
    {
        await using var db = new AppDbContext();

        return await db.Measurements
            .AsNoTracking()
            .OrderByDescending(m => m.RecordedAt)
            .Take(100)
            .ToListAsync();
    }

    // Щохвилинна історія
    public async Task<List<HistoryRow>> ReadHistoryAsync(DateTime date, string[] deviceNames)
    {
        if (deviceNames.Length == 0)
            return new();

        await using var db = new AppDbContext();

        var query = QueryDay(db, date, deviceNames);

        // Вибираємо останні 500 груп вимірювань
        var latest = query
            .Select(m => new { m.DeviceName, m.RecordedAt })
            .Distinct()
            .OrderByDescending(m => m.RecordedAt)
            .ThenBy(m => m.DeviceName)
            .Take(500);

        var records = await query.Join(
            latest,
            m => new { m.DeviceName, m.RecordedAt },
            key => key,
            (m, key) => m)
            .ToListAsync();

        return records
            .GroupBy(m => new { m.DeviceName, m.RecordedAt })
            .Select(g =>
            {
                var row = new HistoryRow
                {
                    DeviceName = g.Key.DeviceName,
                    RecordedAt = g.Key.RecordedAt
                };

                FillRow(row, g);

                return row;
            }).OrderByDescending(m => m.RecordedAt).ThenBy(m => m.DeviceName).ToList();
    }

    // Годинна та денна історія
    public async Task<List<AggregatedHistoryRow>> ReadAggregatedHistoryAsync(
        DateTime fromDate,
        DateTime toDate,
        string[] deviceNames,
        HistoryPeriod period)
    {
        if (toDate.Date < fromDate.Date)
            throw new ArgumentException("Некоректний період");

        if (period != HistoryPeriod.Hour && period != HistoryPeriod.Day)
            throw new ArgumentException("Невідомий тип періоду");

        var result = new List<AggregatedHistoryRow>();

        if (deviceNames.Length == 0)
            return result;

        await using var db = new AppDbContext();

        for (DateTime day = fromDate.Date;
             day <= toDate.Date;
             day = day.AddDays(1))
        {
            var records = await QueryDay(db, day, deviceNames).ToListAsync();

            var groups = records.Where(m => double.IsFinite(m.Value)).GroupBy(m => new
                {
                    m.DeviceName,
                    RecordedAt = period == HistoryPeriod.Hour
                        ? GetHourStart(m.RecordedAt)
                        : DayStart(day)
                });

            foreach (var group in groups)
            {
                var row = new AggregatedHistoryRow
                {
                    DeviceName = group.Key.DeviceName,
                    RecordedAt = group.Key.RecordedAt
                };

                FillRow(row, group);

                result.Add(row);
            }
        }

        return result
            .OrderByDescending(m => m.RecordedAt)
            .ThenBy(m => m.DeviceName)
            .ToList();
    }

    // Заповнення моделей через рефлексію
    private static void FillRow(HistoryRow row, IEnumerable<Measurement> records)
    {
        foreach (var parameter in records.GroupBy(m => m.ParameterName))
        {
            if (!historyParameters.TryGetValue(parameter.Key, out var property))
                continue;

            if (row is AggregatedHistoryRow aggregated)
            {
                double value = IsEnergy(parameter.Key)
                    ? parameter.MaxBy(m => m.RecordedAt)!.Value
                    : parameter.Average(m => m.Value);

                property.SetValue(row, value);

                property.SetValue(aggregated.Minimum, parameter.Min(m => m.Value));

                property.SetValue(aggregated.Maximum, parameter.Max(m => m.Value));
            }
            else
            {
                property.SetValue(row, parameter.Max(m => m.Value));
            }
        }
    }

    // Фільтрація вимірювань за днем та пристроями
    private static IQueryable<Measurement> QueryDay(AppDbContext db, DateTime date, string[] deviceNames)
    {
        DateTime start = DayStart(date);

        DateTime end = DayStart(date.AddDays(1));

        return db.Measurements
            .AsNoTracking()
            .Where(m => m.RecordedAt >= start &&
                        m.RecordedAt < end &&
                        deviceNames.Contains(m.DeviceName));
    }

    // Перевірка параметрів енергії
    private static bool IsEnergy(string name)
    {
        return name == nameof(NetworkAnalyzerDto.Active_Energy_Received_Out_OF_Load) || name == nameof(NetworkAnalyzerDto.Active_Energy_Delivered_Into_Load);
    }

    // Початок дня
    private static DateTime DayStart(DateTime date)
    {
        return DateTime.SpecifyKind(date.Date, DateTimeKind.Local).ToUniversalTime();
    }

    // Початок години
    private static DateTime GetHourStart(DateTime recordedAt)
    {
        DateTime utc = recordedAt.ToUniversalTime();

        return new DateTime(
            utc.Year, utc.Month, utc.Day,
            utc.Hour, 0, 0, DateTimeKind.Utc);
    }

    // Запис у PostgreSQL
    public async Task WriteAsync(IEnumerable<Measurement> measurements, CancellationToken cancellationToken = default)
    {
        await using var db = new AppDbContext();

        var rows = measurements.Select(m => new Measurement
        {
            DeviceName = m.DeviceName,
            ParameterName = m.ParameterName,
            Value = m.Value,
            RecordedAt = m.RecordedAt
        });

        db.Measurements.AddRange(rows);

        await db.SaveChangesAsync(cancellationToken);
    }
}