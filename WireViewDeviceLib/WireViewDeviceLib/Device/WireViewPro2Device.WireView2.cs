using System;
using System.Runtime.InteropServices;

namespace WireView2.Device
{
    /// <summary>
    /// The WireView II family (WireView II, product 7, and its Phanteks Edition,
    /// product 8), as upstream 1.0.8's WireView2Device speaks it: the Pro II's
    /// commands, a 104-byte sensor frame with a fan tachometer, a 52-byte config
    /// (DeviceConfigStructV0, its only layout) and no screen.
    ///
    /// The app handles configs as a <see cref="DeviceConfigStructV3"/> and a layout
    /// key: the device's config version (0, 1, 2) for the Pro II family, and
    /// <see cref="WireView2ConfigLayout"/> for this one, whose version byte is also
    /// 0. <see cref="ConfigSizeForVersion"/>, <see cref="DeserializeConfig"/>,
    /// <see cref="SerializeConfig"/> and <see cref="MergeConfigChanges"/> take that
    /// key; a config read off a device or the network gets it from
    /// <see cref="ConfigLayoutOf(WireViewEdition, int)"/> or
    /// <see cref="ConfigLayoutOf(int, int)"/>, and <see cref="DeviceConfigVersionOf"/>
    /// turns it back into the byte the device and wireviewd expect.
    /// </summary>
    public partial class WireViewPro2Device
    {
        /// <summary>Layout key of the WireView II config (its version byte is 0, as
        /// the Pro II's oldest layout). Outside 0..255, so no device version byte
        /// ever equals it.</summary>
        public const int WireView2ConfigLayout = 0x100;

        /// <summary>Size of the WireView II's DeviceConfigStructV0.</summary>
        public static readonly int WireView2ConfigSize = Marshal.SizeOf<DeviceConfigStructWireView2>();

        private static readonly int SensorStructWireView2Size = Marshal.SizeOf<SensorStructWireView2>();

        /// <summary>The layout key of a config from a device of this edition.</summary>
        public static int ConfigLayoutOf(WireViewEdition edition, int configVersion) =>
            WireViewEditions.IsWireView2Family(edition) && configVersion == 0 ? WireView2ConfigLayout : configVersion;

        /// <summary>The layout key of a config whose edition is not at hand (a LAN
        /// publisher's GET /config): the WireView II config is the only one of its
        /// size, so a version 0 config of that size is one.</summary>
        public static int ConfigLayoutOf(int configVersion, int length) =>
            configVersion == 0 && length == WireView2ConfigSize ? WireView2ConfigLayout : configVersion;

        /// <summary>The config version byte a layout key stands for.</summary>
        public static int DeviceConfigVersionOf(int layout) => layout == WireView2ConfigLayout ? 0 : layout;

        /// <summary>Whether a config layout carries the averaging setting.</summary>
        public static bool LayoutHasAveraging(int layout) => layout >= 1;

        /// <summary>Whether a config layout carries the V2 display settings (themes).</summary>
        public static bool LayoutHasUiV2(int layout) => layout is >= 2 and < WireView2ConfigLayout;

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        private struct SensorStructWireView2
        {
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
            public short[] Ts;          // 0.1 °C: TS1, TS2, two reserved
            public ushort Vdd;          // mV
            public byte FanDuty;        // %
            public ushort FanTach;

            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 6)]
            public PowerSensor[] PowerReadings;

            public uint TotalPower;     // mW
            public uint TotalCurrent;   // mA
            public ushort AvgVoltage;   // mV
            public HpwrCapability HpwrCapability;
            public ushort FaultStatus;
            public ushort FaultLog;
        }

        /// <summary>The WireView II's DeviceConfigStructV0 (Pack=4, 52 bytes).</summary>
        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        public struct DeviceConfigStructWireView2
        {
            public ushort Crc;
            public byte Version;

            [MarshalAs(UnmanagedType.ByValArray, SizeConst = DEVICE_STR_LEN)]
            public byte[] FriendlyName;

            public ushort FaultBuzzerEnable;
            public ushort FaultSoftPowerEnable;
            public ushort FaultHardPowerEnable;
            public short TsFaultThreshold;
            public byte OcpFaultThreshold;
            public byte WireOcpFaultThreshold;
            public ushort OppFaultThreshold;
            public byte CurrentImbalanceFaultThreshold;
            public byte CurrentImbalanceFaultMinLoad;
            public byte ShutdownWaitTime;
            public AVG Average;
        }

        /// <summary>A WireView II config in the app's V3 shape. The fields the
        /// WireView II has not (fan, backlight, display, display alarms, logging
        /// interval) stay zero, as upstream's editor shows them.</summary>
        internal static DeviceConfigStructV3 ConvertConfigWireView2ToV3(DeviceConfigStructWireView2 c) => new()
        {
            Crc = c.Crc,
            Version = c.Version,
            FriendlyName = c.FriendlyName ?? new byte[DEVICE_STR_LEN],
            FaultBuzzerEnable = c.FaultBuzzerEnable,
            FaultSoftPowerEnable = c.FaultSoftPowerEnable,
            FaultHardPowerEnable = c.FaultHardPowerEnable,
            TsFaultThreshold = c.TsFaultThreshold,
            OcpFaultThreshold = c.OcpFaultThreshold,
            WireOcpFaultThreshold = c.WireOcpFaultThreshold,
            OppFaultThreshold = c.OppFaultThreshold,
            CurrentImbalanceFaultThreshold = c.CurrentImbalanceFaultThreshold,
            CurrentImbalanceFaultMinLoad = c.CurrentImbalanceFaultMinLoad,
            ShutdownWaitTime = c.ShutdownWaitTime,
            Average = c.Average,
        };

        internal static DeviceConfigStructWireView2 ConvertConfigV3ToWireView2(DeviceConfigStructV3 c) => new()
        {
            Crc = c.Crc,
            Version = c.Version,
            FriendlyName = c.FriendlyName ?? new byte[DEVICE_STR_LEN],
            FaultBuzzerEnable = c.FaultBuzzerEnable,
            FaultSoftPowerEnable = c.FaultSoftPowerEnable,
            FaultHardPowerEnable = c.FaultHardPowerEnable,
            TsFaultThreshold = c.TsFaultThreshold,
            OcpFaultThreshold = c.OcpFaultThreshold,
            WireOcpFaultThreshold = c.WireOcpFaultThreshold,
            OppFaultThreshold = c.OppFaultThreshold,
            CurrentImbalanceFaultThreshold = c.CurrentImbalanceFaultThreshold,
            CurrentImbalanceFaultMinLoad = c.CurrentImbalanceFaultMinLoad,
            ShutdownWaitTime = c.ShutdownWaitTime,
            Average = c.Average,
        };

        /// <summary>A WireView II frame as the app shows it: two onboard
        /// temperatures, the reserved two absent (-100, as upstream), the duty the
        /// device reports, and no duty at all for the fanless Phanteks Edition.</summary>
        private DeviceData MapSensorStructWireView2(SensorStructWireView2 ss)
        {
            var dd = new DeviceData
            {
                Connected = true,
                HardwareRevision = HardwareRevision,
                FirmwareVersion = FirmwareVersion,
                OnboardTempInC = ss.Ts[0] / 10.0,
                OnboardTempOutC = ss.Ts[1] / 10.0,
                ExternalTemp1C = -100.0,
                ExternalTemp2C = -100.0,
                PsuCapabilityW = PsuCapabilityWatts(ss.HpwrCapability),
                FaultStatus = ss.FaultStatus,
                FaultLog = ss.FaultLog,
                FanDuty = WireViewEditions.HasFan(Edition) ? ss.FanDuty : null,
            };
            for (int i = 0; i < 6; i++)
            {
                dd.PinVoltage[i] = ss.PowerReadings[i].Voltage / 1000.0;
                dd.PinCurrent[i] = ss.PowerReadings[i].Current / 1000.0;
            }
            return dd;
        }

        private static int PsuCapabilityWatts(HpwrCapability cap) => cap switch
        {
            HpwrCapability.PSU_CAP_600W => 600,
            HpwrCapability.PSU_CAP_450W => 450,
            HpwrCapability.PSU_CAP_300W => 300,
            HpwrCapability.PSU_CAP_150W => 150,
            _ => 0,
        };

        /// <summary>Decodes a raw sensor frame of either family; null when the frame
        /// fails the sanity check (see <see cref="ReadSensorValues"/>). For tests.</summary>
        internal static DeviceData? DecodeFrameForTest(byte productId, byte[] frame)
        {
            var d = new WireViewPro2Device("test");
            d.ProductId = productId;
            d.VendorId = WireViewEditions.ThermalGrizzlyVendorId;
            bool wireView2 = WireViewEditions.IsWireView2Family(d.Edition);
            if (FrameLooksCorrupt(frame)) return null;
            return wireView2
                ? d.MapSensorStructWireView2(BytesToStruct<SensorStructWireView2>(frame))
                : d.MapSensorStruct(BytesToStruct<SensorStruct>(frame));
        }

        /// <summary>Size of the sensor frame of either family. For tests.</summary>
        internal static int FrameSize(bool wireView2) => wireView2 ? SensorStructWireView2Size : SensorStructSize;
    }
}
