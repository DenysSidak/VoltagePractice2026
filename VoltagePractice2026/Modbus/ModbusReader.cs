using System.Net.Sockets;
using NModbus;

namespace VoltagePractice2026.Modbus;

public class ModbusReader
{
    private static readonly string[] ParameterNames =
    {
        "Current_A",
        "Current_B",
        "Current_C",
        "Voltage_A_B",
        "Voltage_B_C",
        "Voltage_C_A",
        "Voltage_A_N",
        "Voltage_B_N",
        "Voltage_C_N",
        "Active_Power_Total",
        "Reactive_Power_Total",
        "Apparent_Power_Total",
        "Power_Factor_Total",
        "Frequency",
        "Active_Energy_Received_Out_OF_Load",
        "Active_Energy_Delivered_Into_Load"
    };

    private static readonly (string Name, ushort Address)[] Nodes =
    {
        ("Узе", 200),
        ("СЕС", 240),
        ("Мережа", 280),
        ("СЕС 2", 320),
        ("Конденсаторна установка", 360),
        ("Споживання", 400)
    };

    public async Task<Dictionary<string, Dictionary<string, float>>> ReadAsync(
        string ipAddress,
        int port,
        byte unitId)
    {
        using var client = new TcpClient();

        await client.ConnectAsync(ipAddress, port);

        var factory = new ModbusFactory();
        using var master = factory.CreateMaster(client);

        var result = new Dictionary<string, Dictionary<string, float>>();

        foreach (var node in Nodes)
        {
            ushort[] registers = await master.ReadHoldingRegistersAsync(
                unitId,
                node.Address,
                32);

            var values = new Dictionary<string, float>();

            for (int i = 0; i < ParameterNames.Length; i++)
            {
                int bits = (registers[i * 2] << 16) | registers[i * 2 + 1];
                values[ParameterNames[i]] = BitConverter.Int32BitsToSingle(bits);
            }

            result[node.Name] = values;
        }

        return result;
    }
}