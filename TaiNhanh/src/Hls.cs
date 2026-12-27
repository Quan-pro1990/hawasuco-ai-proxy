using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace TaiNhanh
{
    /// <summary>Đọc danh sách phát HLS (RFC 8216).</summary>
    class DanhSachPhat
    {
        public class Phan
        {
            public string Url, UrlKhoa;
            public long Tu = -1, Den = -1;
            public byte[] Iv;
        }
        public class LuaChon { public string Url; public long BangThong; public bool TiengRieng; }

        public readonly List<LuaChon> CacBan = new List<LuaChon>();
        public readonly List<Phan> CacPhan = new List<Phan>();
        public bool KetThuc, Fmp4;

        public static DanhSachPhat Doc(string noiDung, Uri goc)
        {
            if (!noiDung.TrimStart('\uFEFF', ' ', '\r', '\n').StartsWith("#EXTM3U")) throw new LoiHan("Link video không phải danh sách phát HLS hợp lệ");
            var kq = new DanhSachPhat();
            var tiengRieng = new HashSet<string>();
            string khoa = null, banKe = null;
            byte[] iv = null;
            long so = 0, tu = -1, dai = -1, cuoiTruoc = 0;
            foreach (string dong in noiDung.Split('\n').Select(x => x.Trim()).Where(x => x != ""))
            {
                if (dong.StartsWith("#EXT-X-MEDIA:"))
                {
                    if (ThuocTinh(dong, "TYPE") == "AUDIO" && ThuocTinh(dong, "URI") != null) tiengRieng.Add(ThuocTinh(dong, "GROUP-ID") ?? "");
                }
                else if (dong.StartsWith("#EXT-X-STREAM-INF:")) banKe = dong;
                else if (dong.StartsWith("#EXT-X-MEDIA-SEQUENCE:")) long.TryParse(dong.Substring(22), out so);
                else if (dong.StartsWith("#EXT-X-ENDLIST")) kq.KetThuc = true;
                else if (dong.StartsWith("#EXT-X-KEY:"))
                {
                    string kieu = ThuocTinh(dong, "METHOD"), dinhDang = ThuocTinh(dong, "KEYFORMAT") ?? "identity";
                    khoa = null; iv = null;
                    if (kieu == "NONE") continue;
                    string uri = ThuocTinh(dong, "URI");
                    if (kieu != "AES-128" || dinhDang != "identity" || uri == null) throw new LoiHan("Video được bảo vệ bản quyền (DRM), không tải được");
                    khoa = new Uri(goc, uri).AbsoluteUri;
                    string v = ThuocTinh(dong, "IV");
                    if (v != null)
                    {
                        v = v.Substring(2).PadLeft(32, '0');
                        iv = Enumerable.Range(0, 16).Select(i => Convert.ToByte(v.Substring(i * 2, 2), 16)).ToArray();
                    }
                }
                else if (dong.StartsWith("#EXT-X-BYTERANGE:"))
                {
                    string[] p = dong.Substring(17).Split('@');
                    dai = long.Parse(p[0], CultureInfo.InvariantCulture);
                    tu = p.Length > 1 ? long.Parse(p[1], CultureInfo.InvariantCulture) : cuoiTruoc;
                }
                else if (dong.StartsWith("#EXT-X-MAP:"))
                {
                    kq.Fmp4 = true;
                    var map = new Phan { Url = new Uri(goc, ThuocTinh(dong, "URI") ?? "").AbsoluteUri, UrlKhoa = khoa, Iv = iv };
                    string br = ThuocTinh(dong, "BYTERANGE");
                    if (br != null)
                    {
                        string[] p = br.Split('@');
                        map.Tu = p.Length > 1 ? long.Parse(p[1], CultureInfo.InvariantCulture) : 0;
                        map.Den = map.Tu + long.Parse(p[0], CultureInfo.InvariantCulture) - 1;
                    }
                    kq.CacPhan.Add(map);
                }
                else if (!dong.StartsWith("#"))
                {
                    string url = new Uri(goc, dong).AbsoluteUri;
                    if (banKe != null)
                    {
                        long bt; long.TryParse(ThuocTinh(banKe, "BANDWIDTH"), out bt);
                        kq.CacBan.Add(new LuaChon { Url = url, BangThong = bt, TiengRieng = tiengRieng.Contains(ThuocTinh(banKe, "AUDIO") ?? "\0") });
                        banKe = null;
                        continue;
                    }
                    var ph = new Phan { Url = url, UrlKhoa = khoa };
                    if (khoa != null) ph.Iv = iv ?? Enumerable.Range(0, 16).Select(i => i < 8 ? (byte)0 : (byte)(so >> (8 * (15 - i)))).ToArray();
                    if (dai > 0) { ph.Tu = tu; ph.Den = tu + dai - 1; cuoiTruoc = ph.Den + 1; dai = -1; }
                    kq.CacPhan.Add(ph);
                    so++;
                }
            }
            return kq;
        }

        static string ThuocTinh(string dong, string ten)
        {
            Match m = Regex.Match(dong, "[:,]\\s*" + Regex.Escape(ten) + "=(?:\"([^\"]*)\"|([^,]*))");
            return !m.Success ? null : m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
        }
    }

    public partial class TrinhTai
    {
        const int PhanToiDa = 256 * 1024 * 1024;
        readonly Dictionary<string, byte[]> khoaAes = new Dictionary<string, byte[]>();

        void ChayHls()
        {
            DanhSachPhat ds = DocHls(muc.Url);
            if (ds.CacBan.Count > 0)
            {
                // Bản nét nhất có sẵn tiếng. Ghép tiếng nằm ở luồng riêng cần bộ trộn (ffmpeg) nên không nhận.
                var ban = ds.CacBan.Where(x => !x.TiengRieng).OrderByDescending(x => x.BangThong).FirstOrDefault();
                if (ban == null) throw new LoiHan("Video này tách riêng hình và tiếng, chưa hỗ trợ");
                ds = DocHls(ban.Url);
            }
            if (ds.CacPhan.Count == 0) throw new LoiHan("Danh sách phát không có nội dung");
            if (!ds.KetThuc) throw new LoiHan("Đây là buổi phát trực tiếp, chưa hỗ trợ tải");

            bool tiep = muc.TepTam != null && File.Exists(muc.TepTam) && muc.TongPhan == ds.CacPhan.Count && muc.Doan.Count == 1;
            if (!tiep) ChuanBiHls(ds);
            DoanTai d = muc.Doan[0];
            lock (muc.Khoa) d.DangDung = true;

            using (var fs = new FileStream(muc.TepTam, FileMode.Open, FileAccess.Write, FileShare.Read))
            {
                fs.SetLength(d.ViTri); // bỏ phần ghi dở của lần trước
                fs.Position = d.ViTri;
                var hang = new Queue<Task<byte[]>>();
                int ke = muc.PhanXong;
                try
                {
                    while (muc.PhanXong < ds.CacPhan.Count)
                    {
                        while (hang.Count < Math.Min(caiDat.SoKetNoi, 8) && ke < ds.CacPhan.Count)
                        {
                            DanhSachPhat.Phan p = ds.CacPhan[ke++];
                            hang.Enqueue(Task.Factory.StartNew(() => TaiPhan(p), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default));
                        }
                        byte[] b = hang.Peek().GetAwaiter().GetResult();
                        hang.Dequeue();
                        fs.Write(b, 0, b.Length);
                        fs.Flush();
                        lock (muc.Khoa) { d.ViTri += b.Length; muc.PhanXong++; }
                    }
                }
                catch
                {
                    bool tamDung = dung;
                    Dung(); // các phần đang tải trước không còn cần
                    foreach (Task<byte[]> t in hang) try { t.Wait(); } catch (AggregateException) { }
                    dung = tamDung;
                    throw;
                }
                finally { lock (muc.Khoa) d.DangDung = false; }
            }
            HoanTat();
        }

        DanhSachPhat DocHls(string url)
        {
            Uri cuoi;
            byte[] b = TaiNho(url, -1, -1, 16 * 1024 * 1024, out cuoi);
            return DanhSachPhat.Doc(Encoding.UTF8.GetString(b), cuoi);
        }

        void ChuanBiHls(DanhSachPhat ds)
        {
            BoTam();
            string ten = TenTepTai.LamSach(muc.TenTep);
            if (Regex.IsMatch(ten, @"\.(m3u8?|ts|mp4)$", RegexOptions.IgnoreCase)) ten = Path.GetFileNameWithoutExtension(ten);
            ten = (ten == "" ? "video" : ten) + (ds.Fmp4 ? ".mp4" : ".ts");
            if (!muc.ThuMucCoDinh) muc.ThuMuc = caiDat.ThuMucCho(ten);
            Directory.CreateDirectory(muc.ThuMuc);
            lock (muc.Khoa)
            {
                muc.TenTep = TenTepTai.KhongTrung(muc.ThuMuc, ten, daGiuTen);
                muc.TenCoDinh = true;
                muc.TepTam = Path.Combine(muc.ThuMuc, muc.TenTep + "." + muc.Id + ".tainhanh");
                muc.TongPhan = ds.CacPhan.Count;
                muc.PhanXong = 0;
                muc.TongCong = -1;
                muc.Doan = new List<DoanTai> { new DoanTai { Cuoi = DoanTai.KhongRo } };
            }
            File.WriteAllBytes(muc.TepTam, new byte[0]);
        }

        byte[] TaiPhan(DanhSachPhat.Phan p)
        {
            Uri u;
            byte[] b = TaiNho(p.Url, p.Tu, p.Den, PhanToiDa, out u);
            if (p.UrlKhoa == null) return b;
            byte[] k;
            lock (khoaAes)
            {
                if (!khoaAes.TryGetValue(p.UrlKhoa, out k))
                {
                    k = TaiNho(p.UrlKhoa, -1, -1, 4096, out u);
                    if (k.Length != 16) throw new LoiHan("Không lấy được khoá giải mã video (cần đăng nhập?)");
                    khoaAes[p.UrlKhoa] = k;
                }
            }
            using (var aes = new AesCryptoServiceProvider { Key = k, IV = p.Iv ?? new byte[16], Mode = CipherMode.CBC, Padding = PaddingMode.PKCS7 })
            using (ICryptoTransform t = aes.CreateDecryptor())
                return t.TransformFinalBlock(b, 0, b.Length);
        }

        /// <summary>Tải trọn một tài nguyên nhỏ vào bộ nhớ, có thử lại.</summary>
        byte[] TaiNho(string url, long tu, long den, int toiDa, out Uri urlCuoi)
        {
            for (int lan = 1; ; lan++)
            {
                HttpWebResponse r = null;
                try
                {
                    r = Mo(url, tu, den, false);
                    urlCuoi = r.ResponseUri;
                    if (tu >= 0 && r.StatusCode != HttpStatusCode.PartialContent) throw new LoiHan("Máy chủ không hỗ trợ tải theo đoạn");
                    var ms = new MemoryStream();
                    byte[] b = new byte[KhoiDoc];
                    Stream s = r.GetResponseStream();
                    int n;
                    while ((n = s.Read(b, 0, HanTocDo.KhoiDoc(b.Length))) > 0)
                    {
                        if (dung) throw new OperationCanceledException();
                        if (ms.Length + n > toiDa) throw new LoiHan("Một phần của video lớn bất thường");
                        ms.Write(b, 0, n);
                        HanTocDo.Dung(n);
                    }
                    if (r.ContentLength >= 0 && ms.Length < r.ContentLength) throw new IOException("Kết nối bị ngắt giữa chừng");
                    return ms.ToArray();
                }
                catch (Exception ex)
                {
                    int ma = MaLoi(ex);
                    if (dung || ex is LoiHan || lan >= SoLanThu || (ma >= 400 && ma < 500 && ma != 408 && ma != 429)) throw;
                }
                finally { Dong(r); }
                Cho(lan);
            }
        }
    }
}
