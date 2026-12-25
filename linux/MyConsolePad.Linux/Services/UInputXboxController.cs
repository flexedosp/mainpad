using System.Runtime.InteropServices;
using System.Text;
using MyConsolePad.Linux.Protocol;

namespace MyConsolePad.Linux.Services;

public interface IVirtualController : IDisposable
{
    void Connect();
    void SubmitInput(in InputPacket input);
}

public interface IVirtualControllerFactory : IDisposable
{
    bool IsDriverAvailable { get; }
    string StatusMessage { get; }
    IVirtualController? CreateController(int playerSlot);
}

public sealed class UInputControllerFactory : IVirtualControllerFactory
{
    public bool IsDriverAvailable { get; }
    public string StatusMessage { get; }

    public UInputControllerFactory()
    {
        if (!OperatingSystem.IsLinux())
        {
            IsDriverAvailable = false;
            StatusMessage = "uinput hanya tersedia di sistem Linux.";
            return;
        }

        if (!File.Exists("/dev/uinput"))
        {
            IsDriverAvailable = false;
            StatusMessage = "/dev/uinput tidak ditemukan. Jalankan: sudo modprobe uinput";
            return;
        }

        int fd = UInputNative.Open("/dev/uinput", UInputNative.O_WRONLY | UInputNative.O_NONBLOCK);
        if (fd < 0)
        {
            IsDriverAvailable = false;
            StatusMessage = "Tidak ada akses ke /dev/uinput. Jalankan ./install-udev.sh atau sudo.";
            return;
        }

        UInputNative.Close(fd);
        IsDriverAvailable = true;
        StatusMessage = "Linux uinput aktif — siap membuat Virtual Xbox 360 Controller.";
    }

    public IVirtualController? CreateController(int playerSlot) =>
        IsDriverAvailable ? new UInputXboxController(playerSlot) : null;

    public void Dispose() { }
}

internal sealed unsafe class UInputXboxController : IVirtualController
{
    private readonly int _playerSlot;
    private int _fd = -1;

    public UInputXboxController(int playerSlot)
    {
        _playerSlot = playerSlot;
    }

    public void Connect()
    {
        if (_fd >= 0)
        {
            return;
        }

        _fd = UInputNative.Open("/dev/uinput", UInputNative.O_WRONLY | UInputNative.O_NONBLOCK);
        if (_fd < 0)
        {
            throw new InvalidOperationException("Gagal membuka /dev/uinput.");
        }

        EnableEvent(UInputNative.EV_SYN);
        EnableEvent(UInputNative.EV_KEY);
        EnableEvent(UInputNative.EV_ABS);

        ushort[] keys =
        [
            UInputNative.BTN_A, UInputNative.BTN_B, UInputNative.BTN_X, UInputNative.BTN_Y,
            UInputNative.BTN_TL, UInputNative.BTN_TR,
            UInputNative.BTN_SELECT, UInputNative.BTN_START, UInputNative.BTN_MODE,
            UInputNative.BTN_THUMBL, UInputNative.BTN_THUMBR
        ];
        foreach (ushort key in keys)
        {
            UInputNative.Ioctl(_fd, UInputNative.UI_SET_KEYBIT, key);
        }

        SetupAxis(UInputNative.ABS_X, -32768, 32767, 16, 128);
        SetupAxis(UInputNative.ABS_Y, -32768, 32767, 16, 128);
        SetupAxis(UInputNative.ABS_RX, -32768, 32767, 16, 128);
        SetupAxis(UInputNative.ABS_RY, -32768, 32767, 16, 128);
        SetupAxis(UInputNative.ABS_Z, 0, 255, 0, 0);
        SetupAxis(UInputNative.ABS_RZ, 0, 255, 0, 0);
        SetupAxis(UInputNative.ABS_HAT0X, -1, 1, 0, 0);
        SetupAxis(UInputNative.ABS_HAT0Y, -1, 1, 0, 0);

        var setup = new UInputNative.UInputSetup
        {
            Id = new UInputNative.InputId
            {
                BusType = UInputNative.BUS_USB,
                Vendor = 0x045E,
                Product = 0x028E,
                Version = 0x0110
            },
            FfEffectsMax = 0
        };

        byte[] nameBytes = Encoding.ASCII.GetBytes($"MainPad Xbox 360 #{_playerSlot}");
        int copyLen = Math.Min(nameBytes.Length, 79);
        for (int i = 0; i < copyLen; i++)
        {
            setup.Name[i] = nameBytes[i];
        }

        UInputNative.Ioctl(_fd, UInputNative.UI_DEV_SETUP, ref setup);
        UInputNative.Ioctl(_fd, UInputNative.UI_DEV_CREATE, 0);
    }

    public void SubmitInput(in InputPacket input)
    {
        if (_fd < 0)
        {
            return;
        }

        Emit(UInputNative.EV_KEY, UInputNative.BTN_A, input.Buttons.HasFlag(XboxButtonMask.A) ? 1 : 0);
        Emit(UInputNative.EV_KEY, UInputNative.BTN_B, input.Buttons.HasFlag(XboxButtonMask.B) ? 1 : 0);
        Emit(UInputNative.EV_KEY, UInputNative.BTN_X, input.Buttons.HasFlag(XboxButtonMask.X) ? 1 : 0);
        Emit(UInputNative.EV_KEY, UInputNative.BTN_Y, input.Buttons.HasFlag(XboxButtonMask.Y) ? 1 : 0);
        Emit(UInputNative.EV_KEY, UInputNative.BTN_TL, input.Buttons.HasFlag(XboxButtonMask.LeftShoulder) ? 1 : 0);
        Emit(UInputNative.EV_KEY, UInputNative.BTN_TR, input.Buttons.HasFlag(XboxButtonMask.RightShoulder) ? 1 : 0);
        Emit(UInputNative.EV_KEY, UInputNative.BTN_SELECT, input.Buttons.HasFlag(XboxButtonMask.Back) ? 1 : 0);
        Emit(UInputNative.EV_KEY, UInputNative.BTN_START, input.Buttons.HasFlag(XboxButtonMask.Start) ? 1 : 0);
        Emit(UInputNative.EV_KEY, UInputNative.BTN_MODE, input.Buttons.HasFlag(XboxButtonMask.Guide) ? 1 : 0);
        Emit(UInputNative.EV_KEY, UInputNative.BTN_THUMBL, input.Buttons.HasFlag(XboxButtonMask.LeftThumb) ? 1 : 0);
        Emit(UInputNative.EV_KEY, UInputNative.BTN_THUMBR, input.Buttons.HasFlag(XboxButtonMask.RightThumb) ? 1 : 0);

        int hatX = (input.Buttons.HasFlag(XboxButtonMask.DPadRight) ? 1 : 0) -
                   (input.Buttons.HasFlag(XboxButtonMask.DPadLeft) ? 1 : 0);
        int hatY = (input.Buttons.HasFlag(XboxButtonMask.DPadDown) ? 1 : 0) -
                   (input.Buttons.HasFlag(XboxButtonMask.DPadUp) ? 1 : 0);

        Emit(UInputNative.EV_ABS, UInputNative.ABS_HAT0X, hatX);
        Emit(UInputNative.EV_ABS, UInputNative.ABS_HAT0Y, hatY);

        Emit(UInputNative.EV_ABS, UInputNative.ABS_X, input.LeftStickX);
        Emit(UInputNative.EV_ABS, UInputNative.ABS_Y, NegateAxis(input.LeftStickY));
        Emit(UInputNative.EV_ABS, UInputNative.ABS_RX, input.RightStickX);
        Emit(UInputNative.EV_ABS, UInputNative.ABS_RY, NegateAxis(input.RightStickY));

        Emit(UInputNative.EV_ABS, UInputNative.ABS_Z, input.LeftTrigger);
        Emit(UInputNative.EV_ABS, UInputNative.ABS_RZ, input.RightTrigger);

        Emit(UInputNative.EV_SYN, UInputNative.SYN_REPORT, 0);
    }

    private static int NegateAxis(short value) =>
        value == short.MinValue ? short.MaxValue : -value;

    private void EnableEvent(ushort ev) =>
        UInputNative.Ioctl(_fd, UInputNative.UI_SET_EVBIT, ev);

    private void SetupAxis(ushort code, int min, int max, int fuzz, int flat)
    {
        UInputNative.Ioctl(_fd, UInputNative.UI_SET_ABSBIT, code);
        var abs = new UInputNative.UInputAbsSetup
        {
            Code = code,
            AbsInfo = new UInputNative.InputAbsInfo
            {
                Minimum = min,
                Maximum = max,
                Fuzz = fuzz,
                Flat = flat
            }
        };
        UInputNative.Ioctl(_fd, UInputNative.UI_ABS_SETUP, ref abs);
    }

    private void Emit(ushort type, ushort code, int value)
    {
        var ev = new UInputNative.InputEvent
        {
            Type = type,
            Code = code,
            Value = value
        };
        UInputNative.Write(_fd, &ev, sizeof(UInputNative.InputEvent));
    }

    public void Dispose()
    {
        if (_fd >= 0)
        {
            UInputNative.Ioctl(_fd, UInputNative.UI_DEV_DESTROY, 0);
            UInputNative.Close(_fd);
            _fd = -1;
        }
    }
}

internal static partial class UInputNative
{
    public const int O_WRONLY = 1;
    public const int O_NONBLOCK = 2048;

    public const ushort BUS_USB = 0x03;

    public const ushort EV_SYN = 0x00;
    public const ushort EV_KEY = 0x01;
    public const ushort EV_ABS = 0x03;
    public const ushort SYN_REPORT = 0x00;

    public const ushort BTN_A = 0x130;
    public const ushort BTN_B = 0x131;
    public const ushort BTN_X = 0x133;
    public const ushort BTN_Y = 0x134;
    public const ushort BTN_TL = 0x136;
    public const ushort BTN_TR = 0x137;
    public const ushort BTN_SELECT = 0x13A;
    public const ushort BTN_START = 0x13B;
    public const ushort BTN_MODE = 0x13C;
    public const ushort BTN_THUMBL = 0x13D;
    public const ushort BTN_THUMBR = 0x13E;

    public const ushort ABS_X = 0x00;
    public const ushort ABS_Y = 0x01;
    public const ushort ABS_Z = 0x02;
    public const ushort ABS_RX = 0x03;
    public const ushort ABS_RY = 0x04;
    public const ushort ABS_RZ = 0x05;
    public const ushort ABS_HAT0X = 0x10;
    public const ushort ABS_HAT0Y = 0x11;

    public const uint UI_DEV_CREATE = 0x5501;
    public const uint UI_DEV_DESTROY = 0x5502;
    public const uint UI_SET_EVBIT = 0x40045564;
    public const uint UI_SET_KEYBIT = 0x40045565;
    public const uint UI_SET_ABSBIT = 0x40045567;
    public const uint UI_DEV_SETUP = 0x405C5503;
    public const uint UI_ABS_SETUP = 0x401C5504;

    [StructLayout(LayoutKind.Sequential)]
    public struct InputId
    {
        public ushort BusType;
        public ushort Vendor;
        public ushort Product;
        public ushort Version;
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct UInputSetup
    {
        public InputId Id;
        public fixed byte Name[80];
        public uint FfEffectsMax;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct InputAbsInfo
    {
        public int Value;
        public int Minimum;
        public int Maximum;
        public int Fuzz;
        public int Flat;
        public int Resolution;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct UInputAbsSetup
    {
        public ushort Code;
        public ushort Padding;
        public InputAbsInfo AbsInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct InputEvent
    {
        public long TvSec;
        public long TvUsec;
        public ushort Type;
        public ushort Code;
        public int Value;
    }

    [LibraryImport("libc", EntryPoint = "open", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    public static partial int Open(string pathname, int flags);

    [LibraryImport("libc", EntryPoint = "close", SetLastError = true)]
    public static partial int Close(int fd);

    [LibraryImport("libc", EntryPoint = "ioctl", SetLastError = true)]
    public static partial int Ioctl(int fd, uint request, uint arg);

    [LibraryImport("libc", EntryPoint = "ioctl", SetLastError = true)]
    public static partial int Ioctl(int fd, uint request, ref UInputSetup arg);

    [LibraryImport("libc", EntryPoint = "ioctl", SetLastError = true)]
    public static partial int Ioctl(int fd, uint request, ref UInputAbsSetup arg);

    [LibraryImport("libc", EntryPoint = "write", SetLastError = true)]
    public static unsafe partial nint Write(int fd, InputEvent* buf, nint count);
}
