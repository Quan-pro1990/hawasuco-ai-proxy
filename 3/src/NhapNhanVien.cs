using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace TinhLuong
{
    /// <summary>Xuất / nhập hồ sơ nhân viên bằng Excel. Nhận cột theo tên tiêu đề, trùng mã thì cập nhật.</summary>
    public static class NhapNhanVien
    {
        public class KetQuaNhap
        {
            public int Them, CapNhat;
            public readonly List<string> Loi = new List<string>();
        }

        class Cot
        {
            public string Ten;
            public double Rong;
            public Func<NhanVien, object> Lay;
            public Func<NhanVien, OXls, bool> Dat;    // false = giá trị không hợp lệ
        }

        static Cot Chu(string ten, double rong, Func<NhanVien, string> lay, Action<NhanVien, string> dat)
        {
            return new Cot { Ten = ten, Rong = rong, Lay = n => lay(n), Dat = (n, o) => { dat(n, o.Chu.Trim()); return true; } };
        }

        static Cot Tien(string ten, Func<NhanVien, decimal> lay, Action<NhanVien, decimal> dat)
        {
            return new Cot
            {
                Ten = ten, Rong = 15, Lay = n => lay(n),
                Dat = (n, o) =>
                {
                    decimal v;
                    if (o.Number.HasValue && o.Text == null)
                    {
                        if (o.Number.Value < 0 || o.Number.Value > 1e13) return false;
                        v = Math.Round((decimal)o.Number.Value, 4);
                    }
                    else if (!So.TryTien(o.Chu, out v)) return false;
                    dat(n, v);
                    return true;
                }
            };
        }

        static Cot CoKhong(string ten, Func<NhanVien, bool> lay, Action<NhanVien, bool> dat)
        {
            return new Cot
            {
                Ten = ten, Rong = 10, Lay = n => lay(n) ? "Có" : "Không",
                Dat = (n, o) =>
                {
                    string s = o.Chu.Trim().ToLowerInvariant();
                    if (s == "có" || s == "co" || s == "x" || s == "1") dat(n, true);
                    else if (s == "không" || s == "khong" || s == "0" || s == "") dat(n, false);
                    else return false;
                    return true;
                }
            };
        }

        static Cot Ngay(string ten, Func<NhanVien, DateTime?> lay, Action<NhanVien, DateTime?> dat)
        {
            return new Cot
            {
                Ten = ten, Rong = 13, Lay = n => So.Ngay(lay(n)),
                Dat = (n, o) =>
                {
                    DateTime d;
                    string s = o.Chu.Trim();
                    if (s == "") dat(n, null);
                    else if (o.Text == null && o.Number.HasValue && o.Number.Value > 1 && o.Number.Value < 100000) dat(n, DateTime.FromOADate(Math.Floor(o.Number.Value)));
                    else if (DateTime.TryParseExact(s, new[] { "d/M/yyyy", "d-M-yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) dat(n, d);
                    else return false;
                    return true;
                }
            };
        }

        public static readonly string[] TenLoai = { "HĐLĐ từ 3 tháng", "Vãng lai", "Không cư trú" };

        static readonly Cot[] CacCot =
        {
            Chu("Mã NV", 10, n => n.Ma, (n, v) => n.Ma = v),
            Chu("Họ và tên", 26, n => n.HoTen, (n, v) => n.HoTen = v),
            Chu("Phòng ban", 20, n => n.PhongBan, (n, v) => n.PhongBan = v),
            Chu("Chức vụ", 18, n => n.ChucVu, (n, v) => n.ChucVu = v),
            new Cot
            {
                Ten = "Loại lao động", Rong = 18, Lay = n => TenLoai[(int)n.Loai],
                Dat = (n, o) =>
                {
                    string s = o.Chu.Trim();
                    int i = s == "" ? 0 : Array.FindIndex(TenLoai, x => string.Equals(x, s, StringComparison.OrdinalIgnoreCase));
                    if (i < 0) return false;
                    n.Loai = (LoaiNV)i;
                    return true;
                }
            },
            Tien("Lương chính", n => n.Luong, (n, v) => n.Luong = v),
            Tien("Phụ cấp chức vụ", n => n.PhuCapCV, (n, v) => n.PhuCapCV = v),
            Tien("Phụ cấp khác (chịu thuế)", n => n.PhuCapKhac, (n, v) => n.PhuCapKhac = v),
            Tien("Khoán không chịu thuế", n => n.KhoanMienThue, (n, v) => n.KhoanMienThue = v),
            Tien("Tiền ăn ca", n => n.AnCa, (n, v) => n.AnCa = v),
            Tien("Lương đóng BH", n => n.LuongBH, (n, v) => n.LuongBH = v),
            new Cot
            {
                Ten = "Số người phụ thuộc", Rong = 11, Lay = n => n.SoNPT,
                Dat = (n, o) =>
                {
                    decimal v;
                    if (!So.TryTien(o.Chu, out v) || v != Math.Floor(v) || v > 30) return false;
                    n.SoNPT = (int)v;
                    return true;
                }
            },
            CoKhong("Đoàn viên", n => n.DoanVien, (n, v) => n.DoanVien = v),
            CoKhong("Đóng BHXH, BHYT", n => n.DongBHXH, (n, v) => n.DongBHXH = v),
            CoKhong("Đóng BHTN", n => n.DongBHTN, (n, v) => n.DongBHTN = v),
            CoKhong("Cam kết thuế (vãng lai)", n => n.CamKet, (n, v) => n.CamKet = v),
            Chu("Mã số thuế / CCCD", 18, n => n.MaSoThue, (n, v) => n.MaSoThue = v),
            Chu("Số tài khoản", 18, n => n.SoTaiKhoan, (n, v) => n.SoTaiKhoan = v),
            Chu("Ngân hàng", 18, n => n.NganHang, (n, v) => n.NganHang = v),
            Ngay("Ngày vào", n => n.NgayVao, (n, v) => n.NgayVao = v),
            Ngay("Ngày nghỉ việc", n => n.NgayNghi, (n, v) => n.NgayNghi = v),
            Chu("Ghi chú", 24, n => n.GhiChu, (n, v) => n.GhiChu = v)
        };

        public static XSo XuatMau(DuLieu dl)
        {
            var so = new XSo();
            XTrang t = so.Them("Nhân viên");
            var td = new XKieu { Co = 11, Dam = true, Khung = true, Ngang = "center", XuongDong = true, Nen = "FFDCE6F1" };
            var o = new XKieu { Co = 11, Khung = true };
            var tien = new XKieu { Co = 11, Khung = true, DinhDang = "#,##0" };
            t.CaoDong[1] = 48;
            t.CoDinhDong = 1; t.CoDinhCot = 2; t.LapTu = t.LapDen = 1;
            for (int c = 0; c < CacCot.Length; c++)
            {
                t.Dat(1, c + 1, CacCot[c].Ten, td);
                t.RongCot[c + 1] = CacCot[c].Rong;
                for (int i = 0; i < dl.NhanVien.Count; i++)
                {
                    object v = CacCot[c].Lay(dl.NhanVien[i]);
                    t.Dat(i + 2, c + 1, v, v is decimal ? tien : o);
                }
            }
            return so;
        }

        static string Gon(string s) { return string.Join(" ", (s ?? "").Split(new[] { ' ', '\n', '\r', '\t', (char)160 }, StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant(); }

        /// <summary>Có lỗi ở bất kỳ dòng nào thì không nhập gì, để sửa file rồi nhập lại cho trọn vẹn.</summary>
        public static KetQuaNhap Nhap(DuLieu dl, string path)
        {
            var kq = new KetQuaNhap();
            TrangXls t = null;
            int dongTd = 0;
            foreach (TrangXls x in XlsxReader.Doc(path))
            {
                for (int r = 1; r <= Math.Min(20, x.SoDong) && t == null; r++)
                    if (Enumerable.Range(1, 60).Any(c => Gon(x.Chu(r, c)) == "họ và tên") && Enumerable.Range(1, 60).Any(c => Gon(x.Chu(r, c)) == "mã nv")) { t = x; dongTd = r; }
                if (t != null) break;
            }
            if (t == null) { kq.Loi.Add("Không thấy dòng tiêu đề có cột \"Mã NV\" và \"Họ và tên\". Hãy dùng file mẫu của phần mềm."); return kq; }

            var viTri = new Dictionary<int, Cot>();
            for (int c = 1; c <= 60; c++)
            {
                Cot cot = CacCot.FirstOrDefault(x => Gon(x.Ten) == Gon(t.Chu(dongTd, c)));
                if (cot != null && !viTri.ContainsValue(cot)) viTri[c] = cot;
            }
            int cotMa = viTri.First(x => x.Value.Ten == "Mã NV").Key, cotTen = viTri.First(x => x.Value.Ten == "Họ và tên").Key;
            var moi = new List<NhanVien>();
            var daCo = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int r = dongTd + 1; r <= t.SoDong; r++)
            {
                string ma = t.Chu(r, cotMa).Trim(), ten = t.Chu(r, cotTen).Trim();
                if (ma == "" && ten == "") continue;
                if (ma == "" || ten == "") { kq.Loi.Add("Dòng " + r + ": thiếu " + (ma == "" ? "mã nhân viên" : "họ tên")); continue; }
                if (!daCo.Add(ma)) { kq.Loi.Add("Dòng " + r + ": mã " + ma + " bị trùng trong file"); continue; }
                NhanVien cu = dl.NhanVien.FirstOrDefault(x => string.Equals(x.Ma, ma, StringComparison.OrdinalIgnoreCase));
                NhanVien n = cu != null ? cu.Chep() : new NhanVien { Id = Guid.NewGuid().ToString("N") };
                foreach (var kv in viTri)
                {
                    OXls o = t.Lay(r, kv.Key) ?? new OXls();
                    // Ô trống không ghi đè; người mới giữ giá trị mặc định.
                    if (string.IsNullOrWhiteSpace(o.Chu)) continue;
                    if (!kv.Value.Dat(n, o)) kq.Loi.Add("Dòng " + r + ", cột \"" + kv.Value.Ten + "\": không hiểu giá trị \"" + o.Chu + "\"");
                }
                moi.Add(n);
            }
            if (moi.Count == 0 && kq.Loi.Count == 0) kq.Loi.Add("File không có nhân viên nào.");
            if (kq.Loi.Count > 0) return kq;
            foreach (NhanVien n in moi)
            {
                int i = dl.NhanVien.FindIndex(x => x.Id == n.Id);
                if (i >= 0) { dl.NhanVien[i] = n; kq.CapNhat++; }
                else { dl.NhanVien.Add(n); kq.Them++; }
            }
            return kq;
        }
    }
}
