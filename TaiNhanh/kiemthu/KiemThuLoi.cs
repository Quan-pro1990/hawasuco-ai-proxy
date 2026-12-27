using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TaiNhanh;

// Dùng: KiemThuLoi.exe <cổng máy chủ thử> <tệp md5> <thư mục tạm>
static class KiemThuLoi
{
    static string goc, tam; static int hong;
    static string Md5(string p) { using (var m = MD5.Create()) using (var f = File.OpenRead(p)) return BitConverter.ToString(m.ComputeHash(f)).Replace("-", "").ToLower(); }
    static void Kt(string ten, bool dung, string them) { lock (goc) { if (!dung) hong++; Console.WriteLine((dung ? "ĐẠT  " : "HỎNG ") + ten + (dung ? "" : "  -> " + them)); } }
    static CaiDat Cd(int kn) { return new CaiDat { ThuMucGoc = tam, PhanLoaiThuMuc = false, SoKetNoi = kn }; }
    static MucTai Muc(string d) { return new MucTai { Url = goc + d }; }
    static void Cho(TrinhTai t) { for (int i = 0; i < 900 && !t.DaDung; i++) Thread.Sleep(50); if (!t.DaDung) throw new Exception("treo"); }
    static int Chay(MucTai m, int kn = 8) { var t = new TrinhTai(m, Cd(kn), null); t.BatDau(); int max = 0; for (int i = 0; i < 2500 && !t.DaDung; i++) { max = Math.Max(max, t.SoKetNoi); Thread.Sleep(10); } if (!t.DaDung) throw new Exception("treo"); return max; }
    static void ChoDuLieu(MucTai m) { for (int i = 0; i < 1000 && m.DaTai < 200000; i++) Thread.Sleep(10); }
    static string Tt(MucTai m) { return m.TrangThai + " " + m.Loi + " " + m.TenTep + " " + m.DaTai; }

    static int Main(string[] a)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        goc = "http://127.0.0.1:" + a[0]; tam = a[2]; Directory.CreateDirectory(tam);
        string[] md5 = File.ReadAllText(a[1]).Split(' ');
        Action<string, Action> viec = (ten, f) => { try { f(); } catch (Exception ex) { Kt(ten, false, ex.ToString()); } };
        var ds = new List<Action> {
            () => viec("đa luồng", () => { var m = Muc("/thuong.zip"); int k = Chay(m); Kt("đa luồng, đúng nội dung (" + k + " kết nối)", m.TrangThai == TrangThai.Xong && Md5(m.DuongDan) == md5[0] && k > 3, Tt(m) + " kn=" + k); }),
            () => viec("đứt kết nối", () => { var m = Muc("/dut.zip"); Chay(m, 4); Kt("kết nối đứt liên tục vẫn tải đủ", m.TrangThai == TrangThai.Xong && Md5(m.DuongDan) == md5[0], Tt(m)); }),
            () => viec("tạm dừng", () => {
                var m = Muc("/cham.zip"); var t = new TrinhTai(m, Cd(4), null); t.BatDau(); ChoDuLieu(m); t.Dung(); Cho(t); long da = m.DaTai;
                m = Kho.Json().Deserialize<MucTai>(Kho.Json().Serialize(m)); bool giu = m.TrangThai == TrangThai.TamDung && da > 0 && m.DaTai == da;
                Chay(m); Kt("tạm dừng, lưu, mở lại rồi tải tiếp", giu && m.TrangThai == TrangThai.Xong && Md5(m.DuongDan) == md5[0], Tt(m) + " da=" + da); }),
            () => viec("tệp đổi", () => {
                var m = Muc("/doi.zip"); var t = new TrinhTai(m, Cd(4), null); t.BatDau(); ChoDuLieu(m); t.Dung(); Cho(t);
                using (var w = new WebClient()) w.DownloadString(goc + "/doi-ngay");
                Chay(m); Kt("tệp trên máy chủ đổi giữa chừng: tải lại bản mới", m.TrangThai == TrangThai.Xong && Md5(m.DuongDan) == md5[1], Tt(m)); }),
            () => viec("không range", () => { var m = Muc("/khongrange.zip"); Chay(m); Kt("máy chủ không hỗ trợ tải đoạn", m.TrangThai == TrangThai.Xong && Md5(m.DuongDan) == md5[0], Tt(m)); }),
            () => viec("không biết cỡ", () => { var m = Muc("/khongbiet"); Chay(m); Kt("không rõ dung lượng + tên tiếng Việt", m.TrangThai == TrangThai.Xong && m.TenTep == "báo cáo.pdf" && Md5(m.DuongDan) == md5[0], Tt(m)); }),
            () => viec("giới hạn kn", () => { var m = Muc("/2ketnoi.zip"); Chay(m); Kt("máy chủ chỉ cho 2 kết nối", m.TrangThai == TrangThai.Xong && Md5(m.DuongDan) == md5[0], Tt(m)); }),
            () => viec("một lần", () => { var m = Muc("/motlan.zip"); Chay(m); Kt("link chỉ dùng được một lần", m.TrangThai == TrangThai.Xong && Md5(m.DuongDan) == md5[0], Tt(m)); }),
            () => viec("rỗng", () => { var m = Muc("/rong.txt"); Chay(m); Kt("tệp rỗng", m.TrangThai == TrangThai.Xong && new FileInfo(m.DuongDan).Length == 0, Tt(m)); }),
            () => viec("đăng nhập", () => { var m = Muc("/dangnhap.zip"); m.TenTep = "a.zip"; Chay(m); Kt("hết phiên đăng nhập: báo lỗi, không lưu HTML", m.TrangThai == TrangThai.Loi && m.Loi.Contains("đăng nhập"), Tt(m)); }),
            () => viec("404", () => { var m = Muc("/404.zip"); Chay(m); Kt("404 báo lỗi rõ", m.TrangThai == TrangThai.Loi && m.Loi.Contains("404"), Tt(m)); }),
            () => viec("tên hiểm", () => { var m = Muc("/hiemdoc"); Chay(m); Kt("tên tệp độc hại không thoát khỏi thư mục", m.TenTep == "_con.exe" && File.Exists(Path.Combine(tam, "_con.exe")), Tt(m)); }),
            () => viec("cookie", () => { var m = Muc("/cookie"); m.Cookie = "phien=bimat"; bool ma = !m.CookieMaHoa.Contains("bimat"); Chay(m); Kt("cookie được mã hoá, không gửi sang máy chủ khác", ma && m.TrangThai == TrangThai.Xong && File.ReadAllText(m.DuongDan) == "sach", Tt(m)); }),
            () => viec("hls", () => {
                var m = Muc("/hls/master.m3u8"); m.LaHls = true; m.TenTep = "Phim.mp4"; var t = new TrinhTai(m, Cd(3), null); t.BatDau(); ChoDuLieu(m); t.Dung(); Cho(t); int p = m.PhanXong; var tt = m.TrangThai;
                Chay(m); Kt("video HLS mã hoá AES, dừng ở phần " + p + "/12 rồi tiếp", tt == TrangThai.TamDung && m.TrangThai == TrangThai.Xong && m.TenTep == "Phim.ts" && Md5(m.DuongDan) == md5[2], tt + " " + Tt(m)); }),
            () => viec("drm", () => { var m = Muc("/hls/drm.m3u8"); m.LaHls = true; m.TenTep = "x"; Chay(m); Kt("video DRM: từ chối rõ ràng", m.TrangThai == TrangThai.Loi && m.Loi.Contains("DRM"), Tt(m)); }),
        };
        Task.WaitAll(ds.Select(x => Task.Factory.StartNew(x, TaskCreationOptions.LongRunning)).ToArray());
        viec("giới hạn", () => {
            HanTocDo.KBs = 500; var m = Muc("/thuong.zip"); m.TenTep = "han.zip"; m.TenCoDinh = true; var t = new TrinhTai(m, Cd(16), null); t.BatDau();
            Thread.Sleep(1500); long a1 = m.DaTai; Thread.Sleep(5000); double v = (m.DaTai - a1) / 5.0 / 1024; t.Dung(); Cho(t); HanTocDo.KBs = 0; File.Delete(m.TepTam);
            Kt("giới hạn 500 KB/s với 16 kết nối: đo được " + v.ToString("0"), v > 350 && v < 600, ""); });
        Kt("không sót tệp tạm", Directory.GetFiles(tam, "*.tainhanh").Length <= 2, string.Join(",", Directory.GetFiles(tam, "*.tainhanh")));
        Kt("trùng tên thì đánh số", TenTepTai.KhongTrung(tam, "báo cáo.pdf", null) == "báo cáo (2).pdf", "");
        Console.WriteLine(hong == 0 ? "TẤT CẢ ĐẠT" : hong + " HỎNG");
        return hong;
    }
}
