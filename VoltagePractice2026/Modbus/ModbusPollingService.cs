using System;
using System.Collections.Generic;
using System.Text;

namespace VoltagePractice2026.Modbus;

public class ModbusPollingService
{
    private readonly ModbusReader reader = new();

    public event Action<Dictionary<string, Dictionary<string, float>>>? DataReceived;
    public event Action<Exception>? ErrorOccurred;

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

                DataReceived?.Invoke(data);
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke(ex);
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