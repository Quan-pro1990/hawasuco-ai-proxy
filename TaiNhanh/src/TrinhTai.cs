using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;

namespace TaiNhanh
{
    /// <summary>Lỗi mà thử lại cũng vô ích.</summary>
    class LoiHan : Exception { public LoiHan(string s) : base(s) { } }

    /// <summary>Giới hạn tốc độ chung cho mọi luồng tải.</summary>
    static class HanTocDo
    {
        static readonly object khoa = new object();
        static double duTru;
        static DateTime lanTruoc = DateTime.UtcNow;
        public static volatile int KBs;

        /// <summary>Khi có giới hạn thì đọc từng khối nhỏ để nhiều kết nối chia nhau đều.</summary>
        public static int KhoiDoc(int toiDa) { return KBs > 0 ? Math.Min(toiDa, Math.Max(1024, Math.Min(16384, KBs * 64))) : toiDa; }

        public static void Dung(int soByte)
        {
            int cho = 0;
            lock (khoa)
            {
                double han = KBs * 1024.0;
                DateTime nay = DateTime.UtcNow;
                if (han <= 0) { duTru = 0; lanTruoc = nay; return; }
                duTru = Math.Min(han / 4, duTru + Math.Max(0, (nay - lanTruoc).TotalSeconds) * han);
                lanTruoc = nay;
                duTru -= soByte;
                if (duTru < 0) cho = (int)Math.Min(8000, -duTru / han * 1000);
            }
            if (cho > 0) Thread.Sleep(cho);
        }
    }

    /// <summary>
    /// Tải một tệp bằng nhiều kết nối. Kết nối đầu tiên vừa dò thông tin vừa tải luôn (link dùng một lần vẫn chạy);
    /// các kết nối sau nhận đoạn còn trống hoặc chẻ đôi đoạn lớn nhất đang tải.
    /// </summary>
    public partial class TrinhTai
    {
        const int KhoiDoc = 64 * 1024;
        const long ChiaToiThieu = 512 * 1024; // luôn > 2*KhoiDoc: điểm chẻ không đụng khối đang ghi
        const int SoLanThu = 6;

        readonly MucTai muc;
        readonly CaiDat caiDat;
        readonly Func<string, bool> daGiuTen;
        readonly string cookie;
        readonly List<HttpWebRequest> dangMo = new List<HttpWebRequest>();
        volatile bool dung;
        int soLuong; // luồng đang chạy, giữ bởi muc.Khoa
        string urlPhien, loiCuoi;

        /// <summary>Đã kết thúc hẳn (mọi luồng đã đóng tệp).</summary>
        public volatile bool DaDung;
        public int SoKetNoi { get { lock (muc.Khoa) return muc.Doan.Count(d => d.DangDung); } }

        static TrinhTai()
        {
            ServicePointManager.DefaultConnectionLimit = 512;
            ServicePointManager.Expect100Continue = false;
            try { ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | (SecurityProtocolType)0x3000; }
            catch (NotSupportedException) { ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12; }
        }

        public TrinhTai(MucTai m, CaiDat c, Func<string, bool> daGiu)
        {
            muc = m; caiDat = c; daGiuTen = daGiu;
            cookie = m.Cookie;
        }

        public void BatDau()
        {
            muc.TrangThai = TrangThai.DangTai;
            muc.Loi = null;
            new Thread(ChayChinh) { IsBackground = true, Name = "tai-" + muc.Id }.Start();
        }

        public void Dung()
        {
            dung = true;
            lock (dangMo) foreach (HttpWebRequest r in dangMo) { try { r.Abort(); } catch (Exception) { } }
        }

        // ---------- Luồng điều phối ----------

        void ChayChinh()
        {
            try
            {
                if (muc.LaHls) { ChayHls(); return; }
                HttpWebResponse dau = MoDauTien();
                DoanTai doan0 = null;
                List<Thread> phu = new List<Thread>();
                lock (muc.Khoa)
                {
                    foreach (DoanTai d in muc.Doan) { d.DangDung = false; d.GioiHan = 0; }
                    doan0 = muc.Doan.FirstOrDefault(d => !d.Het);
                    if (doan0 != null) { doan0.DangDung = true; doan0.GioiHan = long.MaxValue; }
                    soLuong = 1;
                }
                if (doan0 != null)
                {
                    int them = muc.TiepDuoc && muc.TongCong > 2 * ChiaToiThieu ? caiDat.SoKetNoi - 1 : 0;
                    for (int i = 0; i < them; i++)
                    {
                        lock (muc.Khoa) soLuong++;
                        var t = new Thread(() => ChayLuong(null, null)) { IsBackground = true };
                        phu.Add(t);
                        t.Start();
                    }
                    ChayLuong(doan0, dau);
                    foreach (Thread t in phu) t.Join();
                }
                else Dong(dau);

                bool xong;
                lock (muc.Khoa) xong = muc.Doan.All(d => d.Het);
                if (xong) HoanTat();
                else if (dung) muc.TrangThai = TrangThai.TamDung;
                else throw new IOException(loiCuoi ?? "Kết nối bị ngắt");
            }
            catch (Exception ex)
            {
                if (dung) muc.TrangThai = TrangThai.TamDung;
                else { muc.Loi = MoTa(ex); muc.TrangThai = TrangThai.Loi; }
            }
            finally { DaDung = true; }
        }

        HttpWebResponse MoDauTien()
        {
            bool tiep;
            long tu = 0;
            lock (muc.Khoa)
            {
                tiep = muc.TiepDuoc && muc.TongCong > 0 && muc.Doan.Count > 0 && muc.TepTam != null && File.Exists(muc.TepTam);
                if (tiep)
                {
                    DoanTai d = muc.Doan.FirstOrDefault(x => !x.Het);
                    if (d == null) return null; // đã đủ dữ liệu, chỉ còn đổi tên
                    tu = d.ViTri;
                }
            }

            HttpWebResponse r = null;
            for (int lan = 1; r == null; lan++)
            {
                try { r = Mo(muc.Url, tu, -1, tiep); }
                catch (WebException ex)
                {
                    int ma = MaLoi(ex);
                    if (ma == 416 && tu == 0) r = Mo(muc.Url, -1, -1, false); // tệp rỗng hoặc máy chủ không nhận Range
                    else if (ma == 416 || (ma == 412 && tiep)) { tiep = false; tu = 0; }
                    else if (dung || lan >= SoLanThu || (ma >= 400 && ma < 500 && ma != 408 && ma != 429)) throw;
                    else Cho(lan);
                }
            }

            try
            {
                long dau, tong;
                bool motPhan = r.StatusCode == HttpStatusCode.PartialContent && DocContentRange(r, out dau, out tong) && dau == tu;
                if (r.StatusCode == HttpStatusCode.PartialContent && !motPhan) throw new LoiHan("Máy chủ trả về sai đoạn dữ liệu");
                DocContentRange(r, out dau, out tong);
                if (tiep && motPhan && tong == muc.TongCong) return r;

                if (tiep && motPhan)
                {
                    // Tệp trên máy chủ đã đổi: tải lại từ đầu.
                    Dong(r);
                    BoTam();
                    lock (muc.Khoa) muc.Doan.Clear();
                    return MoDauTien();
                }

                KiemTraTrangWeb(r);
                if (!motPhan) tong = r.ContentLength;
                ChuanBiTep(r, tong, motPhan && tong > 0);
                return r;
            }
            catch { Dong(r); throw; }
        }

        /// <summary>Trình duyệt báo là tệp nhưng máy chủ lại đưa trang HTML (thường do hết phiên đăng nhập).</summary>
        void KiemTraTrangWeb(HttpWebResponse r)
        {
            if (!(r.ContentType ?? "").StartsWith("text/html", StringComparison.OrdinalIgnoreCase)) return;
            if ((r.Headers["Content-Disposition"] ?? "").StartsWith("attachment", StringComparison.OrdinalIgnoreCase)) return;
            string d = LoaiTep.Duoi(muc.TenTep);
            bool choDoiHtml = d == "" || d.StartsWith("htm") || d == "php" || d == "aspx" || d == "asp" || d == "jsp";
            if (!choDoiHtml) throw new LoiHan("Máy chủ trả về trang web thay vì tệp. Hãy đăng nhập lại trên trình duyệt rồi bấm tải lại.");
        }

        void ChuanBiTep(HttpWebResponse r, long tong, bool tiepDuoc)
        {
            BoTam();
            string ten = muc.TenCoDinh ? muc.TenTep : TenTepTai.TuContentDisposition(r.Headers["Content-Disposition"]);
            if (string.IsNullOrEmpty(ten)) ten = TenTepTai.TuUrl(r.ResponseUri.AbsoluteUri);
            if (string.IsNullOrEmpty(ten)) ten = muc.TenTep;
            ten = TenTepTai.ThemDuoi(TenTepTai.LamSach(ten), r.ContentType);
            if (!muc.ThuMucCoDinh) muc.ThuMuc = caiDat.ThuMucCho(ten);
            Directory.CreateDirectory(muc.ThuMuc);
            ten = TenTepTai.KhongTrung(muc.ThuMuc, ten, daGiuTen);

            if (tong > 0)
            {
                long trong_ = long.MaxValue;
                try { trong_ = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(muc.ThuMuc))).AvailableFreeSpace; }
                catch (Exception) { /* thư mục mạng: bỏ qua kiểm tra */ }
                if (trong_ < tong) throw new LoiHan("Ổ đĩa không đủ chỗ: cần " + DinhDang.DungLuong(tong) + ", còn " + DinhDang.DungLuong(trong_));
            }

            lock (muc.Khoa)
            {
                muc.TenTep = ten;
                muc.TenCoDinh = true;
                muc.TepTam = Path.Combine(muc.ThuMuc, ten + "." + muc.Id + ".tainhanh");
                muc.TongCong = tong;
                muc.TiepDuoc = tiepDuoc;
                muc.Mime = r.ContentType;
                muc.ETag = r.Headers["ETag"];
                muc.SuaCuoi = r.Headers["Last-Modified"];
                muc.Doan = new List<DoanTai> { new DoanTai { Dau = 0, ViTri = 0, Cuoi = tong >= 0 ? tong - 1 : DoanTai.KhongRo } };
            }
            using (var fs = new FileStream(muc.TepTam, FileMode.Create, FileAccess.Write, FileShare.ReadWrite))
                if (tong > 0) fs.SetLength(tong);
        }

        void BoTam()
        {
            try { if (muc.TepTam != null && File.Exists(muc.TepTam)) File.Delete(muc.TepTam); }
            catch (IOException) { }
        }

        void HoanTat()
        {
            string ten = TenTepTai.KhongTrung(muc.ThuMuc, muc.TenTep, daGiuTen);
            string dich = Path.Combine(muc.ThuMuc, ten);
            if (muc.TongCong < 0) muc.TongCong = new FileInfo(muc.TepTam).Length;
            File.Move(muc.TepTam, dich);
            HeThong.DanhDauTuInternet(dich);
            lock (muc.Khoa)
            {
                muc.TenTep = ten;
                muc.TepTam = null;
                muc.CookieMaHoa = null;
                muc.Doan.Clear();
                muc.TrangThai = TrangThai.Xong;
            }
        }

        // ---------- Luồng tải ----------

        /// <summary>Lấy đoạn chưa ai tải, hoặc chẻ đôi đoạn lớn nhất. Hết việc thì trả null và luồng coi như đã nghỉ.</summary>
        DoanTai NhanDoan()
        {
            lock (muc.Khoa)
            {
                DoanTai d = dung ? null : muc.Doan.FirstOrDefault(x => !x.DangDung && !x.Het);
                if (d == null && !dung && muc.TiepDuoc)
                {
                    DoanTai to = muc.Doan.Where(x => x.DangDung).OrderByDescending(x => x.Cuoi - x.ViTri).FirstOrDefault();
                    if (to != null && to.Cuoi - to.ViTri + 1 >= 2 * ChiaToiThieu)
                    {
                        long giua = to.ViTri + (to.Cuoi - to.ViTri) / 2;
                        d = new DoanTai { Dau = giua + 1, ViTri = giua + 1, Cuoi = to.Cuoi };
                        to.Cuoi = giua;
                        muc.Doan.Insert(muc.Doan.IndexOf(to) + 1, d);
                    }
                }
                if (d == null) soLuong--;
                else d.DangDung = true;
                return d;
            }
        }

        void ChayLuong(DoanTai doan, HttpWebResponse r)
        {
            int loi = 0;
            FileStream fs = null;
            try
            {
                while (true)
                {
                    if (doan == null && (doan = NhanDoan()) == null) return;
                    long truoc = doan.ViTri;
                    try
                    {
                        if (fs == null) fs = new FileStream(muc.TepTam, FileMode.Open, FileAccess.Write, FileShare.ReadWrite, 4096);
                        if (r == null) r = MoDoan(doan, loi > 0);
                        ChepDoan(doan, r, fs);
                        r = null;
                        lock (muc.Khoa) doan.DangDung = false;
                        doan = null;
                        loi = 0;
                    }
                    catch (Exception ex)
                    {
                        Dong(r); r = null;
                        if (!dung) loiCuoi = MoTa(ex);
                        if (doan.ViTri > truoc) loi = 0; // có tiến triển thì tính lại số lần thử
                        loi++;
                        int ma = MaLoi(ex);
                        bool tuChoi = ma >= 400 || ex is LoiHan;
                        int toiDa = tuChoi && ma < 500 && ma != 408 && ma != 429 ? 2 : SoLanThu;
                        lock (muc.Khoa)
                        {
                            doan.GioiHan = 0;
                            if (doan.BiNhan)
                            {
                                // Đoạn đã được luồng khác tải thay.
                                doan = null; loi = 0;
                                if (!dung && !(tuChoi && soLuong > 1)) continue;
                                soLuong--; return;
                            }
                            if (!muc.TiepDuoc && !dung)
                            {
                                // Không tải tiếp được: lần sau phải tải lại từ đầu.
                                soLuong--; doan.DangDung = false; return;
                            }
                            // Máy chủ giới hạn số kết nối: luồng thừa trả lại đoạn cho luồng khác rồi nghỉ.
                            // Luồng cuối cùng không được bỏ cuộc ngay.
                            if (dung || loi >= toiDa || (tuChoi && soLuong > 1) || ex is UnauthorizedAccessException)
                            {
                                soLuong--; doan.DangDung = false; return;
                            }
                        }
                        Cho(loi);
                    }
                }
            }
            finally { if (fs != null) fs.Dispose(); }
        }

        /// <summary>
        /// Đọc tới cuối đoạn mà đoạn kế tiếp chưa có kết nối nào phục vụ: nhận luôn, phản hồi đang mở vẫn đọc tiếp được.
        /// Nhờ vậy link chỉ dùng một lần vẫn tải trọn bằng kết nối đầu tiên. Gọi khi đang giữ muc.Khoa.
        /// </summary>
        bool NhanDoanSau(DoanTai d)
        {
            int i = muc.Doan.IndexOf(d) + 1;
            if (i >= muc.Doan.Count) return false;
            DoanTai sau = muc.Doan[i];
            if (sau.ViTri != sau.Dau || sau.GioiHan != 0 || sau.Het || d.GioiHan < sau.Cuoi) return false;
            d.Cuoi = sau.Cuoi;
            sau.BiNhan = true;
            muc.Doan.RemoveAt(i);
            return true;
        }

        HttpWebResponse MoDoan(DoanTai d, bool dungUrlGoc)
        {
            long tu, den;
            lock (muc.Khoa) { tu = d.ViTri; den = d.Cuoi; }
            HttpWebResponse r = Mo(dungUrlGoc ? muc.Url : urlPhien ?? muc.Url, tu, den, true);
            long dau, tong;
            if (r.StatusCode == HttpStatusCode.PartialContent && DocContentRange(r, out dau, out tong) && dau == tu && (tong < 0 || tong == muc.TongCong))
            {
                lock (muc.Khoa)
                {
                    if (d.BiNhan) { Dong(r); throw new OperationCanceledException(); }
                    d.GioiHan = den;
                }
                return r;
            }
            Dong(r);
            throw new LoiHan("Máy chủ không cho tải tiếp hoặc tệp đã thay đổi");
        }

        void ChepDoan(DoanTai d, HttpWebResponse r, FileStream fs)
        {
            // Đoạn bị chẻ nên phản hồi còn dư: phải Dong() để huỷ hẳn, nếu không Close() sẽ đọc nốt phần thừa.
            try
            {
                Stream s = r.GetResponseStream();
                {
                    byte[] b = new byte[KhoiDoc];
                    fs.Position = d.ViTri;
                    while (true)
                    {
                        if (dung) throw new OperationCanceledException();
                        int n = s.Read(b, 0, HanTocDo.KhoiDoc(b.Length));
                        if (n == 0)
                        {
                            lock (muc.Khoa)
                            {
                                if (d.Cuoi == DoanTai.KhongRo) { d.Cuoi = d.ViTri - 1; return; }
                                if (d.Het) return;
                            }
                            throw new IOException("Kết nối bị ngắt giữa chừng");
                        }
                        lock (muc.Khoa)
                            while (d.Cuoi != DoanTai.KhongRo && n >= d.Cuoi - d.ViTri + 1 && NhanDoanSau(d)) { }
                        lock (muc.Khoa)
                            if (d.Cuoi != DoanTai.KhongRo && n > d.Cuoi - d.ViTri + 1)
                            {
                                n = (int)(d.Cuoi - d.ViTri + 1);
                            }
                        fs.Write(b, 0, n);
                        fs.Flush();
                        bool het;
                        lock (muc.Khoa) { d.ViTri += n; het = d.Het; }
                        HanTocDo.Dung(n);
                        if (het) return;
                    }
                }
            }
            finally { Dong(r); }
        }

        // ---------- HTTP ----------

        readonly Dictionary<HttpWebResponse, HttpWebRequest> yeuCauCua = new Dictionary<HttpWebResponse, HttpWebRequest>();

        /// <summary>Đóng phản hồi và huỷ kết nối của nó.</summary>
        void Dong(HttpWebResponse r)
        {
            if (r == null) return;
            HttpWebRequest q;
            lock (dangMo)
            {
                if (yeuCauCua.TryGetValue(r, out q)) { yeuCauCua.Remove(r); dangMo.Remove(q); }
            }
            try { if (q != null) q.Abort(); r.Close(); } catch (Exception) { /* kết nối đã hỏng sẵn */ }
        }

        HttpWebResponse Mo(string url, long tu, long den, bool kiemTraPhienBan)
        {
            Uri goc = new Uri(muc.Url), u = new Uri(url);
            for (int i = 0; i < 12; i++)
            {
                if (u.Scheme != "http" && u.Scheme != "https") throw new LoiHan("Chỉ hỗ trợ link http/https");
                var q = (HttpWebRequest)WebRequest.Create(u);
                q.AllowAutoRedirect = false; // tự xử lý để không gửi cookie sang máy chủ khác
                q.Timeout = 30000;
                q.ReadWriteTimeout = 30000;
                q.Accept = "*/*";
                q.UserAgent = string.IsNullOrEmpty(muc.UserAgent) ? "Mozilla/5.0 (Windows NT 10.0; Win64; x64) TaiNhanh/1.0" : muc.UserAgent;
                if (!string.IsNullOrEmpty(muc.Referrer) && !(muc.Referrer.StartsWith("https:") && u.Scheme == "http"))
                {
                    try { q.Referer = muc.Referrer; } catch (ArgumentException) { }
                }
                if (!string.IsNullOrEmpty(cookie) && u.Host == goc.Host && (u.Scheme == "https" || goc.Scheme == "http"))
                {
                    try { q.Headers["Cookie"] = cookie; } catch (ArgumentException) { }
                }
                if (tu >= 0) { if (den >= 0) q.AddRange(tu, den); else q.AddRange(tu); }
                if (kiemTraPhienBan)
                {
                    string dau = !string.IsNullOrEmpty(muc.ETag) && !muc.ETag.StartsWith("W/") ? muc.ETag : muc.SuaCuoi;
                    if (!string.IsNullOrEmpty(dau)) q.Headers["If-Range"] = dau;
                }

                lock (dangMo) { if (dung) throw new OperationCanceledException(); dangMo.Add(q); }
                HttpWebResponse r;
                try { r = (HttpWebResponse)q.GetResponse(); }
                catch { lock (dangMo) dangMo.Remove(q); throw; }

                int ma = (int)r.StatusCode;
                string den_ = r.Headers["Location"];
                if (ma >= 300 && ma < 400 && den_ != null)
                {
                    lock (dangMo) dangMo.Remove(q);
                    r.Close();
                    u = new Uri(u, den_);
                    continue;
                }
                lock (dangMo) yeuCauCua[r] = q;
                urlPhien = u.AbsoluteUri;
                return r;
            }
            throw new LoiHan("Link chuyển hướng quá nhiều lần");
        }

        static bool DocContentRange(HttpWebResponse r, out long dau, out long tong)
        {
            dau = tong = -1;
            Match m = Regex.Match(r.Headers["Content-Range"] ?? "", @"^\s*bytes\s+(\d+)-(\d+)/(\d+|\*)", RegexOptions.IgnoreCase);
            if (!m.Success) return false;
            dau = long.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            if (m.Groups[3].Value != "*") tong = long.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
            return true;
        }

        void Cho(int lan)
        {
            int ms = Math.Min(15000, 500 << Math.Min(lan, 5));
            for (int t = 0; t < ms && !dung; t += 100) Thread.Sleep(100);
        }

        static int MaLoi(Exception ex)
        {
            var w = ex as WebException;
            var r = w == null ? null : w.Response as HttpWebResponse;
            return r == null ? 0 : (int)r.StatusCode;
        }

        static string MoTa(Exception ex)
        {
            switch (MaLoi(ex))
            {
                case 0: break;
                case 401: case 403: return "Máy chủ từ chối (" + MaLoi(ex) + "). Link hết hạn hoặc cần đăng nhập.";
                case 404: case 410: return "Tệp không còn trên máy chủ (" + MaLoi(ex) + ")";
                default: return "Máy chủ báo lỗi " + MaLoi(ex);
            }
            var w = ex as WebException;
            if (w != null)
            {
                if (w.Status == WebExceptionStatus.NameResolutionFailure) return "Không tìm thấy máy chủ. Kiểm tra kết nối mạng.";
                if (w.Status == WebExceptionStatus.ConnectFailure) return "Không kết nối được máy chủ";
                if (w.Status == WebExceptionStatus.Timeout) return "Máy chủ không phản hồi (quá thời gian chờ)";
                if (w.Status == WebExceptionStatus.TrustFailure || w.Status == WebExceptionStatus.SecureChannelFailure) return "Không tạo được kết nối bảo mật (chứng chỉ HTTPS)";
            }
            return ex.Message;
        }
    }

    /// <summary>Danh sách tải và hàng đợi. Chỉ gọi từ luồng giao diện.</summary>
    public class QuanLyTai
    {
        public readonly List<MucTai> DanhSach;
        public CaiDat CaiDat;
        public event Action<MucTai> KetThuc;
        DateTime lanGhi = DateTime.UtcNow, lanDo = DateTime.UtcNow;
        bool canGhi;

        public QuanLyTai()
        {
            CaiDat = Kho.DocCaiDat();
            DanhSach = Kho.DocDanhSach();
            HanTocDo.KBs = CaiDat.GioiHanKBs;
        }

        public void Them(MucTai m, bool taiNgay)
        {
            if (string.IsNullOrEmpty(m.ThuMuc)) m.ThuMuc = CaiDat.ThuMucCho(m.TenTep);
            m.TrangThai = taiNgay ? TrangThai.Cho : TrangThai.TamDung;
            DanhSach.Insert(0, m);
            Ghi();
            Nhip();
        }

        public void TiepTuc(MucTai m)
        {
            if (m.TrangThai != TrangThai.TamDung && m.TrangThai != TrangThai.Loi) return;
            m.TrangThai = TrangThai.Cho;
            m.Loi = null;
            canGhi = true;
        }

        public void TamDung(MucTai m)
        {
            if (m.TrangThai == TrangThai.Cho) m.TrangThai = TrangThai.TamDung;
            else if (m.Trinh != null) m.Trinh.Dung();
            canGhi = true;
        }

        public void TaiLai(MucTai m)
        {
            if (m.Trinh != null || m.TrangThai == TrangThai.Cho) return;
            XoaTam(m);
            m.TongCong = -1; m.TiepDuoc = false; m.Loi = null; m.TepTam = null; m.PhanXong = m.TongPhan = 0;
            lock (m.Khoa) m.Doan.Clear();
            m.TrangThai = TrangThai.Cho;
            canGhi = true;
        }

        public void Xoa(MucTai m, bool xoaTep)
        {
            DanhSach.Remove(m);
            TrinhTai t = m.Trinh;
            if (t != null)
            {
                t.Dung();
                ThreadPool.QueueUserWorkItem(o =>
                {
                    for (int i = 0; i < 400 && !t.DaDung; i++) Thread.Sleep(100);
                    XoaTam(m);
                });
            }
            else XoaTam(m);
            if (xoaTep && m.TrangThai == TrangThai.Xong) try { File.Delete(m.DuongDan); } catch (Exception ex) { if (!(ex is IOException || ex is UnauthorizedAccessException)) throw; }
            Ghi();
        }

        static void XoaTam(MucTai m)
        {
            try { if (m.TepTam != null && File.Exists(m.TepTam)) File.Delete(m.TepTam); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        /// <summary>Gọi định kỳ: thu dọn mục vừa dừng, cho mục kế tiếp chạy, đo tốc độ, lưu trạng thái.</summary>
        public void Nhip()
        {
            foreach (MucTai m in DanhSach.Where(x => x.Trinh != null && x.Trinh.DaDung).ToList())
            {
                m.Trinh = null; m.TocDo = 0; m.LanDoTruoc = 0;
                canGhi = true; lanGhi = DateTime.MinValue;
                if (KetThuc != null && m.TrangThai != TrangThai.TamDung) KetThuc(m);
            }
            int chay = DanhSach.Count(x => x.Trinh != null);
            foreach (MucTai m in DanhSach.Where(x => x.TrangThai == TrangThai.Cho && x.Trinh == null).OrderBy(x => x.NgayThem).ToList())
            {
                if (chay >= CaiDat.SoTaiDongThoi) break;
                MucTai toi = m;
                var khac = DanhSach.Where(x => x != toi && x.TrangThai != TrangThai.Xong && x.TepTam != null).Select(x => x.DuongDan).ToList();
                m.Trinh = new TrinhTai(m, CaiDat, p => khac.Contains(p, StringComparer.OrdinalIgnoreCase));
                m.LanDoTruoc = m.DaTai;
                m.Trinh.BatDau();
                chay++; canGhi = true;
            }
            double giay = (DateTime.UtcNow - lanDo).TotalSeconds;
            if (giay >= 0.4)
            {
                lanDo = DateTime.UtcNow;
                foreach (MucTai m in DanhSach.Where(x => x.Trinh != null))
                {
                    long nay = m.DaTai;
                    double v = Math.Max(0, nay - m.LanDoTruoc) / giay;
                    m.TocDo = m.TocDo == 0 ? v : m.TocDo * 0.7 + v * 0.3;
                    m.LanDoTruoc = nay;
                }
            }
            if ((canGhi || chay > 0) && (DateTime.UtcNow - lanGhi).TotalSeconds > 3) Ghi();
        }

        public void Ghi()
        {
            lanGhi = DateTime.UtcNow; canGhi = false;
            try { Kho.GhiDanhSach(DanhSach); }
            catch (IOException) { canGhi = true; }
            catch (UnauthorizedAccessException) { canGhi = true; }
        }

        public void DungHet()
        {
            var ds = DanhSach.Where(x => x.Trinh != null).ToList();
            foreach (MucTai m in ds) m.Trinh.Dung();
            for (int i = 0; i < 30 && ds.Any(x => !x.Trinh.DaDung); i++) Thread.Sleep(100);
            Ghi();
        }
    }
}
