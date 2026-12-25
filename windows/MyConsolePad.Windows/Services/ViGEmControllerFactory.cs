using MyConsolePad.Windows.Protocol;
using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Exceptions;
using Nefarius.ViGEm.Client.Targets;
using Nefarius.ViGEm.Client.Targets.Xbox360;

namespace MyConsolePad.Windows.Services;

public sealed class ViGEmControllerFactory : IVirtualControllerFactory
{
    private ViGEmClient? _client;

    public bool IsDriverAvailable { get; private set; }
    public string StatusMessage { get; private set; } = string.Empty;

    public ViGEmControllerFactory()
    {
        TryInitialize();
    }

    public bool TryInitialize()
    {
        if (IsDriverAvailable && _client is not null)
        {
            return true;
        }

        _client?.Dispose();
        _client = null;

        try
        {
            _client = new ViGEmClient();
            IsDriverAvailable = true;
            StatusMessage = "ViGEmBus driver aktif — siap membuat Virtual Xbox 360 Controller.";
            return true;
        }
        catch (VigemBusNotFoundException)
        {
            IsDriverAvailable = false;
            StatusMessage = "ViGEmBus driver belum terpasang. Klik tombol di bawah untuk mengunduh & memasangnya.";
            return false;
        }
        catch (Exception ex)
        {
            IsDriverAvailable = false;
            StatusMessage = $"ViGEmBus error: {ex.Message}";
            return false;
        }
    }

    public IVirtualController? CreateController(int playerSlot)
    {
        if (_client is null || !IsDriverAvailable)
        {
            return null;
        }

        return new ViGEmXboxController(_client.CreateXbox360Controller());
    }

    public void Dispose()
    {
        _client?.Dispose();
    }
}

internal sealed class ViGEmXboxController : IVirtualController
{
    private readonly IXbox360Controller _controller;
    private bool _connected;

    public event Action<byte, byte>? RumbleReceived;

    public ViGEmXboxController(IXbox360Controller controller)
    {
        _controller = controller;
        _controller.AutoSubmitReport = false;
        _controller.FeedbackReceived += OnFeedbackReceived;
    }

    public void Connect()
    {
        if (_connected)
        {
            return;
        }

        _controller.Connect();
        _connected = true;
    }

    public void SubmitInput(in InputPacket input)
    {
        if (!_connected)
        {
            return;
        }

        SetButton(Xbox360Button.Up, input.Buttons.HasFlag(XboxButtonMask.DPadUp));
        SetButton(Xbox360Button.Down, input.Buttons.HasFlag(XboxButtonMask.DPadDown));
        SetButton(Xbox360Button.Left, input.Buttons.HasFlag(XboxButtonMask.DPadLeft));
        SetButton(Xbox360Button.Right, input.Buttons.HasFlag(XboxButtonMask.DPadRight));
        SetButton(Xbox360Button.Start, input.Buttons.HasFlag(XboxButtonMask.Start));
        SetButton(Xbox360Button.Back, input.Buttons.HasFlag(XboxButtonMask.Back));
        SetButton(Xbox360Button.LeftThumb, input.Buttons.HasFlag(XboxButtonMask.LeftThumb));
        SetButton(Xbox360Button.RightThumb, input.Buttons.HasFlag(XboxButtonMask.RightThumb));
        SetButton(Xbox360Button.LeftShoulder, input.Buttons.HasFlag(XboxButtonMask.LeftShoulder));
        SetButton(Xbox360Button.RightShoulder, input.Buttons.HasFlag(XboxButtonMask.RightShoulder));
        SetButton(Xbox360Button.Guide, input.Buttons.HasFlag(XboxButtonMask.Guide));
        SetButton(Xbox360Button.A, input.Buttons.HasFlag(XboxButtonMask.A));
        SetButton(Xbox360Button.B, input.Buttons.HasFlag(XboxButtonMask.B));
        SetButton(Xbox360Button.X, input.Buttons.HasFlag(XboxButtonMask.X));
        SetButton(Xbox360Button.Y, input.Buttons.HasFlag(XboxButtonMask.Y));

        _controller.SetSliderValue(Xbox360Slider.LeftTrigger, input.LeftTrigger);
        _controller.SetSliderValue(Xbox360Slider.RightTrigger, input.RightTrigger);

        _controller.SetAxisValue(Xbox360Axis.LeftThumbX, input.LeftStickX);
        _controller.SetAxisValue(Xbox360Axis.LeftThumbY, input.LeftStickY);
        _controller.SetAxisValue(Xbox360Axis.RightThumbX, input.RightStickX);
        _controller.SetAxisValue(Xbox360Axis.RightThumbY, input.RightStickY);

        _controller.SubmitReport();
    }

    private void SetButton(Xbox360Button button, bool pressed) =>
        _controller.SetButtonState(button, pressed);

    private void OnFeedbackReceived(object? sender, Xbox360FeedbackReceivedEventArgs e) =>
        RumbleReceived?.Invoke(e.LargeMotor, e.SmallMotor);

    public void Dispose()
    {
        _controller.FeedbackReceived -= OnFeedbackReceived;
        if (_connected)
        {
            _controller.Disconnect();
            _connected = false;
        }
    }
}
