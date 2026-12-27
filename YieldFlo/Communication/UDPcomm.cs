using System;
using System.Net;
using System.Net.Sockets;
using YieldFlo.Classes;
using YieldFlo.Forms;

namespace YieldFlo.Communication
{
    // YieldFlo UDP port assignments (different from RC to allow both apps to run simultaneously)
    //   AOG GPS:       recv 17777  send 15555   (same as RC — both apps share via SO_REUSEADDR)
    //   Module data:   recv 30100  send 30200   (unique to YieldFlo)

    public class UDPComm
    {
        private readonly frmMain mf;
        private byte[] buffer = new byte[1024];
        private string cConnectionName;
        private IPAddress cNetworkEP;
        private int cReceivePort;
        private int cSendFromPort;
        private int cSendToPort;
        private HandleDataDelegateObj HandleDataDelegate = null;
        private Socket recvSocket;
        private volatile bool Running = false;
        private Socket sendSocket;
        private string cModuleIP;

        public UDPComm(frmMain CallingForm, int ReceivePort, int SendToPort, int SendFromPort,
                       string ConnectionName, string DestinationEndPoint = "")
        {
            mf = CallingForm;
            cReceivePort = ReceivePort;
            cSendToPort = SendToPort;
            cSendFromPort = SendFromPort;
            cConnectionName = ConnectionName;
            SetEP(DestinationEndPoint);
        }

        private delegate void HandleDataDelegateObj(int port, byte[] msg);

        public bool IsRunning { get { return Running; } }

        public string NetworkEP
        {
            get { return cNetworkEP?.ToString() ?? ""; }
            set
            {
                if (IPAddress.TryParse(value, out _))
                {
                    string[] parts = value.Split('.');
                    cNetworkEP = IPAddress.Parse(parts[0] + "." + parts[1] + "." + parts[2] + ".255");
                }
            }
        }

        public void Send(byte[] byteData)
        {
            if (!Running || sendSocket == null || byteData == null || byteData.Length == 0) return;
            try
            {
                IPEndPoint endPt = new IPEndPoint(cNetworkEP, cSendToPort);
                sendSocket.BeginSendTo(byteData, 0, byteData.Length, SocketFlags.None,
                    endPt, new AsyncCallback(HandleSend), null);
            }
            catch (Exception ex)
            {
                Props.WriteErrorLog("UDPComm/Send " + ex.Message);
            }
        }

        /// <summary>To one address instead of the whole network.</summary>
        public void SendTo(byte[] byteData, string ip, int port)
        {
            if (!Running || sendSocket == null || !IPAddress.TryParse(ip, out IPAddress address)) return;
            try
            {
                sendSocket.BeginSendTo(byteData, 0, byteData.Length, SocketFlags.None,
                    new IPEndPoint(address, port), new AsyncCallback(HandleSend), null);
            }
            catch (Exception ex)
            {
                Props.WriteErrorLog("UDPComm/SendTo " + ex.Message);
            }
        }

        public void Start()
        {
            try
            {
                HandleDataDelegate = HandleData;

                recvSocket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                recvSocket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                recvSocket.Bind(new IPEndPoint(IPAddress.Any, cReceivePort));

                sendSocket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                sendSocket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                sendSocket.Bind(new IPEndPoint(IPAddress.Any, cSendFromPort));

                EndPoint client = new IPEndPoint(IPAddress.Any, 0);
                recvSocket.BeginReceiveFrom(buffer, 0, buffer.Length, SocketFlags.None,
                    ref client, new AsyncCallback(Receive), recvSocket);

                Running = true;
            }
            catch (Exception ex)
            {
                Props.WriteErrorLog("UDPComm/Start " + ex.Message);
            }
        }

        public void Stop()
        {
            if (!Running) return;
            Running = false;
            try { recvSocket?.Close(); } catch { }
            try { sendSocket?.Close(); } catch { }
            recvSocket = null;
            sendSocket = null;
        }

        // ── Packet dispatch ───────────────────────────────────────────────────
        private void HandleData(int port, byte[] data)
        {
            try
            {
                if (data.Length < 2 || Core.IsShuttingDown) return;

                int pgn = data[1] << 8 | data[0];

                switch (pgn)
                {
                    // ── AOG GPS packets (PGN 33152 = 0x8180) ─────────────────
                    case 33152:
                        if (Core.GPS.IsSerial) break;   // GPS comes from clsNmeaSerial
                        if (data.Length > 4)
                        {
                            switch (data[3])
                            {
                                case 100:   // Corrected position (lat/lon doubles; speed not present)
                                case 208:   // Dual GPS / TwoL (lat/lon/speed/elevation doubles)
                                    Core.GPS.ParseByteData(data, data[3]);
                                    Core.RaiseGpsUpdated();

                                    // Feed GPS update to data collector
                                    // moisture is supplied by the module (stored in Core later)
                                    Core.Collector?.OnGpsUpdate(Core.LastMoisture);
                                    break;

                                case 229:   // Section control — bytes 5-12 are 64 section bits
                                    if (data.Length >= 13)
                                    {
                                        bool any = false;
                                        for (int i = 5; i <= 12; i++)
                                            if (data[i] != 0) { any = true; break; }
                                        Core.GPS.SectionsActive = any;
                                    }
                                    break;

                                case 254:   // AutoSteer data — carries speed when not using TwoL
                                    // Bytes 5-6: speed * 10 (uint16, km/h)
                                    if (data.Length >= 7)
                                        Core.GPS.ParseSpeedPgn254(data);
                                    break;
                            }
                        }
                        break;

                    // ── YieldFlo module sensor data (PGN 40001) ───────────────
                    case 40001:
                        ParseModulePacket(data);
                        break;

                    // ── YieldFlo temperature packet (PGN 40002, 1 Hz) ─────────
                    case 40002:
                        ParseTempPacket(data);
                        break;

                    // ── YieldFlo identity packet (PGN 40003, 1 Hz) ────────────
                    case 40003:
                        ParseIdentityPacket(data);
                        break;

                    // ── YieldFlo calibrated values (PGN 40005, 1 Hz) ──────────
                    case 40005:
                        Core.ModuleCal.Parse(data);
                        break;
                }
            }
            catch (Exception ex)
            {
                Props.WriteErrorLog("UDPComm/HandleData " + ex.Message);
            }
        }

        private void ParseModulePacket(byte[] data)
        {
            // Module → PC packet (11 bytes):
            // [0-1]  PGN 40001 little-endian
            // [2]    status_flags  bit0=SensorOK, bit1=RPMPresent, bit2=MoistureOK,
            //                      bit3=CompFault (0 on firmware predating the bit)
            //                      bit4=work switch fitted, bit5=work switch on
            // [3-4]  sensor_ratio  uint16 LE  (ratio × 1000, 0–1000 = 0.0–100.0%)
            // [5-6]  moisture_raw  uint16 LE  (ADS1115 counts, AIN2 - AIN1)
            // [7-8]  module_rpm    uint16 LE
            // [9]    noise_count   uint8  (ISR-rejected edges per 200 ms window)
            // [10]   CRC8
            if (data.Length < 11) return;
            if (!Core.Tls.GoodCRC(data)) return;

            byte flags = data[2];
            ushort ratio = BitConverter.ToUInt16(data, 3);
            ushort moistureRaw = BitConverter.ToUInt16(data, 5);
            ushort rpm = BitConverter.ToUInt16(data, 7);
            byte noiseCount = data[9];

            bool s1Ok = (flags & 0x01) != 0;
            bool moistureOk = (flags & 0x04) != 0;
            bool compFault = (flags & 0x08) != 0;

            Core.LastCompFault = compFault;
            Core.WorkSwitchFitted = (flags & 0x10) != 0;
            Core.WorkSwitchOn = (flags & 0x20) != 0;
            Core.LastMoisture = moistureRaw * Core.ActiveMoistScale;
            Core.LastMoistureOk = moistureOk;
            Core.LastModuleRpm = rpm;
            Core.LastNoiseCount = noiseCount;
            Core.ModuleConnected = true;
            Core.LastModuleReceive = DateTime.UtcNow;

            Core.SetSensor(s1Ok, ratio / 1000.0);

            // One diagnostic row per module packet — 5 Hz, independent of whether a
            // job is recording, so a fault between jobs still leaves evidence.
            Core.DiagLog?.Log();
        }

        private void ParseTempPacket(byte[] data)
        {
            // Temperature packet (10 bytes; 9 before median_cycle_ms added, 8 before
            // gate_rejects, 7 before min_cycle_ms, 6 before paddle_hz — each field is
            // gated on both its flag bit and the packet length, so any firmware
            // vintage parses correctly):
            // [0-1]  PGN 40002 little-endian
            // [2]    flags  bit0=TempOK, bit1=PaddleHzPresent, bit2=MinCycleMsPresent,
            //               bit3=GateRejectsPresent, bit4=MedianCycleMsPresent
            // [3-4]  temp_raw  int16 LE  (raw ADS1115 AIN0 reading)
            // [5]    paddle_hz uint8  (paddles/s — only when bit1 set)
            // [6]    min_cycle_ms uint8  (shortest paddle cycle this window, ms — only when bit2 set)
            // [7]    gate_rejects uint8  (period-gate rejections this window — only when bit3 set)
            // [8]    median_cycle_ms uint8  (gate's period estimate, ms — only when bit4 set)
            // [last] CRC8 — always the final byte, over everything before it, so the
            //        packet can grow without either side changing how it is checked
            if (data.Length < 6) return;
            if (!Core.Tls.GoodCRC(data)) return;

            bool tempOk = (data[2] & 0x01) != 0;
            short tempRaw = BitConverter.ToInt16(data, 3);

            Core.LastTemperature = tempRaw * Core.ActiveTempScale;
            Core.LastTemperatureOk = tempOk;

            bool hzOk = (data[2] & 0x02) != 0 && data.Length >= 7;
            Core.LastPaddleHz = hzOk ? data[5] : -1;

            bool minCycleOk = (data[2] & 0x04) != 0 && data.Length >= 8;
            Core.LastMinCycleMs = minCycleOk ? data[6] : -1;

            // -1 rather than a stale value when the module predates the field, so the
            // readout shows "not available" instead of a count frozen at whatever
            // arrived last.
            bool gateOk = (data[2] & 0x08) != 0 && data.Length >= 9;
            Core.LastGateRejects = gateOk ? data[7] : -1;

            // The third of the set: rejects counts what the gate caught, min_cycle_ms
            // what got through, and this the threshold both were judged against. 0 is
            // a value, not an absence — it means the gate was open.
            bool medianOk = (data[2] & 0x10) != 0 && data.Length >= 10;
            Core.LastMedianCycleMs = medianOk ? data[8] : -1;

            // Diagnostic: one line whenever the SHAPE of this packet changes, so a
            // missing readout can be settled from the log rather than inferred. It
            // separates the two candidates directly — len=9 flags=0x0F means the
            // module never sends the newest field (firmware not updated), len=10
            // flags=0x1F means it does and the fault is on this side. Logs once per
            // change, not per packet, so it costs nothing at 1 Hz.
            int shape = (data.Length << 8) | data[2];
            if (shape != _lastTempShape)
            {
                _lastTempShape = shape;
                Props.WriteErrorLog(
                    $"PGN40002 shape: len={data.Length} flags=0x{data[2]:X2} " +
                    $"paddleHz={Core.LastPaddleHz} minCycleMs={Core.LastMinCycleMs} " +
                    $"gateRejects={Core.LastGateRejects} medianCycleMs={Core.LastMedianCycleMs}");
            }
        }

        // Last seen (length, flags) of PGN 40002, so the diagnostic above logs on
        // change rather than every packet. -1 = nothing seen yet.
        private int _lastTempShape = -1;

        private void ParseIdentityPacket(byte[] data)
        {
            // Identity packet (13 bytes):
            // [0-1]   PGN 40003 little-endian
            // [2-3]   'Y' 'F'
            // [4]     format version, 1
            // [5]     module ID
            // [6-7]   InoID uint16 LE  (firmware date, DDMMY)
            // [8]     reset reason
            // [9]     bits 0-1 comm mode, bit 2 Main + Comp, bit 3 NPN, bit 4 ADS found
            // [10-11] running time uint16 LE, seconds, stops at 65535
            // [last]  CRC8
            if (data.Length < 13) return;
            if (data[2] != 'Y' || data[3] != 'F' || data[4] < 1) return;
            if (!Core.Tls.GoodCRC(data)) return;

            string firmware = FirmwareName(BitConverter.ToUInt16(data, 6));
            byte mode = data[9];
            int running = BitConverter.ToUInt16(data, 10);

            Core.ModuleFirmware = firmware;
            Core.LastModuleIdentity = DateTime.UtcNow;

            // Logged when first seen, when anything changes, and when the running time
            // drops: that is a restart, even one for the same reason as the last. In
            // Errors.log because Activity.log is cleared at every start.
            string identity = BitConverter.ToString(data, 5, 5);
            if (identity != _lastIdentity || running < _lastRunning)
            {
                string[] comm = { "WiFi", "CAN", "Ethernet", "comm mode 3" };
                string[] reset = { "unknown", "power-on", "reset pin", "software", "watchdog", "brownout", "crash", "other" };
                Props.WriteErrorLog(
                    $"Module {data[5]}: firmware {firmware}, {comm[mode & 0x03]}, " +
                    ((mode & 0x04) != 0 ? "Main + Comp, " : "Main only, ") +
                    ((mode & 0x08) != 0 ? "NPN, " : "PNP, ") +
                    ((mode & 0x10) != 0 ? "ADS found, " : "ADS not found, ") +
                    $"last reset: {(data[8] < reset.Length ? reset[data[8]] : "code " + data[8])}, running {running} s");
            }
            _lastIdentity = identity;
            _lastRunning = running;
        }

        private string _lastIdentity = "";
        private int _lastRunning;

        // InoID is the build date as DDMMY: 23126 = 2026-12-23
        private static string FirmwareName(int inoID)
        {
            int year = inoID % 10 + 2020;
            int month = inoID / 10 % 100;
            int day = inoID / 1000;
            if (month < 1 || month > 12 || day < 1 || day > 31) return inoID.ToString();
            return $"v{year}.{month:00}.{day:00}";
        }

        // ── Socket callbacks ──────────────────────────────────────────────────
        private void HandleSend(IAsyncResult asyncResult)
        {
            try { sendSocket?.EndSend(asyncResult); }
            catch (Exception ex) { Props.WriteErrorLog("UDPComm/HandleSend " + ex.Message); }
        }

        public string ModuleIP
        {
            get
            {
                if (Core.ModuleConnected)
                {
                    return cModuleIP;
                }
                else
                {
                    return "";
                }
            }
        }

        private void Receive(IAsyncResult asyncResult)
        {
            if (!Running) return;
            try
            {
                EndPoint epSender = new IPEndPoint(IPAddress.Any, 0);
                int msgLen = recvSocket.EndReceiveFrom(asyncResult, ref epSender);
                byte[] localMsg = null;
                int port = 0;
                if (msgLen > 0)
                {
                    localMsg = new byte[msgLen];
                    Array.Copy(buffer, localMsg, msgLen);
                    port = ((IPEndPoint)epSender).Port;
                    cModuleIP = ((IPEndPoint)epSender).Address.ToString();
                }

                // Re-arm listener
                try
                {
                    if (Running && recvSocket != null)
                    {
                        EndPoint nextSender = new IPEndPoint(IPAddress.Any, 0);
                        recvSocket.BeginReceiveFrom(buffer, 0, buffer.Length, SocketFlags.None,
                            ref nextSender, new AsyncCallback(Receive), recvSocket);
                    }
                }
                catch (ObjectDisposedException) { }

                // Marshal to UI thread
                if (Running && !Core.IsShuttingDown && msgLen > 0 && HandleDataDelegate != null
                    && mf != null && mf.IsHandleCreated && !mf.IsDisposed)
                {
                    try { mf.BeginInvoke(HandleDataDelegate, new object[] { port, localMsg }); }
                    catch (InvalidOperationException) { }
                }
            }
            catch (ObjectDisposedException) { }
            catch (Exception ex) { Props.WriteErrorLog("UDPComm/Receive " + ex.Message); }
        }

        private void SetEP(string dest)
        {
            if (IPAddress.TryParse(dest, out _))
                NetworkEP = dest;
            else
                cNetworkEP = IPAddress.Broadcast;  // 255.255.255.255 fallback
        }
    }
}
