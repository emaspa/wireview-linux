using System;
using System.Globalization;

namespace WireView2.Device
{
    /// <summary>Which WireView product a device is. The Noctua Edition (product 6)
    /// speaks the same protocol, sensor frame and config as the Pro II (product 5);
    /// only the product id and the display name differ. The WireView II (7) and its
    /// Phanteks Edition (8) speak the same commands with a sensor frame and config of
    /// their own, and have no screen (upstream 1.0.8's WireView2Device).</summary>
    public enum WireViewEdition
    {
        Unknown,
        Pro2,
        Pro2Noctua,
        WireView2,
        WireView2Phanteks,
    }

    /// <summary>Edition identification from the device's vendor/product ids, as
    /// reported by CMD_READ_VENDOR_DATA, wireviewd's GET_DEVICE_INFO or a LAN
    /// publisher's <c>hwRev</c> ("EF05", "EF06").</summary>
    public static class WireViewEditions
    {
        public const byte ThermalGrizzlyVendorId = 0xEF;
        public const byte Pro2ProductId = 0x05;
        public const byte Pro2NoctuaProductId = 0x06;
        public const byte WireView2ProductId = 0x07;
        public const byte WireView2PhanteksProductId = 0x08;

        public const string Pro2Name = "WireView Pro II";
        public const string Pro2NoctuaName = "WireView Pro II Noctua Edition";
        public const string WireView2Name = "WireView II";
        public const string WireView2PhanteksName = "WireView II Phanteks Edition";

        /// <summary>Welcome string of the Pro II family (products 5 and 6).</summary>
        public const string Pro2WelcomeMessage = "Thermal Grizzly WireView Pro II";
        /// <summary>Welcome string of the WireView II family (products 7 and 8).</summary>
        public const string WireView2WelcomeMessage = "Thermal Grizzly WireView II";

        public static WireViewEdition FromIds(byte vendorId, byte productId)
        {
            if (vendorId != ThermalGrizzlyVendorId) return WireViewEdition.Unknown;
            return productId switch
            {
                Pro2ProductId => WireViewEdition.Pro2,
                Pro2NoctuaProductId => WireViewEdition.Pro2Noctua,
                WireView2ProductId => WireViewEdition.WireView2,
                WireView2PhanteksProductId => WireViewEdition.WireView2Phanteks,
                _ => WireViewEdition.Unknown,
            };
        }

        /// <summary>The edition's name, as Thermal Grizzly's client shows it. An
        /// unknown edition reads as the Pro II, as it always has.</summary>
        public static string DisplayName(WireViewEdition edition) => edition switch
        {
            WireViewEdition.Pro2Noctua => Pro2NoctuaName,
            WireViewEdition.WireView2 => WireView2Name,
            WireViewEdition.WireView2Phanteks => WireView2PhanteksName,
            _ => Pro2Name,
        };

        /// <summary>True for the WireView II and its Phanteks Edition: their own
        /// sensor frame and config, no screen, no fan settings, no device log.</summary>
        public static bool IsWireView2Family(WireViewEdition edition) =>
            edition is WireViewEdition.WireView2 or WireViewEdition.WireView2Phanteks;

        /// <summary>False for the WireView II Phanteks Edition, which is passively
        /// cooled: no fan duty is shown for it anywhere. The plain WireView II
        /// keeps the duty it reports.</summary>
        public static bool HasFan(WireViewEdition edition) => edition != WireViewEdition.WireView2Phanteks;

        /// <summary>The welcome string a device of this edition answers RTS with.</summary>
        public static string WelcomeMessageOf(WireViewEdition edition) =>
            IsWireView2Family(edition) ? WireView2WelcomeMessage : Pro2WelcomeMessage;

        /// <summary>True for the products this app speaks: 5 to 8.</summary>
        public static bool IsSupported(byte vendorId, byte productId) =>
            FromIds(vendorId, productId) != WireViewEdition.Unknown;

        /// <summary>Upstream's <c>{Vendor:X2}{Product:X2}</c> hardware revision.</summary>
        public static string FormatHardwareRevision(byte vendorId, byte productId) =>
            $"{vendorId:X2}{productId:X2}";

        /// <summary>Parses a four-hex-digit hardware revision ("EF06").</summary>
        public static bool TryParseHardwareRevision(string? hardwareRevision, out byte vendorId, out byte productId)
        {
            vendorId = 0;
            productId = 0;
            if (hardwareRevision == null || hardwareRevision.Length != 4)
                return false;
            return byte.TryParse(hardwareRevision.AsSpan(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out vendorId)
                && byte.TryParse(hardwareRevision.AsSpan(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out productId);
        }

        /// <summary>Edition from a display name, for publishers that send no usable
        /// hardware revision (wireviewd 1.6.0 and older send an empty hwRev).</summary>
        public static WireViewEdition FromName(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return WireViewEdition.Unknown;
            if (name.Contains("Noctua", StringComparison.OrdinalIgnoreCase)) return WireViewEdition.Pro2Noctua;
            if (name.Contains("Phanteks", StringComparison.OrdinalIgnoreCase)) return WireViewEdition.WireView2Phanteks;
            if (name.Contains(Pro2Name, StringComparison.OrdinalIgnoreCase)) return WireViewEdition.Pro2;
            if (name.Contains(WireView2Name, StringComparison.OrdinalIgnoreCase)) return WireViewEdition.WireView2;
            return WireViewEdition.Unknown;
        }

        /// <summary>Vendor/product ids of a known edition, (0, 0) for Unknown.</summary>
        public static (byte VendorId, byte ProductId) IdsOf(WireViewEdition edition) => edition switch
        {
            WireViewEdition.Pro2 => (ThermalGrizzlyVendorId, Pro2ProductId),
            WireViewEdition.Pro2Noctua => (ThermalGrizzlyVendorId, Pro2NoctuaProductId),
            WireViewEdition.WireView2 => (ThermalGrizzlyVendorId, WireView2ProductId),
            WireViewEdition.WireView2Phanteks => (ThermalGrizzlyVendorId, WireView2PhanteksProductId),
            _ => ((byte)0, (byte)0),
        };
    }
}
