using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace ToolkitIT
{
    /// <summary>
    /// SNMP v1 tối giản (GET, community "public") để hỏi máy in trong mạng LAN: loại thiết bị + tên model.
    /// Máy in mạng hầu hết bật sẵn SNMP; dùng Host Resources MIB: hrDeviceType.1 = hrDevicePrinter, hrDeviceDescr.1 = model.
    /// </summary>
    static class Snmp
    {
        public const string HR_DEVICE_TYPE_1 = "1.3.6.1.2.1.25.3.2.1.2.1";
        public const string HR_DEVICE_DESCR_1 = "1.3.6.1.2.1.25.3.2.1.3.1";
        public const string HR_DEVICE_PRINTER = "1.3.6.1.2.1.25.3.1.5";
        public const string SYS_DESCR = "1.3.6.1.2.1.1.1.0";

        // ---------------- mã hóa BER ----------------

        static byte[] Noi(params byte[][] ds)
        {
            int n = 0;
            foreach (byte[] d in ds) n += d.Length;
            var kq = new byte[n];
            int i = 0;
            foreach (byte[] d in ds) { Buffer.BlockCopy(d, 0, kq, i, d.Length); i += d.Length; }
            return kq;
        }

        static byte[] Tlv(byte tag, byte[] v)
        {
            byte[] dai;
            if (v.Length < 128) dai = new[] { (byte)v.Length };
            else if (v.Length < 256) dai = new byte[] { 0x81, (byte)v.Length };
            else dai = new byte[] { 0x82, (byte)(v.Length >> 8), (byte)v.Length };
            return Noi(new[] { tag }, dai, v);
        }

        static byte[] SoNguyen(int v)
        {
            var b = new List<byte>();
            do { b.Insert(0, (byte)(v & 0xFF)); v >>= 8; }
            while (v != 0 && v != -1);
            if (v == 0 && (b[0] & 0x80) != 0) b.Insert(0, 0);
            if (v == -1 && (b[0] & 0x80) == 0) b.Insert(0, 0xFF);
            return b.ToArray();
        }

        static byte[] MaOid(string oid)
        {
            string[] p = oid.Split('.');
            var b = new List<byte> { (byte)(int.Parse(p[0]) * 40 + int.Parse(p[1])) };
            for (int i = 2; i < p.Length; i++)
            {
                long v = long.Parse(p[i]);
                var tam = new List<byte> { (byte)(v & 0x7F) };
                v >>= 7;
                while (v > 0) { tam.Insert(0, (byte)((v & 0x7F) | 0x80)); v >>= 7; }
                b.AddRange(tam);
            }
            return b.ToArray();
        }

        /// <summary>Gói GetRequest SNMP v1.</summary>
        public static byte[] GoiGet(int maYeuCau, string community, params string[] oid)
        {
            var vb = new List<byte[]>();
            foreach (string o in oid) vb.Add(Tlv(0x30, Noi(Tlv(0x06, MaOid(o)), new byte[] { 0x05, 0x00 })));
            byte[] pdu = Tlv(0xA0, Noi(Tlv(0x02, SoNguyen(maYeuCau)), Tlv(0x02, SoNguyen(0)), Tlv(0x02, SoNguyen(0)), Tlv(0x30, Noi(vb.ToArray()))));
            return Tlv(0x30, Noi(Tlv(0x02, SoNguyen(0)), Tlv(0x04, Encoding.ASCII.GetBytes(community)), pdu));
        }

        // ---------------- giải mã BER ----------------

        static bool DocTlv(byte[] b, ref int i, int het, out byte tag, out int dau, out int dai)
        {
            tag = 0; dau = 0; dai = 0;
            if (i + 2 > het) return false;
            tag = b[i++];
            int l = b[i++];
            if ((l & 0x80) != 0)
            {
                int soByte = l & 0x7F;
                if (soByte < 1 || soByte > 3 || i + soByte > het) return false;
                l = 0;
                for (int k = 0; k < soByte; k++) l = (l << 8) | b[i++];
            }
            if (i + l > het) return false;
            dau = i;
            dai = l;
            i += l;
            return true;
        }

        static long DocSo(byte[] b, int dau, int dai)
        {
            long v = dai > 0 && (b[dau] & 0x80) != 0 ? -1 : 0;
            for (int k = 0; k < dai; k++) v = (v << 8) | b[dau + k];
            return v;
        }

        static string DocOid(byte[] b, int dau, int dai)
        {
            if (dai == 0) return "";
            var sb = new StringBuilder();
            sb.Append(b[dau] / 40).Append('.').Append(b[dau] % 40);
            long v = 0;
            for (int k = 1; k < dai; k++)
            {
                v = (v << 7) | (uint)(b[dau + k] & 0x7F);
                if ((b[dau + k] & 0x80) == 0) { sb.Append('.').Append(v); v = 0; }
            }
            return sb.ToString();
        }

        /// <summary>Đọc gói GetResponse: trả về OID → giá trị (chữ / OID / số); null nếu gói sai hoặc máy báo lỗi.</summary>
        public static Dictionary<string, string> DocTraLoi(byte[] b, int n, out int maYeuCau)
        {
            maYeuCau = -1;
            int i = 0;
            byte tag;
            int dau, dai;
            if (!DocTlv(b, ref i, n, out tag, out dau, out dai) || tag != 0x30) return null;
            i = dau;
            int het = dau + dai;
            if (!DocTlv(b, ref i, het, out tag, out dau, out dai) || tag != 0x02) return null;        // version
            if (!DocTlv(b, ref i, het, out tag, out dau, out dai) || tag != 0x04) return null;        // community
            if (!DocTlv(b, ref i, het, out tag, out dau, out dai) || tag != 0xA2) return null;        // GetResponse
            i = dau;
            het = dau + dai;
            if (!DocTlv(b, ref i, het, out tag, out dau, out dai) || tag != 0x02) return null;
            maYeuCau = (int)DocSo(b, dau, dai);
            if (!DocTlv(b, ref i, het, out tag, out dau, out dai) || tag != 0x02) return null;
            if (DocSo(b, dau, dai) != 0) return null;                                                  // error-status
            if (!DocTlv(b, ref i, het, out tag, out dau, out dai) || tag != 0x02) return null;        // error-index
            if (!DocTlv(b, ref i, het, out tag, out dau, out dai) || tag != 0x30) return null;        // varbind list
            var kq = new Dictionary<string, string>();
            i = dau;
            het = dau + dai;
            while (i < het)
            {
                if (!DocTlv(b, ref i, het, out tag, out dau, out dai) || tag != 0x30) break;
                int j = dau, hetVb = dau + dai;
                byte t1, t2;
                int d1, l1, d2, l2;
                if (!DocTlv(b, ref j, hetVb, out t1, out d1, out l1) || t1 != 0x06) break;
                if (!DocTlv(b, ref j, hetVb, out t2, out d2, out l2)) break;
                string oid = DocOid(b, d1, l1), gt;
                if (t2 == 0x04) gt = DocChu(b, d2, l2);
                else if (t2 == 0x06) gt = DocOid(b, d2, l2);
                else if (t2 == 0x02 || t2 == 0x41 || t2 == 0x42 || t2 == 0x43) gt = DocSo(b, d2, l2).ToString();
                else gt = "";
                kq[oid] = gt;
            }
            return kq;
        }

        static string DocChu(byte[] b, int dau, int dai)
        {
            string s;
            try { s = new UTF8Encoding(false, true).GetString(b, dau, dai); }
            catch (Exception) { s = Encoding.GetEncoding(1252).GetString(b, dau, dai); }
            return s.Replace("\0", "").Trim();
        }

        // ---------------- quét mạng ----------------

        /// <summary>Các địa chỉ cần quét: lớp /24 của từng card mạng IPv4 đang chạy (tối đa 4 lớp).</summary>
        public static List<IPAddress> DiaChiLan(out string moTa)
        {
            var lop = new List<string>();
            var kq = new List<IPAddress>();
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                foreach (UnicastIPAddressInformation a in ni.GetIPProperties().UnicastAddresses)
                {
                    if (a.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                    byte[] b = a.Address.GetAddressBytes();
                    if (b[0] == 169 && b[1] == 254) continue;   // APIPA: không có DHCP
                    string goc = b[0] + "." + b[1] + "." + b[2] + ".";
                    if (lop.Contains(goc) || lop.Count >= 4) continue;
                    lop.Add(goc);
                    for (int i = 1; i < 255; i++) kq.Add(IPAddress.Parse(goc + i));
                }
            }
            moTa = lop.Count == 0 ? "không có mạng IPv4" : string.Join(", ", lop.ConvertAll(x => x + "x").ToArray());
            return kq;
        }

        /// <summary>Gửi GET tới mọi địa chỉ cùng lúc, chờ trả lời trong choMs; trả về IP → tên model của các MÁY IN.</summary>
        public static Dictionary<string, string> TimMayIn(IList<IPAddress> dich, int choMs)
        {
            var kq = new Dictionary<string, string>();
            using (var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
            {
                s.Bind(new IPEndPoint(IPAddress.Any, 0));
                try { s.IOControl(-1744830452, new byte[] { 0, 0, 0, 0 }, null); }   // SIO_UDP_CONNRESET: bỏ lỗi "port unreachable" của Windows
                catch (Exception) { }
                byte[] goi = GoiGet(0x5A17, "public", HR_DEVICE_TYPE_1, HR_DEVICE_DESCR_1);
                foreach (IPAddress ip in dich)
                {
                    try { s.SendTo(goi, new IPEndPoint(ip, 161)); }
                    catch (SocketException) { }
                }
                s.ReceiveTimeout = 250;
                var buf = new byte[8192];
                DateTime het = DateTime.Now.AddMilliseconds(choMs);
                while (DateTime.Now < het)
                {
                    EndPoint tu = new IPEndPoint(IPAddress.Any, 0);
                    int n;
                    try { n = s.ReceiveFrom(buf, ref tu); }
                    catch (SocketException) { continue; }
                    int ma;
                    Dictionary<string, string> tl = DocTraLoi(buf, n, out ma);
                    if (tl == null || ma != 0x5A17) continue;
                    string loai, ten;
                    if (!tl.TryGetValue(HR_DEVICE_TYPE_1, out loai) || loai != HR_DEVICE_PRINTER) continue;
                    tl.TryGetValue(HR_DEVICE_DESCR_1, out ten);
                    kq[((IPEndPoint)tu).Address.ToString()] = ten ?? "";
                }
            }
            return kq;
        }
    }
}
