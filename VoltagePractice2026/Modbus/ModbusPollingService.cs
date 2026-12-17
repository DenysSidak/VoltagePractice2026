using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using VoltagePractice2026.Models;
using VoltagePractice2026.Aggregation;
using System.Diagnostics;

namespace VoltagePractice2026.Modbus;

public class ModbusPollingService
{
    private readonly ModbusReader reader = new();

    private ConcurrentDictionary<string, NetworkAnalizerState> currentStates = ModbusReader.CreateEmptyStates();

    public IReadOnlyDictionary<string, NetworkAnalizerState> CurrentStates => Volatile.Read(ref currentStates);

    // Агрегатор для накопичення вимірювань
    public MinuteAggregator Aggregator { get; } = new();

    public async Task StartCounterTestAsync(string ipAddress, int port, byte unitId, TimeSpan interval, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                int counter = await reader.ReadCounterAsync(ipAddress, port, unitId);

                Debug.WriteLine($"Counter: {counter}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Modbus error: {ex.Message}");
            }

            try
            {
                await Task.Delay(interval, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    public async Task StartAsync(string ipAddress, int port, byte unitId, TimeSpan interval, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var data = await reader.ReadAsync(
                    ipAddress, port, unitId);

                if (cancellationToken.IsCancellationRequested)
                    break;

                // Оновлення поточних показників
                Volatile.Write(ref currentStates, data);

                // Додавання вимірювань до стека
                Aggregator.AddMeasurements(data);
            }
            catch (Exception)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                var emptyData = ModbusReader.CreateEmptyStates();

                Volatile.Write(ref currentStates, emptyData);
            }

            try
            {
                await Task.Delay(interval, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}