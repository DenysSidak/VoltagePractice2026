using System.Collections.Concurrent;
using System.Threading;
using VoltagePractice2026.Models;

namespace VoltagePractice2026.Modbus;

public class ModbusPollingService
{
    private readonly ModbusReader reader = new();

    private ConcurrentDictionary<string, NetworkAnalizerState> currentStates =
        ModbusReader.CreateEmptyStates();

    public IReadOnlyDictionary<string, NetworkAnalizerState> CurrentStates =>
        Volatile.Read(ref currentStates);

    public async Task StartAsync(
        string ipAddress,
        int port,
        byte unitId,
        TimeSpan interval,
        CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var data = await reader.ReadAsync(ipAddress, port, unitId);

                if (cancellationToken.IsCancellationRequested)
                    break;

                Volatile.Write(ref currentStates, data);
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