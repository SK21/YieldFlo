using System;
using System.Net;
using System.Net.Sockets;
using System.Windows.Forms;
using YieldFlo.Classes;

namespace YieldFlo.Communication
{
    /// <summary>
    /// Receives what AgIO and AgOpenWeb send to 127.255.255.255:15555, for the elevation in PGN 214.
    /// Bound to its own loopback address, as GPS_Out (127.103.104.105) and RateController
    /// (127.106.107.108) are, so it runs beside them and AgOpenGPS, which holds 127.0.0.1:15555.
    /// The same as RateController's clsGpsListener.
    /// </summary>
    public class clsGpsListener
    {
        private const string ListenAddress = "127.109.110.111";
        private const int ListenPort = 15555;
        private const int SIO_UDP_CONNRESET = -1744830452;

        private readonly Form _form;
        private readonly Action<byte[]> _received;
        private UdpClient _client;

        /// <summary>received is called on the form's thread.</summary>
        public clsGpsListener(Form form, Action<byte[]> received)
        {
            _form = form;
            _received = received;
        }

        public bool IsRunning => _client != null;

        /// <summary>A failure is only logged: everything but the elevation works without it.</summary>
        public void Start()
        {
            if (_client != null) return;
            try
            {
                var client = new UdpClient(new IPEndPoint(IPAddress.Parse(ListenAddress), ListenPort));
                client.Client.IOControl(SIO_UDP_CONNRESET, new byte[] { 0 }, null);
                _client = client;
                client.BeginReceive(Receive, client);
            }
            catch (Exception ex)
            {
                _client = null;
                Props.WriteErrorLog("clsGpsListener/Start: no elevation. " + ex.Message);
            }
        }

        public void Stop()
        {
            var client = _client;
            _client = null;
            client?.Close();
        }

        private void Receive(IAsyncResult ar)
        {
            var client = (UdpClient)ar.AsyncState;
            try
            {
                var from = new IPEndPoint(IPAddress.Any, 0);
                byte[] data = client.EndReceive(ar, ref from);
                if (client != _client) return;
                if (_form.IsHandleCreated && !_form.IsDisposed) _form.BeginInvoke(_received, data);
                client.BeginReceive(Receive, client);
            }
            catch (ObjectDisposedException) { }     // stopped
            catch (Exception ex)
            {
                if (client != _client) return;
                _client = null;
                client.Close();
                Props.WriteErrorLog("clsGpsListener/Receive: no more elevation. " + ex.Message);
            }
        }
    }
}
