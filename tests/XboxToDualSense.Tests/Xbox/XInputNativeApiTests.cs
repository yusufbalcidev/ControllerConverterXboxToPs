using XboxToDualSense.Xbox;

namespace XboxToDualSense.Tests.Xbox;

/// <summary>
/// Gerçek xinput1_4.dll ile okuma. EntryPointNotFoundException olmaması, #100 sıra numarası
/// bağlamasının (XInputGetStateEx) doğru olduğunu gösterir.
/// </summary>
public class XInputNativeApiTests
{
    [Fact]
    public void GetStateEx_AllSlots_ReturnSuccessOrNotConnected()
    {
        var api = new XInputNativeApi();
        for (uint slot = 0; slot < 4; slot++)
        {
            var result = api.GetStateEx(slot, out _);
            Assert.True(result is 0 or 1167, $"Yuva {slot}: beklenmeyen sonuç {result}");
        }
    }
}
