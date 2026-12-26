using MyConsolePad.Linux.Services;

Console.WriteLine("╔══════════════════════════════════════════════════╗");
Console.WriteLine("║       MainPad Linux Receiver v1.2.0 (Flex Bro)   ║");
Console.WriteLine("╚══════════════════════════════════════════════════╝");

using var factory = new UInputControllerFactory();
Console.WriteLine($"[uinput] {factory.StatusMessage}");

using var deviceManager = new DeviceManager(factory);
await using var server = new UdpGamepadServer(deviceManager);

deviceManager.DeviceConnected += info =>
    Console.WriteLine($"[+] Player {info.PlayerSlot} TERHUBUNG: {info.DeviceName} ({info.Transport}, {info.EndPoint}, Baterai: {info.BatteryPercent}%)");

deviceManager.DeviceDisconnected += info =>
    Console.WriteLine($"[-] Player {info.PlayerSlot} TERPUTUS: {info.DeviceName}");

if (args.Contains("--hotspot"))
{
    Console.WriteLine($"[hotspot] {await LinuxHotspotService.StartHotspotAsync()}");
}

server.Start();
Console.WriteLine("[server] Mendengarkan UDP :39515 & Discovery :39516");
Console.WriteLine("Perintah: [l] Daftar Device | [h] Nyalakan Hotspot | [d <slot>] Putuskan | [q] Keluar");

while (true)
{
    string? line = Console.ReadLine()?.Trim();
    if (string.IsNullOrEmpty(line))
    {
        continue;
    }

    if (line.Equals("q", StringComparison.OrdinalIgnoreCase))
    {
        break;
    }

    if (line.Equals("l", StringComparison.OrdinalIgnoreCase))
    {
        var devices = deviceManager.GetConnectedDevices();
        if (devices.Count == 0)
        {
            Console.WriteLine("Belum ada perangkat terhubung.");
        }
        else
        {
            foreach (var d in devices)
            {
                Console.WriteLine($"  P{d.PlayerSlot}: {d.DeviceName} | {d.Transport} | {d.EndPoint} | Baterai {d.BatteryPercent}%");
            }
        }
    }
    else if (line.Equals("h", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine($"[hotspot] {await LinuxHotspotService.StartHotspotAsync()}");
    }
    else if (line.StartsWith("d ", StringComparison.OrdinalIgnoreCase) &&
             int.TryParse(line[2..].Trim(), out int slot))
    {
        Console.WriteLine(deviceManager.DisconnectSlot(slot)
            ? $"Player {slot} diputuskan."
            : $"Player {slot} tidak ditemukan.");
    }
}
