namespace WireView2.Device
{
    public interface IWireViewDevice
    {
        bool Connected { get; }
        string DeviceName { get; }
        string HardwareRevision { get; }
        string FirmwareVersion { get; }
        string UniqueId { get; }
        /// <summary>Firmware build string (e.g. "TG-WV-PRO2-FW_20260225_1902"), or empty if unknown.</summary>
        string BuildString { get; }

        /// <summary>Vendor id (0xEF for Thermal Grizzly), 0 while unknown.</summary>
        byte VendorId { get; }
        /// <summary>Product id: 5 = WireView Pro II, 6 = Noctua Edition; 0 while unknown.</summary>
        byte ProductId { get; }
        WireViewEdition Edition { get; }

        void Connect();
        void Disconnect();
        event EventHandler<DeviceData>? DataUpdated;
        event EventHandler<bool>? ConnectionChanged;
    }

    public class DeviceData
    {
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public bool Connected { get; set; }
        public string HardwareRevision { get; set; } = "A0";
        public string FirmwareVersion { get; set; } = "0.0.0";

        public double[] PinVoltage { get; set; } = new double[6];
        public double[] PinCurrent { get; set; } = new double[6];

        public double OnboardTempInC { get; set; }
        public double OnboardTempOutC { get; set; }
        public double ExternalTemp1C { get; set; }
        public double ExternalTemp2C { get; set; }

        public int PsuCapabilityW { get; set; }

        public double SumCurrentA => PinCurrent.Sum();
        public double SumPowerW => PinVoltage.Zip(PinCurrent, (v, i) => v * i).Sum();

        public ushort FaultStatus { get; set; }
        public ushort FaultLog { get; set; }

        /// <summary>Live fan duty in percent; null when the device has no fan (the
        /// WireView II Phanteks Edition) or its duty cannot be read.</summary>
        public int? FanDuty { get; set; }

        /// <summary>Energy through the connector in joules, counted by wireviewd
        /// since it started (hwmon energy1_input). Null when the source has no
        /// energy counter.</summary>
        public double? EnergyJ { get; set; }
    }
}
