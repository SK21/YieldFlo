using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO.Ports;
using System.Text;
using System.Windows.Forms;
using YieldFlo.Classes;

namespace YieldFlo.Communication
{
    /// <summary>
    /// GPS from a receiver's serial NMEA output, for machines without AgOpenGPS.
    ///
    /// Position comes from GGA, or from RMC when no GGA is sent. Speed and course come
    /// from VTG or RMC. Any talker is accepted (GP, GN and others) and the checksum is
    /// required. Sentences are handled on the main form's thread, as UDPComm does.
    /// </summary>
    public class clsNmeaSerial
    {
        private const int RetryMs = 3000;           // reopening a port that dropped out
        private const double SilentSec = 6.0;       // nothing readable this long: reopen
        private const double StaleSec = 2.0;        // GGA or speed older than this isn't used

        private readonly Control _form;
        private readonly object _lock = new object();
        private readonly StringBuilder _text = new StringBuilder();
        private readonly Queue<DateTime> _positions = new Queue<DateTime>();

        private SerialPort _port;
        private System.Timers.Timer _retry;
        private volatile bool _running;
        private string _portName = "";
        private int _baud;
        private bool _errorLogged;
        private DateTime _openedUtc;

        private DateTime _lastSentenceUtc;
        private DateTime _lastGgaUtc;
        private DateTime _lastSpeedUtc;
        private float _speed;
        private float? _course;

        public clsNmeaSerial(Control form) { _form = form; }

        /// <summary>A sentence with a good checksum in the last 4 s.</summary>
        public bool Receiving => (DateTime.UtcNow - _lastSentenceUtc).TotalSeconds < 4.0;

        /// <summary>Fix quality from the last GGA: 0 none, 1 GPS, 2 DGPS, 4 RTK, 5 float.</summary>
        public byte FixQuality { get; private set; }

        public bool HasSpeed => (DateTime.UtcNow - _lastSpeedUtc).TotalSeconds < StaleSec;

        /// <summary>Positions per second, over the last 3 s.</summary>
        public double UpdateRate
        {
            get
            {
                TrimPositions();
                return _positions.Count / 3.0;
            }
        }

        public void Start(string portName, int baud)
        {
            Stop();
            if (string.IsNullOrEmpty(portName)) return;

            _portName = portName;
            _baud = baud;
            _errorLogged = false;
            _running = true;
            OpenPort();

            _retry = new System.Timers.Timer(RetryMs) { AutoReset = true };
            _retry.Elapsed += (s, e) => CheckPort();
            _retry.Start();
        }

        public void Stop()
        {
            _running = false;
            _retry?.Dispose();
            _retry = null;
            lock (_lock) ClosePort();
            _lastSentenceUtc = _lastGgaUtc = _lastSpeedUtc = DateTime.MinValue;
            FixQuality = 0;
            _positions.Clear();
        }

        // An unplugged USB adapter can go on saying it is open, so silence counts too.
        private void CheckPort()
        {
            lock (_lock)
            {
                if (!_running) return;
                DateTime since = _lastSentenceUtc > _openedUtc ? _lastSentenceUtc : _openedUtc;
                if (_port != null && _port.IsOpen && (DateTime.UtcNow - since).TotalSeconds < SilentSec) return;
                ClosePort();
            }
            OpenPort();
        }

        private void OpenPort()
        {
            lock (_lock)
            {
                if (!_running || _port != null) return;
                try
                {
                    _text.Clear();
                    _port = new SerialPort(_portName, _baud, Parity.None, 8, StopBits.One);
                    _port.DataReceived += OnDataReceived;
                    _port.Open();
                    // .NET throws from the stream's finalizer when a USB adapter is pulled
                    // out, which would end the app. ClosePort() disposes it instead.
                    GC.SuppressFinalize(_port.BaseStream);
                    _openedUtc = DateTime.UtcNow;
                    _errorLogged = false;
                }
                catch (Exception ex)
                {
                    // Once per outage, not every retry.
                    if (!_errorLogged) Props.WriteErrorLog("NmeaSerial/Open " + _portName + ": " + ex.Message);
                    _errorLogged = true;
                    ClosePort();
                }
            }
        }

        private void ClosePort()
        {
            if (_port == null) return;
            _port.DataReceived -= OnDataReceived;
            try { _port.Dispose(); } catch { }
            _port = null;
        }

        private void OnDataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                string received = ((SerialPort)sender).ReadExisting();
                lock (_text)
                {
                    _text.Append(received);
                    string all = _text.ToString();
                    int end;
                    while ((end = all.IndexOf('\n')) >= 0)
                    {
                        string line = all.Substring(0, end);
                        all = all.Substring(end + 1);
                        if (_running && _form.IsHandleCreated)
                            _form.BeginInvoke(new Action<string>(ProcessLine), line);
                    }
                    // The wrong baud rate gives text with no line ends. Don't collect it.
                    _text.Clear();
                    if (all.Length < 512) _text.Append(all);
                }
            }
            catch { }   // the port went away; CheckPort() reopens it
        }

        /// <summary>Handles one sentence. Called on the main form's thread.</summary>
        public void ProcessLine(string line)
        {
            if (Core.IsShuttingDown || !Core.GPS.IsSerial) return;
            string[] f = Fields(line);
            if (f == null) return;

            DateTime now = DateTime.UtcNow;
            _lastSentenceUtc = now;

            switch (f[0].Substring(f[0].Length - 3))
            {
                case "GGA":
                    // time, lat, N/S, lon, E/W, quality, satellites, HDOP, altitude
                    if (f.Length < 10) return;
                    _lastGgaUtc = now;
                    byte.TryParse(f[6], out byte quality);
                    FixQuality = quality;
                    if (quality == 0) return;
                    if (Position(f, 2, out double lat, out double lon))
                    {
                        TryNumber(f[9], out double altitude);
                        NewPosition(now, lat, lon, (float)altitude, quality);
                    }
                    break;

                case "VTG":
                    // course, T, course, M, knots, N, km/h, K
                    if (f.Length < 8) return;
                    if (TryNumber(f[7], out double kmh)) SetSpeed(now, kmh, f[1]);
                    else if (TryNumber(f[5], out double knots)) SetSpeed(now, knots * 1.852, f[1]);
                    break;

                case "RMC":
                    // time, status, lat, N/S, lon, E/W, knots, course
                    if (f.Length < 9 || f[2] != "A") return;
                    if (TryNumber(f[7], out double rmcKnots)) SetSpeed(now, rmcKnots * 1.852, f[8]);
                    if ((now - _lastGgaUtc).TotalSeconds < StaleSec) return;
                    if (Position(f, 3, out double rmcLat, out double rmcLon))
                    {
                        FixQuality = 1;     // valid, but RMC doesn't say how good
                        NewPosition(now, rmcLat, rmcLon, 0, 1);
                    }
                    break;
            }
        }

        private void SetSpeed(DateTime now, double kmh, string course)
        {
            _speed = (float)kmh;
            _course = TryNumber(course, out double c) ? (float)c : (float?)null;    // empty when stopped
            _lastSpeedUtc = now;
        }

        private void NewPosition(DateTime now, double lat, double lon, float altitude, byte quality)
        {
            _positions.Enqueue(now);
            TrimPositions();

            bool speedOk = HasSpeed;
            Core.GPS.SetFromNmea(lat, lon, altitude, quality, speedOk ? _speed : 0, speedOk ? _course : null);
            Core.RaiseGpsUpdated();
            Core.Collector?.OnGpsUpdate(Core.LastMoisture);
        }

        private void TrimPositions()
        {
            DateTime oldest = DateTime.UtcNow.AddSeconds(-3);
            while (_positions.Count > 0 && _positions.Peek() < oldest) _positions.Dequeue();
        }

        // "$GNGGA,...*5C" to its fields, or null if it isn't a sound sentence.
        private static string[] Fields(string line)
        {
            int start = line.LastIndexOf('$');
            int star = line.LastIndexOf('*');
            if (start < 0 || star < start || star + 3 > line.Length) return null;

            byte sum = 0;
            for (int i = start + 1; i < star; i++) sum ^= (byte)line[i];
            if (!byte.TryParse(line.Substring(star + 1, 2), NumberStyles.HexNumber,
                               CultureInfo.InvariantCulture, out byte sent) || sent != sum) return null;

            string[] f = line.Substring(start + 1, star - start - 1).Split(',');
            return f[0].Length >= 5 ? f : null;
        }

        // Latitude, N/S, longitude, E/W starting at field i, as ddmm.mmmm and dddmm.mmmm.
        private static bool Position(string[] f, int i, out double lat, out double lon)
        {
            lon = 0;
            if (!Degrees(f[i], out lat) || !Degrees(f[i + 2], out lon)) return false;
            if (f[i + 1] == "S") lat = -lat;
            if (f[i + 3] == "W") lon = -lon;
            return Math.Abs(lat) <= 90 && Math.Abs(lon) <= 180;
        }

        private static bool Degrees(string text, out double degrees)
        {
            degrees = 0;
            if (!TryNumber(text, out double v)) return false;
            double whole = Math.Floor(v / 100);
            degrees = whole + (v - whole * 100) / 60;
            return true;
        }

        private static bool TryNumber(string text, out double value) =>
            double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }
}
