using System.Text.Json;
using WireView2.Device;
using WireView2.Net;
using Xunit;

namespace WireViewDeviceLib.Tests;

/// <summary>The WireView II Phanteks Edition (product 8) has no fan: no duty on
/// any path. The other editions keep the duty they report.</summary>
public sealed class FanTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("wv-hwmon-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private void Write(string file, string text) => File.WriteAllText(Path.Combine(_dir, file), text);

    [Theory]
    [InlineData(WireViewEdition.Pro2, true)]
    [InlineData(WireViewEdition.Pro2Noctua, true)]
    [InlineData(WireViewEdition.WireView2, true)]
    [InlineData(WireViewEdition.WireView2Phanteks, false)]
    [InlineData(WireViewEdition.Unknown, true)]
    public void Edition_FanCapability(WireViewEdition edition, bool hasFan) =>
        Assert.Equal(hasFan, WireViewEditions.HasFan(edition));

    // ---- hwmon ----

    [Theory]
    [InlineData("102\n", 40)]
    [InlineData("0\n", 0)]
    [InlineData("255\n", 100)]
    public void Hwmon_Pwm1IsTheDuty(string pwm1, int percent)
    {
        Write("pwm1", pwm1);
        Write("fan1_input", "77\n");
        Assert.Equal(percent, HwmonDevice.ReadFanDuty(_dir, WireViewEdition.WireView2));
    }

    [Fact]
    public void Hwmon_OlderModuleFallsBackToFan1Input()
    {
        Write("fan1_input", "37\n");
        Assert.Equal(37, HwmonDevice.ReadFanDuty(_dir, WireViewEdition.Pro2));
    }

    [Fact]
    public void Hwmon_NoFanFileIsNoFan() =>
        Assert.Null(HwmonDevice.ReadFanDuty(_dir, WireViewEdition.WireView2));

    [Fact]
    public void Hwmon_EmptyPwm1IsNoFan()
    {
        Write("pwm1", "");
        Assert.Null(HwmonDevice.ReadFanDuty(_dir, WireViewEdition.WireView2));
    }

    [Fact]
    public void Hwmon_UnreadablePwm1IsNoFan()
    {
        // ENODATA cannot be made on a plain file; a read error takes the same path.
        if (Environment.UserName == "root") return;
        Write("pwm1", "128\n");
        File.SetUnixFileMode(Path.Combine(_dir, "pwm1"), UnixFileMode.None);
        Assert.Null(HwmonDevice.ReadFanDuty(_dir, WireViewEdition.WireView2));
    }

    [Fact]
    public void Hwmon_PhanteksIsNoFanEvenWithPwm1()
    {
        // An older wireviewd still sends a duty for product 8.
        Write("pwm1", "128\n");
        Assert.Null(HwmonDevice.ReadFanDuty(_dir, WireViewEdition.WireView2Phanteks));
    }

    // ---- LAN /sensors ----

    private static WireViewSensorDto Parse(string json) =>
        JsonSerializer.Deserialize(json, WireViewJsonContext.Default.WireViewSensorDto)!;

    [Fact]
    public void Lan_AbsentFanIsNoFan() =>
        Assert.Null(Parse("""{"hwRev":"EF07","pinVoltage":[0,0,0,0,0,0],"pinCurrent":[0,0,0,0,0,0]}""").ToDeviceData().FanDuty);

    [Fact]
    public void Lan_ReportedFanIsKept() =>
        Assert.Equal(55, Parse("""{"hwRev":"EF07","fan":55}""").ToDeviceData().FanDuty);

    [Fact]
    public void Lan_PhanteksFromAnOlderPublisherIsNoFan() =>
        Assert.Null(Parse("""{"hwRev":"EF08","fan":0}""").ToDeviceData().FanDuty);

    [Fact]
    public void Lan_NoFanIsLeftOutOfTheJson()
    {
        string json = JsonSerializer.Serialize(new WireViewSensorDto { HwRev = "EF08" }, WireViewJsonContext.Default.WireViewSensorDto);
        Assert.DoesNotContain("\"fan\"", json);
        json = JsonSerializer.Serialize(new WireViewSensorDto { HwRev = "EF07", Fan = 0 }, WireViewJsonContext.Default.WireViewSensorDto);
        Assert.Contains("\"fan\":0", json);
    }
}
