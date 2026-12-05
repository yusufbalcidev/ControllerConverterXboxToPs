using System.Runtime.InteropServices;

namespace XboxToDualSense.Xbox;

/// <summary>XInput çağrılarının soyutlaması (testte sahtesi kullanılır).</summary>
public interface IXInputApi
{
    /// <summary>0 = başarı, 1167 (ERROR_DEVICE_NOT_CONNECTED) = bağlı değil.</summary>
    uint GetStateEx(uint slot, out XboxPadState state);

    void SetState(uint slot, ushort leftMotor, ushort rightMotor);
}

/// <summary>xinput1_4.dll üzerinden gerçek XInput erişimi.</summary>
public sealed class XInputNativeApi : IXInputApi
{
    public const uint ErrorDeviceNotConnected = 1167;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeState
    {
        public uint PacketNumber;
        public ushort Buttons;
        public byte LeftTrigger, RightTrigger;
        public short LX, LY, RX, RY;
        public uint Reserved;   // belgelenmemiş fonksiyon fazladan bayt yazarsa diye güvenlik payı
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeVibration
    {
        public ushort LeftMotorSpeed, RightMotorSpeed;
    }

    // Guide tuşunu da döndüren belgelenmemiş XInputGetStateEx (sıra no #100).
    [DllImport("xinput1_4.dll", EntryPoint = "#100")]
    private static extern uint XInputGetStateEx(uint dwUserIndex, out NativeState state);

    [DllImport("xinput1_4.dll", EntryPoint = "XInputSetState")]
    private static extern uint XInputSetState(uint dwUserIndex, ref NativeVibration vibration);

    public uint GetStateEx(uint slot, out XboxPadState state)
    {
        var result = XInputGetStateEx(slot, out var s);
        state = result == 0
            ? new XboxPadState(s.Buttons, s.LeftTrigger, s.RightTrigger, s.LX, s.LY, s.RX, s.RY)
            : default;
        return result;
    }

    public void SetState(uint slot, ushort leftMotor, ushort rightMotor)
    {
        var v = new NativeVibration { LeftMotorSpeed = leftMotor, RightMotorSpeed = rightMotor };
        XInputSetState(slot, ref v);
    }
}
