using System.Collections.Concurrent;
using System.Net.Sockets;
using NModbus;
using VoltagePractice2026.Models;

namespace VoltagePractice2026.Modbus;

public class ModbusReader
{
    private static readonly (string Name, ushort Address)[] Nodes =
    {
        ("Узе", 200),
        ("СЕС", 240),
        ("Мережа", 280),
        ("СЕС 2", 320),
        ("Конденсаторна установка", 360),
        ("Споживання", 400)
    };

    public async Task<ConcurrentDictionary<string, NetworkAnalizerState>> ReadAsync(
        string ipAddress,
        int port,
        byte unitId)
    {
        using var client = new TcpClient();

        await client.ConnectAsync(ipAddress, port);

        var factory = new ModbusFactory();
        using var master = factory.CreateMaster(client);

        var result = new ConcurrentDictionary<string, NetworkAnalizerState>();

        foreach (var node in Nodes)
        {
            ushort[] registers = await master.ReadHoldingRegistersAsync(
                unitId,
                node.Address,
                32);

            NetworkAnalizerState state = ParseState(registers);

            result[node.Name] = state;
        }

        return result;
    }

    public async Task<int> ReadCounterAsync(string ipAddress, int port, byte unitId)
    {
        using var client = new TcpClient();

        await client.ConnectAsync(ipAddress, port);

        var factory = new ModbusFactory();
        using var master = factory.CreateMaster(client);

        ushort[] registers = await master.ReadHoldingRegistersAsync(
            unitId,
            28223,
            2);

        int counter = (registers[0] << 16) | registers[1];

        return counter;
    }


    public static ConcurrentDictionary<string, NetworkAnalizerState> CreateEmptyStates()
    {
        var result = new ConcurrentDictionary<string, NetworkAnalizerState>();

        foreach (var node in Nodes)
        {
            result[node.Name] = new NetworkAnalizerState();
        }

        return result;
    }
    private static NetworkAnalizerState ParseState(ushort[] registers)
    {
        if (registers.Length < 32)
        {
            throw new ArgumentException(
                "Для обробки вузла потрібно щонайменше 32 регістри.",
                nameof(registers));
        }

        return new NetworkAnalizerState
        {
            Current_A = ToFloat(registers, 0),
            Current_B = ToFloat(registers, 2),
            Current_C = ToFloat(registers, 4),

            Voltage_A_B = ToFloat(registers, 6),
            Voltage_B_C = ToFloat(registers, 8),
            Voltage_C_A = ToFloat(registers, 10),

            Voltage_A_N = ToFloat(registers, 12),
            Voltage_B_N = ToFloat(registers, 14),
            Voltage_C_N = ToFloat(registers, 16),

            Active_Power_Total = ToFloat(registers, 18),
            Reactive_Power_Total = ToFloat(registers, 20),
            Apparent_Power_Total = ToFloat(registers, 22),
            Power_Factor_Total = ToFloat(registers, 24),
            Frequency = ToFloat(registers, 26),

            Active_Energy_Received_Out_OF_Load = ToFloat(registers, 28),
            Active_Energy_Delivered_Into_Load = ToFloat(registers, 30)
        };
    }

    private static float ToFloat(ushort[] registers, int index)
    {
        int bits = (registers[index] << 16) | registers[index + 1];

        return BitConverter.Int32BitsToSingle(bits);
    }
}