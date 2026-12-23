using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using VoltagePractice2026.Constants;
using VoltagePractice2026.Database;
using VoltagePractice2026.Modbus;
using VoltagePractice2026.Models;

namespace VoltagePractice2026.Api;

internal class VoltageApiService
{
    private WebApplication? app;

    public async Task StartAsync(ModbusPollingService pollingService, CancellationToken cancellationToken)
    {
        if (app != null)
            return;

        // Створення сервера
        var builder = WebApplication.CreateBuilder();

        // Порт сервера
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.ListenLocalhost(5050);
        });

        var webApp = builder.Build();

        // Перевірка роботи API
        webApp.MapGet("/api/status", () =>
        {
            return Results.Ok(new
            {
                Status = "Running",
                ServerTime = DateTime.UtcNow
            });
        });

        // Отримання списку пристроїв
        webApp.MapGet("/api/devices", () =>
        {
            return Results.Ok(DeviceNames.All);
        });

        // Отримання поточних показників
        webApp.MapGet("/api/current", () =>
        {
            var states = pollingService.CurrentStates;

            var properties = typeof(NetworkAnalizerState).GetProperties().Where(p => p.PropertyType == typeof(double) || p.PropertyType == typeof(float)).ToArray();

            var result = states.ToDictionary(node => node.Key, node => properties.ToDictionary(p => p.Name, p =>
                    {
                        double value = Convert.ToDouble(p.GetValue(node.Value));

                        return double.IsFinite(value) ? (double?)value : null;
                    }));

            return Results.Ok(result);
        });

        // Отримання історії з PostgreSQL
        webApp.MapGet("/api/history", async (DateOnly? date, string? device) =>
        {
            DateTime selectedDate = date?.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today;

            string[] devices = device == null ? DeviceNames.All.ToArray() : new string[] { device };

            if (devices.Any(d => !DeviceNames.All.Contains(d)))
            {
                return Results.BadRequest("Невідомий пристрій");
            }

            var databaseService = new DatabaseService();

            var history = await databaseService.ReadHistoryAsync(selectedDate, devices);

            return Results.Ok(history);
        });

        // Запуск сервера
        try
        {
            await webApp.StartAsync(cancellationToken);

            app = webApp;
        }
        catch
        {
            await webApp.DisposeAsync();
            throw;
        }
    }

    // Зупинка сервера
    public async Task StopAsync()
    {
        if (app == null)
            return;

        try
        {
            await app.StopAsync();
        }
        finally
        {
            await app.DisposeAsync();
            app = null;
        }
    }
}
