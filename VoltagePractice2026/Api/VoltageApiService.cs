using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using VoltagePractice2026.Constants;
using VoltagePractice2026.Database;
using VoltagePractice2026.Modbus;
using VoltagePractice2026.Models;
using System.Security.Cryptography.X509Certificates;
using System.Linq;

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

        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = 429;

            options.AddFixedWindowLimiter("login", limiter =>
            {
                limiter.PermitLimit = 5;
                limiter.Window = TimeSpan.FromMinutes(1);
                limiter.QueueLimit = 0;
                limiter.AutoReplenishment = true;
            });
        });

        // Порт сервера
        string? thumbprint = Environment.GetEnvironmentVariable("VOLTAGE_TLS_CERT_THUMBPRINT", EnvironmentVariableTarget.User);

        using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);

        store.Open(OpenFlags.ReadOnly);

        var certificate = store.Certificates.Find(X509FindType.FindByThumbprint, thumbprint ?? "", false).OfType<X509Certificate2>().FirstOrDefault(x => x.HasPrivateKey) ?? throw new InvalidOperationException("HTTPS-сертифікат не знайдено");

        builder.WebHost.ConfigureKestrel(options =>
        {
            options.ListenLocalhost(5050);

            options.ListenLocalhost(5051, listenOptions =>
            {
                listenOptions.UseHttps(certificate);
            });
        });

        var webApp = builder.Build();

        webApp.UseRouting();
        webApp.UseRateLimiter();

        var userService = new UserService();

        var sessions = new ConcurrentDictionary<string, (long UserId, DateTime ExpiresAt)>();

        webApp.MapPost("/api/login", async (LoginRequest request) =>
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrEmpty(request.Password) || request.Username.Length > 100 || request.Password.Length > 128)
            {
                return Results.BadRequest();
            }

            var userId = await userService.AuthenticateAsync(request.Username, request.Password);

            if (userId == null)
                return Results.Unauthorized();

            // Видалення прострочених токенів
            foreach (var session in sessions)
            {
                if (session.Value.ExpiresAt <= DateTime.UtcNow)
                    sessions.TryRemove(session.Key, out _);
            }

            // Генерація випадкового токена
            string token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

            DateTime expiresAt = DateTime.UtcNow.AddHours(8);

            sessions[token] = (userId.Value, expiresAt);

            return Results.Ok(new
            {
                Token = token,
                ExpiresAt = expiresAt
            });
        }).RequireRateLimiting("login");

        var protectedApi = webApp.MapGroup("/api");

        protectedApi.AddEndpointFilter(async (context, next) =>
        {
            string authorization = context.HttpContext.Request.Headers["Authorization"].ToString();

            if (!AuthenticationHeaderValue.TryParse(authorization, out var header) || !header.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(header.Parameter))
            {
                return Results.Unauthorized();
            }

            string token = header.Parameter;

            if (!sessions.TryGetValue(token, out var session))
                return Results.Unauthorized();

            if (session.ExpiresAt <= DateTime.UtcNow || !await userService.IsActiveAsync(session.UserId))
            {
                sessions.TryRemove(token, out _);

                return Results.Unauthorized();
            }

            context.HttpContext.Items["AccessToken"] = token;

            return await next(context);
        });

        // Перевірка роботи API
        protectedApi.MapGet("/status", () =>
        {
            return Results.Ok(new
            {
                Status = "Running",
                ServerTime = DateTime.UtcNow
            });
        });

        // Отримання списку пристроїв
        protectedApi.MapGet("/devices", () =>
        {
            return Results.Ok(DeviceNames.All);
        });

        // Отримання поточних показників
        protectedApi.MapGet("/current", () =>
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
        protectedApi.MapGet("/history", async (DateOnly? date, string? device) =>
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

        protectedApi.MapPost("/logout", (HttpContext context) =>
        {
            if (context.Items["AccessToken"] is string token)
            {
                sessions.TryRemove(token, out _);
            }

            return Results.Ok();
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

    public record LoginRequest(
    string? Username,
    string? Password);
}
