using System.Buffers.Binary;
using WireView2.Device;
using Xunit;

namespace WireViewDeviceLib.Tests;

/// <summary>The WireView II family (products 7 and 8) next to the Pro II family
/// (5 and 6): editions, sensor frames, config layouts and the firmware gate. The
/// layouts are Thermal Grizzly's WireView software 1.0.8 (WireView2Device.cs).</summary>
public class WireView2FamilyTests
{
    // ---- editions ----

    [Theory]
    [InlineData(0x05, WireViewEdition.Pro2, "WireView Pro II", false)]
    [InlineData(0x06, WireViewEdition.Pro2Noctua, "WireView Pro II Noctua Edition", false)]
    [InlineData(0x07, WireViewEdition.WireView2, "WireView II", true)]
    [InlineData(0x08, WireViewEdition.WireView2Phanteks, "WireView II Phanteks Edition", true)]
    public void Editions_AreKnownByProductId(byte product, WireViewEdition edition, string name, bool wv2)
    {
        Assert.Equal(edition, WireViewEditions.FromIds(0xEF, product));
        Assert.True(WireViewEditions.IsSupported(0xEF, product));
        Assert.Equal(name, WireViewEditions.DisplayName(edition));
        Assert.Equal(wv2, WireViewEditions.IsWireView2Family(edition));
        Assert.Equal(((byte)0xEF, product), WireViewEditions.IdsOf(edition));
        Assert.Equal(edition, WireViewEditions.FromName(name));
        Assert.Equal(wv2 ? "Thermal Grizzly WireView II" : "Thermal Grizzly WireView Pro II",
            WireViewEditions.WelcomeMessageOf(edition));
    }

    [Fact]
    public void Editions_OthersStayUnsupported()
    {
        Assert.False(WireViewEditions.IsSupported(0xEF, 0x09));
        Assert.False(WireViewEditions.IsSupported(0xEE, 0x08));
        Assert.Equal(WireViewEdition.Unknown, WireViewEditions.FromIds(0xEF, 0x04));
        Assert.Equal("WireView Pro II", WireViewEditions.DisplayName(WireViewEdition.Unknown));
        Assert.False(WireViewEditions.IsWireView2Family(WireViewEdition.Unknown));
        Assert.True(WireViewEditions.TryParseHardwareRevision("EF08", out byte v, out byte p));
        Assert.Equal(WireViewEdition.WireView2Phanteks, WireViewEditions.FromIds(v, p));
    }

    // ---- sensor frames ----

    /// <summary>A sensor frame byte by byte: pins (mV, mA), the reserved
    /// temperatures 0x9999 on the WireView II.</summary>
    private static byte[] Frame(bool wv2, int fanDuty = 40, byte pad1 = 0)
    {
        int pins = wv2 ? 16 : 12;
        var b = new byte[wv2 ? 104 : 100];
        BinaryPrimitives.WriteInt16LittleEndian(b.AsSpan(0), 287);
        BinaryPrimitives.WriteInt16LittleEndian(b.AsSpan(2), 300);
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(4), wv2 ? (ushort)0x9999 : (ushort)251);
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(6), wv2 ? (ushort)0x9999 : (ushort)262);
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(8), 5000);
        b[10] = (byte)fanDuty;
        b[11] = pad1;
        if (wv2) BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(12), 2000); // tachometer
        for (int i = 0; i < 6; i++)
        {
            BinaryPrimitives.WriteInt16LittleEndian(b.AsSpan(pins + 12 * i), (short)(12000 + i));
            BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(pins + 12 * i + 4), 1000u * (uint)(i + 1));
        }
        int tail = pins + 72;
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(tail), 1_000_000);
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(tail + 4), 21000);
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(tail + 8), 12002);
        b[tail + 10] = 1; // 450 W
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(tail + 12), 0x0008);
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(tail + 14), 0x0018);
        return b;
    }

    [Fact]
    public void Frame_SizesFollowUpstream()
    {
        Assert.Equal(100, WireViewPro2Device.FrameSize(wireView2: false));
        Assert.Equal(104, WireViewPro2Device.FrameSize(wireView2: true));
    }

    [Theory]
    [InlineData(0x05)]
    [InlineData(0x06)]
    [InlineData(0x07)]
    [InlineData(0x08)]
    public void Frame_DecodesBothFamilies(byte product)
    {
        bool wv2 = product >= 0x07;
        var d = WireViewPro2Device.DecodeFrameForTest(product, Frame(wv2));
        Assert.NotNull(d);
        Assert.Equal(28.7, d!.OnboardTempInC, 3);
        Assert.Equal(30.0, d.OnboardTempOutC, 3);
        Assert.Equal(wv2 ? -100.0 : 25.1, d.ExternalTemp1C, 3);
        Assert.Equal(wv2 ? -100.0 : 26.2, d.ExternalTemp2C, 3);
        // The Phanteks Edition has no fan: no duty, whatever the frame carries.
        Assert.Equal(product == 0x08 ? null : 40, d.FanDuty);
        Assert.Equal(450, d.PsuCapabilityW);
        Assert.Equal(0x0008, d.FaultStatus);
        Assert.Equal(0x0018, d.FaultLog);
        for (int i = 0; i < 6; i++)
        {
            Assert.Equal((12000 + i) / 1000.0, d.PinVoltage[i], 6);
            Assert.Equal(i + 1, d.PinCurrent[i], 6);
        }
    }

    [Fact]
    public void Frame_WireView2ReadAsProIIIsWrong()
    {
        // The tachometer lands on pin 1's voltage: the layouts must not be mixed.
        var d = WireViewPro2Device.DecodeFrameForTest(0x05, Frame(true)[..100]);
        Assert.NotNull(d);
        Assert.Equal(2.0, d!.PinVoltage[0], 6);
    }

    [Theory]
    [InlineData(0x05)]
    [InlineData(0x08)]
    public void Frame_CorruptIsDiscarded(byte product)
    {
        bool wv2 = product >= 0x07;
        Assert.Null(WireViewPro2Device.DecodeFrameForTest(product, Frame(wv2, fanDuty: 105)));
        Assert.Null(WireViewPro2Device.DecodeFrameForTest(product, Frame(wv2, pad1: 122)));
    }

    // ---- config layouts ----

    private const int Wv2 = WireViewPro2Device.WireView2ConfigLayout;

    /// <summary>A WireView II DeviceConfigStructV0, field by field.</summary>
    private static byte[] Wv2Config()
    {
        var b = new byte[52];
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(0), 0xBEEF); // CRC
        b[2] = 0;                                                       // version
        "Phanteks"u8.CopyTo(b.AsSpan(3));
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(36), 0x003F); // buzzer
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(38), 0x0008); // soft power
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(40), 0x0010); // hard power
        BinaryPrimitives.WriteInt16LittleEndian(b.AsSpan(42), 850);     // 85.0 °C
        b[44] = 55;                                                     // OCP A
        b[45] = 95;                                                     // wire OCP 9.5 A
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(46), 675);    // OPP W
        b[48] = 30;                                                     // imbalance %
        b[49] = 12;                                                     // min load A
        b[50] = 5;                                                      // shutdown wait s
        b[51] = (byte)WireViewPro2Device.AVG.AVG_2834MS;
        return b;
    }

    [Fact]
    public void Config_SizesAndLayoutKeys()
    {
        Assert.Equal(72, WireViewPro2Device.ConfigSizeForVersion(0));
        Assert.Equal(74, WireViewPro2Device.ConfigSizeForVersion(1));
        Assert.Equal(96, WireViewPro2Device.ConfigSizeForVersion(2));
        Assert.Equal(52, WireViewPro2Device.ConfigSizeForVersion(Wv2));
        Assert.Equal(52, WireViewPro2Device.WireView2ConfigSize);

        Assert.Equal(Wv2, WireViewPro2Device.ConfigLayoutOf(WireViewEdition.WireView2Phanteks, 0));
        Assert.Equal(Wv2, WireViewPro2Device.ConfigLayoutOf(WireViewEdition.WireView2, 0));
        Assert.Equal(0, WireViewPro2Device.ConfigLayoutOf(WireViewEdition.Pro2, 0));
        Assert.Equal(2, WireViewPro2Device.ConfigLayoutOf(WireViewEdition.Pro2Noctua, 2));
        Assert.Equal(Wv2, WireViewPro2Device.ConfigLayoutOf(0, 52));
        Assert.Equal(0, WireViewPro2Device.ConfigLayoutOf(0, 72));
        Assert.Equal(2, WireViewPro2Device.ConfigLayoutOf(2, 52));
        Assert.Equal(0, WireViewPro2Device.DeviceConfigVersionOf(Wv2));
        Assert.Equal(2, WireViewPro2Device.DeviceConfigVersionOf(2));

        Assert.True(WireViewPro2Device.LayoutHasAveraging(Wv2));
        Assert.False(WireViewPro2Device.LayoutHasUiV2(Wv2));
        Assert.False(WireViewPro2Device.LayoutHasAveraging(0));
        Assert.True(WireViewPro2Device.LayoutHasAveraging(1));
        Assert.True(WireViewPro2Device.LayoutHasUiV2(2));
    }

    [Theory]
    [InlineData(Wv2)]
    [InlineData(0)]   // a version 0 config of the WireView II's size is one
    public void Config_WireView2Decodes(int version)
    {
        var c = WireViewPro2Device.DeserializeConfig(version, Wv2Config());
        Assert.Equal(0xBEEF, c.Crc);
        Assert.Equal("Phanteks", System.Text.Encoding.ASCII.GetString(c.FriendlyName).TrimEnd('\0'));
        Assert.Equal(0x003F, c.FaultBuzzerEnable);
        Assert.Equal(0x0008, c.FaultSoftPowerEnable);
        Assert.Equal(0x0010, c.FaultHardPowerEnable);
        Assert.Equal(0, c.FaultDisplayEnable);
        Assert.Equal(850, c.TsFaultThreshold);
        Assert.Equal(55, c.OcpFaultThreshold);
        Assert.Equal(95, c.WireOcpFaultThreshold);
        Assert.Equal(675, c.OppFaultThreshold);
        Assert.Equal(30, c.CurrentImbalanceFaultThreshold);
        Assert.Equal(12, c.CurrentImbalanceFaultMinLoad);
        Assert.Equal(5, c.ShutdownWaitTime);
        Assert.Equal(WireViewPro2Device.AVG.AVG_2834MS, c.Average);
        Assert.Equal(0, c.BacklightDuty);
    }

    [Fact]
    public void Config_WireView2RoundTripsByteExact()
    {
        var raw = Wv2Config();
        var c = WireViewPro2Device.DeserializeConfig(Wv2, raw);
        Assert.Equal(raw, WireViewPro2Device.SerializeConfig(c, Wv2));
    }

    [Theory]
    [InlineData(Wv2)]
    [InlineData(0)]
    public void Config_WireView2MergeChangesOnlyTheEditedBytes(int version)
    {
        var raw = Wv2Config();
        var edited = WireViewPro2Device.DeserializeConfig(Wv2, raw);
        edited.OppFaultThreshold = 600;
        edited.ShutdownWaitTime = 9;
        // Fields the WireView II has not: changing them changes nothing.
        edited.BacklightDuty = 77;
        edited.FaultDisplayEnable = 0xFFFF;
        edited.LoggingInterval = 60;

        var merged = WireViewPro2Device.MergeConfigChanges(version, raw, edited);

        Assert.Equal(52, merged.Length);
        var want = (byte[])raw.Clone();
        BinaryPrimitives.WriteUInt16LittleEndian(want.AsSpan(46), 600);
        want[50] = 9;
        Assert.Equal(want, merged);
    }

    [Fact]
    public void Config_ProIILayoutsUnchanged()
    {
        // A 72-byte version 0 config stays the Pro II's V1 layout.
        var v1 = new byte[72];
        v1[2] = 0;
        "Pro II"u8.CopyTo(v1.AsSpan(3));
        var c = WireViewPro2Device.DeserializeConfig(0, v1);
        Assert.Equal("Pro II", System.Text.Encoding.ASCII.GetString(c.FriendlyName).TrimEnd('\0'));
        Assert.Equal(72, WireViewPro2Device.SerializeConfig(c, 0).Length);
        Assert.Equal(96, WireViewPro2Device.SerializeConfig(c, 2).Length);
    }

    // ---- firmware ----

    [Theory]
    [InlineData(0x05, true)]
    [InlineData(0x06, true)]
    [InlineData(0x07, false)]
    [InlineData(0x08, false)]
    public void Firmware_ProIIImageNeverGoesOntoAWireView2(byte product, bool matches)
    {
        var image = new FirmwareImageInfo(0xEF, 0x05, 5, "TG-WV-PRO2-FW_20260902_0741");
        Assert.Equal(matches, FirmwareCompatibility.ProductMatches(image, 0xEF, product));
        if (!matches)
            Assert.Equal(FlashVerdict.ProductMismatch,
                FirmwareCompatibility.Evaluate(image, 0xEF, product, 4, null));
    }
}
