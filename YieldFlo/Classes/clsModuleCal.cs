using System;
using System.Text;

namespace YieldFlo.Classes
{
    /// <summary>
    /// Keeps the module's calibration the same as the app's, and holds the calibrated values
    /// the module works out with it. They are only compared with the app's own for now; the
    /// app records its own. Firmware without these messages, and CAN, leave it unused.
    /// The layouts are described in the firmware, YieldCal.h.
    /// </summary>
    public class clsModuleCal
    {
        private const int ModulePort = 28001;
        private const int NameBytes = 31;       // the module's limit, UTF-8

        // From the module, average of the last second where it applies
        public double FlowKgs { get; private set; }
        public double Moisture { get; private set; }
        public double TotalKg { get; private set; }
        public double RunKg { get; private set; }
        public int LongestBlockedMs { get; private set; }
        public int ShortestGapMs { get; private set; }     // -1 = none
        public bool NoSignal { get; private set; }
        /// <summary>A dropout began in the last second: 1 with the beam blocked, 2 clear, 3 both.</summary>
        public int DropoutBeam { get; private set; }

        /// <summary>The app's own flow over the same second.</summary>
        public double AppFlowKgs { get; private set; }
        /// <summary>The module uses the app's calibration.</summary>
        public bool IsSame { get; private set; }

        public bool IsConnected => Core.ModuleConnected && (DateTime.UtcNow - _lastStatus).TotalSeconds < 5;

        private DateTime _lastStatus = DateTime.MinValue;
        private DateTime _lastSend = DateTime.MinValue;
        private DateTime _lastName = DateTime.MinValue;
        private int _nameCropId = -1;
        private byte[] _name = new byte[0];
        private double _sum;
        private int _count;

        /// <summary>Called with each sensor reading, after the yield calculator has it.</summary>
        public void AddReading()
        {
            if (Core.Yield == null) return;
            _sum += Core.Yield.CurrentRatio > clsYieldCalculator.FlowStopRatio ? Core.Yield.CurrentKgPerSec() : 0;
            _count++;
        }

        /// <summary>The module's calibrated values, PGN 40005, once a second.</summary>
        public void Parse(byte[] data)
        {
            if (data.Length < 27 || data[2] != 'Y' || data[3] != 'F' || data[4] < 1) return;
            if (!Core.Tls.GoodCRC(data)) return;

            NoSignal         = (data[5] & 0x01) != 0;
            DropoutBeam      = (data[5] >> 5) & 0x03;
            FlowKgs          = BitConverter.ToUInt32(data, 6) / 1000000.0;
            Moisture         = BitConverter.ToUInt16(data, 10) / 100.0;
            TotalKg          = BitConverter.ToUInt32(data, 12) / 100.0;
            RunKg            = BitConverter.ToUInt32(data, 16) / 100.0;
            LongestBlockedMs = BitConverter.ToUInt16(data, 22);
            int gap          = BitConverter.ToUInt16(data, 24);
            ShortestGapMs    = gap == 65535 ? -1 : gap;
            _lastStatus      = DateTime.UtcNow;

            AppFlowKgs = _count > 0 ? _sum / _count : 0;
            _sum = 0;
            _count = 0;

            KeepSame(BitConverter.ToUInt16(data, 20));
        }

        // Sends the calibration when the module has another one, and now and then anyway:
        // the module takes that as the app being there, and keeps its own page from changing it.
        private void KeepSame(ushort check)
        {
            byte[] msg = Build();
            if (msg == null)
            {
                IsSame = false;
                if ((DateTime.UtcNow - _lastSend).TotalSeconds < 9.5) return;
                _lastSend = DateTime.UtcNow;
                Core.UDPmodule?.SendTo(Here(), Core.UDPmodule.ModuleIP, ModulePort);
                return;
            }

            IsSame = check == Crc16(msg, 5, msg.Length - 6);
            if ((DateTime.UtcNow - _lastSend).TotalSeconds < (IsSame ? 9.5 : 1.5)) return;
            _lastSend = DateTime.UtcNow;
            Core.UDPmodule?.SendTo(msg, Core.UDPmodule.ModuleIP, ModulePort);
        }

        /// <summary>PGN 40007: without a crop there is no calibration to send, only that the app is here.</summary>
        public static byte[] Here()
        {
            byte[] m = { 0x47, 0x9C, (byte)'Y', (byte)'F', 1, 0 };
            int sum = 0;
            for (int i = 0; i < m.Length - 1; i++) sum += m[i];
            m[m.Length - 1] = (byte)sum;
            return m;
        }

        /// <summary>The active calibration as PGN 40006. Null without an active crop.</summary>
        public byte[] Build()
        {
            var y = Core.Yield;
            byte[] name = CropName();
            if (y == null || name.Length == 0 || y.YieldFactor <= 0) return null;

            byte[] m = new byte[22 + name.Length];
            m[0] = 0x46;
            m[1] = 0x9C;
            m[2] = (byte)'Y';
            m[3] = (byte)'F';
            m[4] = 1;
            Put(m, 5, BitConverter.GetBytes((int)Math.Round(Math.Max(0, y.SensorBaseline) * 1000000)));
            Put(m, 9, BitConverter.GetBytes((uint)Math.Round(Core.ActiveMoistScale * 1000000)));
            Put(m, 13, BitConverter.GetBytes((uint)Math.Max(1, Math.Min(uint.MaxValue, Math.Round(y.YieldFactor * 100000)))));
            Put(m, 17, BitConverter.GetBytes((short)Math.Round(Core.ActiveMoistureOffset * 100)));
            m[19] = (byte)Math.Max(0, Math.Min(255, y.ProcessingDelaySec));
            m[20] = (byte)name.Length;
            Put(m, 21, name);
            int sum = 0;
            for (int i = 0; i < m.Length - 1; i++) sum += m[i];
            m[m.Length - 1] = (byte)sum;
            return m;
        }

        private static void Put(byte[] m, int at, byte[] value) => Array.Copy(value, 0, m, at, value.Length);

        // Read again now and then, because a crop can be renamed.
        private byte[] CropName()
        {
            int id = Core.ActiveCropId;
            if (id == _nameCropId && (DateTime.UtcNow - _lastName).TotalSeconds < 10) return _name;
            _nameCropId = id;
            _lastName = DateTime.UtcNow;

            string name = "";
            if (Core.Database != null && id > 0)
                foreach (var c in Core.Database.Crops.GetAll())
                    if (c.id == id) { name = c.name.Trim(); break; }

            while (Encoding.UTF8.GetByteCount(name) > NameBytes)
                name = name.Substring(0, name.Length - (char.IsLowSurrogate(name[name.Length - 1]) ? 2 : 1));
            return _name = Encoding.UTF8.GetBytes(name);
        }

        private static ushort Crc16(byte[] m, int start, int count)     // CCITT, starting at FFFF
        {
            int crc = 0xFFFF;
            for (int i = start; i < start + count; i++)
            {
                crc ^= m[i] << 8;
                for (int b = 0; b < 8; b++) crc = (crc & 0x8000) != 0 ? (crc << 1) ^ 0x1021 : crc << 1;
                crc &= 0xFFFF;
            }
            return (ushort)crc;
        }
    }
}
