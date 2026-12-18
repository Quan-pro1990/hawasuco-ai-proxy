using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace BaoCaoSXKD
{
    /// <summary>Trạng thái dùng chung giữa các trang: dữ liệu, bộ tính, tháng đang chọn.</summary>
    public class PhienLam
    {
        public readonly KhoDuLieu Kho;
        public readonly LienKetThatThoat LienKet;
        public BoTinh Bt { get; private set; }
        KyBaoCao kyChon;

        /// <summary>Số liệu / danh mục vừa đổi; sender = trang gây ra thay đổi (null = mọi trang nạp lại).</summary>
        public event EventHandler DaDoi;
        public event EventHandler DoiKy;

        public PhienLam(KhoDuLieu kho)
        {
            Kho = kho;
            LienKet = new LienKetThatThoat(() => Kho.DuLieu.CaiDat.FileThatThoat);
            Bt = new BoTinh(kho.DuLieu, LienKet);
            kyChon = kho.DuLieu.KyCuoi;
        }

        public DuLieu Dl { get { return Kho.DuLieu; } }

        public KyBaoCao KyChon
        {
            get
            {
                if (kyChon != null && !Dl.Ky.Contains(kyChon)) kyChon = Dl.KyCuoi;
                if (kyChon == null) kyChon = Dl.KyCuoi;
                return kyChon;
            }
        }

        public void ChonKy(KyBaoCao k)
        {
            if (k == kyChon) return;
            kyChon = k;
            EventHandler h = DoiKy;
            if (h != null) h(this, EventArgs.Empty);
        }

        /// <summary>Đọc lại số của phần mềm thất thoát nếu file vừa đổi (gọi khi mở trang).</summary>
        public void CapNhatLienKet()
        {
            if (LienKet.NapNeuCan()) Bt.XoaBoNho();
        }

        /// <summary>Tính lại, ghi file ngay, báo các trang cập nhật.</summary>
        public void Luu(object nguon)
        {
            Bt.XoaBoNho();
            try
            {
                Kho.Luu();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không lưu được dữ liệu:\n" + ex.Message, UngDung.Ten, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            EventHandler h = DaDoi;
            if (h != null) h(nguon, EventArgs.Empty);
        }
    }

    static class Program
    {
        /// <summary>BaoCaoSXKD.exe --nhap-sxkd &lt;file .xlsb/.xlsx&gt; &lt;thư mục DuLieu&gt;: nạp file báo cáo SXKD vào dữ liệu không cần mở giao diện.</summary>
        static int NhapDongLenh(string[] a)
        {
            if (a.Length < 2) { Console.WriteLine("Cách dùng: BaoCaoSXKD.exe --nhap-sxkd <file báo cáo SXKD> <thư mục DuLieu>"); return 2; }
            System.IO.Directory.CreateDirectory(a[1]);
            var kho = new KhoDuLieu(a[1]);
            kho.Doc();
            var trang = XlsbReader.DocExcel(a[0]);
            NhapFileSXKD.KetQua kq = NhapFileSXKD.Nhap(trang, kho.DuLieu, true);
            kho.Luu();
            Console.WriteLine(kq.TomTat());
            Console.WriteLine("Đã ghi " + kho.DuongDan);
            return kq.Thang.Count > 0 ? 0 : 1;
        }

        /// <summary>BaoCaoSXKD.exe --xuat-phu-luc &lt;thư mục DuLieu&gt; &lt;năm&gt; &lt;tháng&gt; &lt;thư mục ra&gt;: xuất bộ phụ lục tháng, mỗi phụ lục một file.</summary>
        static int XuatPhuLucDongLenh(string[] a)
        {
            if (a.Length < 4) { Console.WriteLine("Cách dùng: BaoCaoSXKD.exe --xuat-phu-luc <thư mục DuLieu> <năm> <tháng> <thư mục ra>"); return 2; }
            var kho = new KhoDuLieu(a[0]);
            kho.Doc();
            var lk = new LienKetThatThoat(() => kho.DuLieu.CaiDat.FileThatThoat);
            var bt = new BoTinh(kho.DuLieu, lk);
            foreach (string f in new MauPhuLuc(bt, int.Parse(a[1]), int.Parse(a[2])).GhiThuMuc(a[3])) Console.WriteLine(f);
            return 0;
        }

        /// <summary>BaoCaoSXKD.exe --anh-dashboard &lt;thư mục DuLieu&gt; &lt;thư mục ra&gt; [năm tháng]: lưu ảnh 4 trang dashboard.</summary>
        static int AnhDashboard(string[] a)
        {
            if (a.Length < 2) { Console.WriteLine("Cách dùng: BaoCaoSXKD.exe --anh-dashboard <thư mục DuLieu> <thư mục ra> [năm tháng]"); return 2; }
            var kho = new KhoDuLieu(a[0]);
            kho.Doc();
            var p = new PhienLam(kho);
            if (a.Length >= 4) { KyBaoCao k = kho.DuLieu.TimKy(KyBaoCao.TinhSoThu(int.Parse(a[2]), int.Parse(a[3]))); if (k != null) p.ChonKy(k); }
            System.IO.Directory.CreateDirectory(a[1]);
            using (var f = new DashboardForm(p))
                for (int t = 0; t < 4; t++)
                {
                    string ra = System.IO.Path.Combine(a[1], "dashboard-" + (t + 1) + ".png");
                    f.LuuAnh(ra, t);
                    Console.WriteLine(ra);
                }
            return 0;
        }

        /// <summary>BaoCaoSXKD.exe --anh-xem-truoc &lt;thư mục DuLieu&gt; &lt;thư mục ra&gt; năm tháng:
        /// lưu ảnh xem trước (như cửa sổ Xem trước) của báo cáo kế hoạch tháng, báo cáo tháng và bộ phụ lục, kèm file Excel kế hoạch tháng.</summary>
        static int AnhXemTruoc(string[] a)
        {
            if (a.Length < 4) { Console.WriteLine("Cách dùng: BaoCaoSXKD.exe --anh-xem-truoc <thư mục DuLieu> <thư mục ra> <năm> <tháng>"); return 2; }
            var kho = new KhoDuLieu(a[0]);
            kho.Doc();
            var p = new PhienLam(kho);
            KyBaoCao k = kho.DuLieu.TimKy(KyBaoCao.TinhSoThu(int.Parse(a[2]), int.Parse(a[3])));
            if (k == null) { Console.WriteLine("Không có kỳ này."); return 1; }
            System.IO.Directory.CreateDirectory(a[1]);
            var ds = new List<FileXemTruoc>();
            ds.Add(new FileXemTruoc(XuatExcel.TenFileKeHoachThang(p, k, 0), XuatExcel.SoKeHoachThang(p, k, 0)));
            if (kho.DuLieu.DonVi.Count > 0) ds.Add(new FileXemTruoc(XuatExcel.TenFileKeHoachThang(p, k, kho.DuLieu.DonVi[0].Id), XuatExcel.SoKeHoachThang(p, k, kho.DuLieu.DonVi[0].Id)));
            ds.Add(new FileXemTruoc("BC SXKD thang", XuatExcel.SoBaoCaoThang(p, k)));
            foreach (MauPhuLuc.PhuLuc pl in new MauPhuLuc(p.Bt, k.Nam, k.Thang).TaoCaBo()) ds.Add(new FileXemTruoc(pl.TenFile, pl.So));
            ds[0].So.Luu(System.IO.Path.Combine(a[1], ds[0].Ten + ".xlsx"));
            foreach (FileXemTruoc f in ds)
            {
                string ra = System.IO.Path.Combine(a[1], f.Ten + ".png");
                XemTruocForm.LuuAnh(f.So.Trang[0], ra, 1.5f);
                Console.WriteLine(ra);
            }
            return 0;
        }

        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length > 0 && (args[0] == "--tu-kiem-tra" || args[0] == "--nhap-sxkd" || args[0] == "--xuat-phu-luc" || args[0] == "--anh-dashboard" || args[0] == "--anh-xem-truoc"))
            {
                Thread.CurrentThread.CurrentCulture = So.VN;
                try { Console.OutputEncoding = new System.Text.UTF8Encoding(false); } catch { }
                string[] con = args.Skip(1).ToArray();
                Environment.ExitCode = args[0] == "--tu-kiem-tra" ? TuKiemTra.Chay(con) : args[0] == "--nhap-sxkd" ? NhapDongLenh(con) : args[0] == "--xuat-phu-luc" ? XuatPhuLucDongLenh(con) : args[0] == "--anh-xem-truoc" ? AnhXemTruoc(con) : AnhDashboard(con);
                return;
            }
            bool moi;
            using (var mutex = new Mutex(true, "BaoCaoSXKD-" + AppDomain.CurrentDomain.BaseDirectory.ToLowerInvariant().GetHashCode(), out moi))
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Thread.CurrentThread.CurrentCulture = So.VN;
                if (!moi)
                {
                    MessageBox.Show("Phần mềm đang mở rồi.", UngDung.Ten, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Application.ThreadException += (s, e) => BaoLoi(e.Exception);
                AppDomain.CurrentDomain.UnhandledException += (s, e) => BaoLoi(e.ExceptionObject as Exception);
                KhoDuLieu kho;
                try
                {
                    kho = KhoDuLieu.Mo();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Không mở được dữ liệu:\n" + ex.Message, UngDung.Ten, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                Application.Run(new MainForm(new PhienLam(kho)));
            }
        }

        static void BaoLoi(Exception ex)
        {
            if (ex == null) return;
            MessageBox.Show("Có lỗi:\n" + ex.Message + "\n\n" + ex.StackTrace, UngDung.Ten, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
