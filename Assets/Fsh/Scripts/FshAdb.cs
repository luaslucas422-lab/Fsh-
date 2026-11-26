// Fsh - minimal ADB-over-TCP client so the app can talk to the Quest's own adbd (127.0.0.1:5555)
// and run "setprop debug.oculus.*" like a PC would. Needs wireless/TCP debugging enabled once
// from a PC with:  adb tcpip 5555   (must be redone after every headset reboot).
using System;
using System.IO;
using System.Net.Sockets;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Fsh
{
    public class FshAdb : IDisposable
    {
        const uint CNXN = 0x4e584e43, AUTH = 0x48545541, OPEN = 0x4e45504f,
                   OKAY = 0x59414b4f, CLSE = 0x45534c43, WRTE = 0x45545257;

        TcpClient _tcp;
        NetworkStream _s;
        RSACryptoServiceProvider _rsa;
        uint _localId = 1;

        public bool Connected { get; private set; }
        public string LastError { get; private set; } = "";

        string KeyPath => Path.Combine(Application.persistentDataPath, "fsh_adbkey.xml");

        void LoadKey()
        {
            _rsa = new RSACryptoServiceProvider(2048);
            if (File.Exists(KeyPath)) _rsa.FromXmlString(File.ReadAllText(KeyPath));
            else File.WriteAllText(KeyPath, _rsa.ToXmlString(true));
        }

        /// Connects and authenticates. First time: the headset shows "Allow USB debugging?" — tick Always allow.
        public bool Connect(string host = "127.0.0.1", int port = 5555, int timeoutMs = 4000)
        {
            try
            {
                LoadKey();
                _tcp = new TcpClient();
                if (!_tcp.ConnectAsync(host, port).Wait(timeoutMs)) throw new Exception("Wireless debugging is off (run 'adb tcpip 5555' from a PC)");
                _tcp.ReceiveTimeout = 30000;
                _s = _tcp.GetStream();
                Send(CNXN, 0x01000000, 256 * 1024, Encoding.ASCII.GetBytes("host::fsh\0"));

                bool sentKey = false, sentSig = false;
                while (true)
                {
                    var m = Read();
                    if (m.cmd == CNXN) { Connected = true; return true; }
                    if (m.cmd != AUTH) continue;
                    if (!sentSig)
                    {
                        byte[] sig = _rsa.SignHash(m.data, CryptoConfig.MapNameToOID("SHA1"));
                        Send(AUTH, 2, 0, sig); sentSig = true;
                    }
                    else if (!sentKey)
                    {
                        // Key not trusted yet -> send public key, user must accept on headset.
                        Send(AUTH, 3, 0, Encoding.ASCII.GetBytes(AndroidPubKey() + " fsh@quest3\0"));
                        sentKey = true;
                    }
                }
            }
            catch (Exception e) { LastError = e.Message; Connected = false; return false; }
        }

        public string Shell(string command)
        {
            if (!Connected) return "";
            uint me = _localId++;
            Send(OPEN, me, 0, Encoding.UTF8.GetBytes("shell:" + command + "\0"));
            var sb = new StringBuilder();
            uint remote = 0;
            while (true)
            {
                var m = Read();
                if (m.cmd == OKAY) remote = m.a0;
                else if (m.cmd == WRTE) { sb.Append(Encoding.UTF8.GetString(m.data)); Send(OKAY, me, m.a0, null); }
                else if (m.cmd == CLSE) { Send(CLSE, me, remote, null); break; }
            }
            return sb.ToString().Trim();
        }

        // ---- wire format ----
        void Send(uint cmd, uint a0, uint a1, byte[] data)
        {
            data ??= Array.Empty<byte>();
            uint sum = 0; foreach (var b in data) sum += b;
            var h = new byte[24];
            BitConverter.GetBytes(cmd).CopyTo(h, 0);
            BitConverter.GetBytes(a0).CopyTo(h, 4);
            BitConverter.GetBytes(a1).CopyTo(h, 8);
            BitConverter.GetBytes((uint)data.Length).CopyTo(h, 12);
            BitConverter.GetBytes(sum).CopyTo(h, 16);
            BitConverter.GetBytes(cmd ^ 0xffffffff).CopyTo(h, 20);
            _s.Write(h, 0, 24);
            if (data.Length > 0) _s.Write(data, 0, data.Length);
        }

        (uint cmd, uint a0, uint a1, byte[] data) Read()
        {
            var h = ReadN(24);
            uint len = BitConverter.ToUInt32(h, 12);
            return (BitConverter.ToUInt32(h, 0), BitConverter.ToUInt32(h, 4), BitConverter.ToUInt32(h, 8), ReadN((int)len));
        }

        byte[] ReadN(int n)
        {
            var buf = new byte[n]; int got = 0;
            while (got < n) { int r = _s.Read(buf, got, n - got); if (r <= 0) throw new Exception("ADB connection closed"); got += r; }
            return buf;
        }

        // Android's mincrypt RSAPublicKey struct, base64 encoded.
        string AndroidPubKey()
        {
            var p = _rsa.ExportParameters(false);
            const int words = 64;
            var le = new byte[p.Modulus.Length + 1];
            for (int i = 0; i < p.Modulus.Length; i++) le[i] = p.Modulus[p.Modulus.Length - 1 - i];
            var n = new BigInteger(le);
            var rr = BigInteger.ModPow(2, 4096, n);

            uint n0 = BitConverter.ToUInt32(le, 0), x = n0;
            for (int i = 0; i < 5; i++) x = unchecked(x * (2 - n0 * x));
            uint n0inv = unchecked(0u - x);

            using var ms = new MemoryStream();
            using var w = new BinaryWriter(ms);
            w.Write((uint)words); w.Write(n0inv);
            WriteWords(w, n, words); WriteWords(w, rr, words);
            int e = 0; foreach (var b in p.Exponent) e = (e << 8) | b;
            w.Write(e);
            return Convert.ToBase64String(ms.ToArray());
        }

        static void WriteWords(BinaryWriter w, BigInteger v, int words)
        {
            var b = v.ToByteArray(); var outB = new byte[words * 4];
            Array.Copy(b, outB, Math.Min(b.Length, outB.Length));
            w.Write(outB);
        }

        public void Dispose() { try { _tcp?.Close(); } catch { } Connected = false; }
    }
}
