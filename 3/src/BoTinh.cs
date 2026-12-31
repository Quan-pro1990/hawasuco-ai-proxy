using System;
using System.Collections.Generic;
using System.Linq;

namespace BaoCaoSXKD
{
    public class CanhBao
    {
        public int ChiTieuId, DonViId;
        public int MucDo;       // 2 = lỗi, 1 = cần xem, 0 = nhắc
        public string NoiDung;
    }

    /// <summary>Kỳ gộp: tháng, quý, 6 tháng, 9 tháng, năm, lũy kế.</summary>
    public class KyGop
    {
        public int Tu, Den;     // số thứ tháng
        public string Ten;

        public KyGop(int tu, int den, string ten) { Tu = tu; Den = den; Ten = ten; }

        public int Nam { get { return KyBaoCao.NamCua(Den); } }
        public int SoThang { get { return Den - Tu + 1; } }
        public KyGop NamTruoc { get { return new KyGop(Tu - 12, Den - 12, Ten.Replace(Nam.ToString(), (Nam - 1).ToString())); } }

        public static KyGop Thang(int nam, int thang) { int s = KyBaoCao.TinhSoThu(nam, thang); return new KyGop(s, s, "Tháng " + thang + "/" + nam); }
        public static KyGop LuyKe(int nam, int thang) { return new KyGop(KyBaoCao.TinhSoThu(nam, 1), KyBaoCao.TinhSoThu(nam, thang), "Lũy kế 1-" + thang + "/" + nam); }
        public static KyGop Quy(int nam, int quy) { return new KyGop(KyBaoCao.TinhSoThu(nam, quy * 3 - 2), KyBaoCao.TinhSoThu(nam, quy * 3), "Quý " + So.LaMa(quy) + "/" + nam); }
        public static KyGop SauThang(int nam) { return new KyGop(KyBaoCao.TinhSoThu(nam, 1), KyBaoCao.TinhSoThu(nam, 6), "6 tháng đầu năm " + nam); }
        public static KyGop ChinThang(int nam) { return new KyGop(KyBaoCao.TinhSoThu(nam, 1), KyBaoCao.TinhSoThu(nam, 9), "9 tháng năm " + nam); }
        public static KyGop CaNam(int nam) { return new KyGop(KyBaoCao.TinhSoThu(nam, 1), KyBaoCao.TinhSoThu(nam, 12), "Năm " + nam); }
    }

    /// <summary>
    /// Tính số của mọi ô: tháng, gộp nhiều tháng (lũy kế / quý / năm), toàn công ty, kế hoạch, so sánh.
    /// Chỉ số nhập được lưu; mọi số khác tính lại khi cần (có bộ nhớ đệm, xoá khi dữ liệu đổi).
    /// </summary>
    public class BoTinh
    {
        readonly DuLieu d;
        readonly LienKetThatThoat lk;
        readonly Dictionary<Tuple<int, int, int, int>, double?> nho = new Dictionary<Tuple<int, int, int, int>, double?>();
        readonly HashSet<Tuple<int, int, int, int>> dangTinh = new HashSet<Tuple<int, int, int, int>>();
        Dictionary<string, ChiTieu> theoMa;

        public BoTinh(DuLieu d, LienKetThatThoat lk)
        {
            this.d = d;
            this.lk = lk;
        }

        public DuLieu DuLieu { get { return d; } }
        public LienKetThatThoat LienKet { get { return lk; } }

        public void XoaBoNho()
        {
            nho.Clear();
            theoMa = null;
        }

        ChiTieu TimMa(string ma)
        {
            if (theoMa == null)
            {
                theoMa = new Dictionary<string, ChiTieu>(StringComparer.OrdinalIgnoreCase);
                foreach (ChiTieu c in d.ChiTieu)
                    if (!c.LaNhom && !string.IsNullOrWhiteSpace(c.Ma) && !theoMa.ContainsKey(c.Ma.Trim())) theoMa[c.Ma.Trim()] = c;
            }
            ChiTieu ct;
            return theoMa.TryGetValue(ma, out ct) ? ct : null;
        }

        DonVi DonViCua(int dv) { return dv == DonVi.ToanCongTy ? null : d.DonVi.FirstOrDefault(x => x.Id == dv); }

        // ------------------------------------------------------------------ một tháng

        public double? Thang(ChiTieu ct, int dv, int soThu)
        {
            return Gop(ct, dv, soThu, soThu);
        }

        public double? LuyKe(ChiTieu ct, int dv, int soThu)
        {
            return Gop(ct, dv, KyBaoCao.NamCua(soThu) * 12, soThu);
        }

        public double? Gop(ChiTieu ct, int dv, KyGop k)
        {
            return Gop(ct, dv, k.Tu, k.Den);
        }

        /// <summary>Số của chỉ tiêu [ct], đơn vị [dv] (0 = toàn công ty), gộp các tháng [tu..den].</summary>
        public double? Gop(ChiTieu ct, int dv, int tu, int den)
        {
            if (ct == null || ct.LaNhom || den < tu) return null;
            var key = Tuple.Create(ct.Id, dv, tu, den);
            double? v;
            if (nho.TryGetValue(key, out v)) return v;
            if (!dangTinh.Add(key)) return null;   // công thức vòng tròn
            try
            {
                v = TinhGop(ct, dv, tu, den);
            }
            finally
            {
                dangTinh.Remove(key);
            }
            nho[key] = v;
            return v;
        }

        double? TinhGop(ChiTieu ct, int dv, int tu, int den)
        {
            if (dv != DonVi.ToanCongTy && !ct.CoODonVi) return null;
            if (ct.CachCoSo == CachCoSo.ThatThoat)
            {
                if (ct.NhapThayLienKet)
                {
                    // Sản lượng: từng tháng lấy từ phần mềm thất thoát, tháng nào bên đó chưa có thì dùng số nhập tay.
                    if (tu == den) return TuLienKet(ct, dv, tu) ?? SoNhapTay(ct, dv, tu);
                    double tong = 0;
                    bool co = false;
                    if (KyBaoCao.ThangCua(tu) == 1)
                    {
                        // lũy kế từ đầu năm nhập sẵn (vd cùng kỳ lũy kế theo báo cáo năm trước) ở tháng m: lấy số đó rồi cộng tiếp các tháng sau m
                        for (int m = den; m >= tu; m--)
                        {
                            double? lkNhap = d.LayLuyKeNhap(ct.Id, dv, m);
                            if (!lkNhap.HasValue) continue;
                            tong = lkNhap.Value; co = true; tu = m + 1;
                            break;
                        }
                    }
                    for (int s = tu; s <= den; s++)
                    {
                        double? x = Thang(ct, dv, s);
                        if (x.HasValue) { tong += x.Value; co = true; }
                    }
                    return co ? tong : (double?)null;
                }
                if (dv != DonVi.ToanCongTy && DonViCua(dv) == null) return null;
                return tu == den ? lk.Lay(ct.Nguon, tu, DonViCua(dv)) : lk.Gop(ct.Nguon, tu, den, DonViCua(dv));
            }
            if (tu == den) return TinhThang(ct, dv, tu);
            if (ct.CachLuyKe != CachLuyKe.Cong && dv == DonVi.ToanCongTy && KyBaoCao.ThangCua(tu) == 1)
            {
                // lũy kế toàn công ty ghi sẵn (vd cùng kỳ lũy kế theo trang tổng hợp) thay cho số tính
                double? lkNhap = d.LayLuyKeNhap(ct.Id, dv, den);
                if (lkNhap.HasValue) return lkNhap;
            }
            switch (ct.CachLuyKe)
            {
                case CachLuyKe.CuoiKy:
                    if (KyBaoCao.ThangCua(tu) == 1)
                    {
                        // số từ đầu năm nhập sẵn (vd hoá đơn tồn, phát hành, thu được từ kỳ 1) ở tháng cuối kỳ
                        double? lkNhap = d.LayLuyKeNhap(ct.Id, dv, den);
                        if (lkNhap.HasValue) return lkNhap;
                        // toàn công ty = cộng lũy kế các đơn vị (mỗi đơn vị có thể có số từ đầu năm nhập sẵn)
                        if (dv == DonVi.ToanCongTy && ct.CachCong == CachCong.CongDonVi) return CongDonVi(ct, x => Gop(ct, x, tu, den));
                    }
                    for (int s = den; s >= tu; s--)
                    {
                        double? x = Thang(ct, dv, s);
                        if (x.HasValue) return x;
                    }
                    return null;
                case CachLuyKe.BinhQuan:
                {
                    double tong = 0;
                    int n = 0;
                    for (int s = tu; s <= den; s++)
                    {
                        double? x = Thang(ct, dv, s);
                        if (x.HasValue) { tong += x.Value; n++; }
                    }
                    return n == 0 ? (double?)null : tong / n;
                }
                case CachLuyKe.CongThuc:
                    if (ct.CachCoSo == CachCoSo.CongThuc)
                    {
                        if (dv == DonVi.ToanCongTy && ct.CachCong == CachCong.CongDonVi) return CongDonVi(ct, x => Gop(ct, x, tu, den));
                        return TinhCongThuc(ct, ma => Gop(TimMa(ma), dv, tu, den));
                    }
                    goto default;
                default:
                {
                    double tong = 0;
                    bool co = false;
                    if (KyBaoCao.ThangCua(tu) == 1)
                    {
                        // Lũy kế từ đầu năm nhập sẵn ở tháng m: lấy số đó rồi cộng tiếp các tháng sau m.
                        for (int m = den; m >= tu; m--)
                        {
                            double? lkNhap = d.LayLuyKeNhap(ct.Id, dv, m);
                            if (!lkNhap.HasValue) continue;
                            tong = lkNhap.Value;
                            co = true;
                            tu = m + 1;
                            break;
                        }
                    }
                    for (int s = tu; s <= den; s++)
                    {
                        double? x = Thang(ct, dv, s);
                        if (x.HasValue) { tong += x.Value; co = true; }
                    }
                    return co ? tong : (double?)null;
                }
            }
        }

        /// <summary>Số của tháng lấy từ phần mềm thất thoát (null nếu bên đó chưa có).</summary>
        public double? TuLienKet(ChiTieu ct, int dv, int soThu)
        {
            if (ct == null || ct.CachCoSo != CachCoSo.ThatThoat) return null;
            if (dv != DonVi.ToanCongTy && DonViCua(dv) == null) return null;
            return lk.Lay(ct.Nguon, soThu, DonViCua(dv));
        }

        /// <summary>Số nhập tay thay cho phần mềm thất thoát; toàn công ty = cộng các đơn vị.</summary>
        double? SoNhapTay(ChiTieu ct, int dv, int soThu)
        {
            if (dv != DonVi.ToanCongTy) return d.Lay(ct.Id, dv, soThu);
            return CongDonVi(ct, x => TuLienKet(ct, x, soThu) ?? d.Lay(ct.Id, x, soThu));
        }

        double? TinhThang(ChiTieu ct, int dv, int soThu)
        {
            if (dv == DonVi.ToanCongTy)
            {
                // số toàn công ty ghi sẵn (vd cùng kỳ theo trang tổng hợp của file báo cáo) thay cho số cộng / tính
                double? ghiSan = d.Lay(ct.Id, 0, soThu);
                if (ghiSan.HasValue) return ghiSan;
                if (ct.CachCoSo == CachCoSo.Nhap)
                    return ct.CachCong == CachCong.NhapCongTy ? d.Lay(ct.Id, 0, soThu) : CongDonVi(ct, x => Thang(ct, x, soThu));
                // công thức
                if (ct.CachCong == CachCong.CongDonVi) return CongDonVi(ct, x => Thang(ct, x, soThu));
                return TinhCongThuc(ct, ma => Thang(TimMa(ma), 0, soThu));
            }
            if (ct.CachCoSo == CachCoSo.Nhap) return d.Lay(ct.Id, dv, soThu);
            return TinhCongThuc(ct, ma => Thang(TimMa(ma), dv, soThu));
        }

        double? CongDonVi(ChiTieu ct, Func<int, double?> lay)
        {
            double tong = 0;
            bool co = false;
            foreach (DonVi x in d.DonVi)
            {
                double? v = lay(x.Id);
                if (v.HasValue) { tong += v.Value; co = true; }
            }
            return co ? tong : (double?)null;
        }

        static double? TinhCongThuc(ChiTieu ct, Func<string, double?> lay)
        {
            string loi;
            BieuThuc bt = BieuThuc.Doc(ct.CongThuc, out loi);
            if (bt == null) return null;
            return bt.Tinh(lay);
        }

        // ------------------------------------------------------------------ kế hoạch

        /// <summary>Kế hoạch năm. Toàn công ty chưa nhập thì cộng kế hoạch các đơn vị (chỉ tiêu cộng được) hoặc tính theo công thức.</summary>
        public double? KeHoach(ChiTieu ct, int dv, int nam)
        {
            return KeHoach(ct, dv, nam, 0);
        }

        double? KeHoach(ChiTieu ct, int dv, int nam, int sau)
        {
            if (ct == null || ct.LaNhom || sau > 20) return null;
            double? v = d.LayKeHoach(ct.Id, dv, nam);
            if (v.HasValue) return v;
            if (ct.CachCoSo == CachCoSo.CongThuc && ct.CachLuyKe == CachLuyKe.CongThuc)
            {
                double? f = TinhCongThuc(ct, ma => KeHoach(TimMa(ma), dv, nam, sau + 1));
                // Chỉ tiêu cộng được (vd thay TLK = hư + định kỳ) mà kế hoạch chỉ giao tổng: cộng kế hoạch các đơn vị.
                if (!f.HasValue && dv == DonVi.ToanCongTy && ct.CachCong == CachCong.CongDonVi) f = CongDonVi(ct, x => d.LayKeHoach(ct.Id, x, nam));
                return f;
            }
            if (dv == DonVi.ToanCongTy && ct.CachCong == CachCong.CongDonVi && ct.CachLuyKe == CachLuyKe.Cong)
                return CongDonVi(ct, x => d.LayKeHoach(ct.Id, x, nam));
            if (ct.CachCoSo == CachCoSo.ThatThoat && (ct.Nguon == NguonThatThoat.PhatRa || ct.Nguon == NguonThatThoat.ChuanThu || ct.Nguon == NguonThatThoat.TyLe))
                return lk.KeHoach(ct.Nguon, nam, DonViCua(dv));
            return null;
        }

        /// <summary>Có nhập được kế hoạch ở ô này không (ô toàn công ty của chỉ tiêu cộng được vẫn nhập được để ghi đè).</summary>
        public static bool NhapDuocKeHoach(ChiTieu ct, int dv)
        {
            if (ct.LaNhom) return false;
            if (dv != DonVi.ToanCongTy && !ct.CoODonVi) return false;
            return true;
        }

        // ------------------------------------------------------------------ so sánh

        /// <summary>So [a] với [b]: chỉ tiêu tỷ lệ thì chênh lệch (a − b), còn lại a / b × 100 (%).</summary>
        public static double? SoSanh(ChiTieu ct, double? a, double? b)
        {
            if (!a.HasValue || !b.HasValue) return null;
            if (ct.SoChenhLech) return a.Value - b.Value;
            if (Math.Abs(b.Value) < 1e-12) return null;
            return a.Value / b.Value * 100;
        }

        /// <summary>% hoàn thành kế hoạch năm (hoặc chênh lệch với kế hoạch đối với chỉ tiêu tỷ lệ).</summary>
        public double? HoanThanh(ChiTieu ct, int dv, int soThu)
        {
            return SoSanh(ct, LuyKe(ct, dv, soThu), KeHoach(ct, dv, KyBaoCao.NamCua(soThu)));
        }

        /// <summary>Tốt (+1), xấu (−1), không rõ (0) khi [a] so với [b] theo chiều tốt của chỉ tiêu.</summary>
        public static int DanhGia(ChiTieu ct, double? a, double? b)
        {
            if (!a.HasValue || !b.HasValue || Math.Abs(a.Value - b.Value) < 1e-9) return 0;
            bool tang = a.Value > b.Value;
            return tang == ct.TangLaTot ? 1 : -1;
        }

        /// <summary>Đánh giá kết quả so sánh (chênh lệch hoặc %, 100 = bằng).</summary>
        public static int DanhGiaSoSanh(ChiTieu ct, double? ss)
        {
            if (!ss.HasValue) return 0;
            return DanhGia(ct, ss, ct.SoChenhLech ? 0 : 100);
        }

        public static string TenSoSanh(ChiTieu ct) { return ct.SoChenhLech ? "±" : "%"; }

        // ------------------------------------------------------------------ kiểm tra số liệu

        /// <summary>Kiểm tra công thức: cú pháp, mã có tồn tại không, có vòng tròn không.</summary>
        public static string KiemTraCongThuc(DuLieu d, ChiTieu ct, string text)
        {
            string loi;
            BieuThuc bt = BieuThuc.Doc(text, out loi);
            if (bt == null) return loi;
            var ma = new List<string>();
            bt.CacMa(ma);
            if (ma.Count == 0) return "Công thức phải có ít nhất 1 mã chỉ tiêu";
            foreach (string m in ma)
            {
                ChiTieu x = d.TimChiTieu(m);
                if (x == null) return "Không có chỉ tiêu mã \"" + m + "\"";
                if (x.Id == ct.Id) return "Công thức không được dùng chính nó (" + m + ")";
            }
            // vòng tròn: đi theo công thức của các chỉ tiêu được dùng
            var tham = new HashSet<int>();
            var cho = new Stack<string>(ma);
            while (cho.Count > 0)
            {
                ChiTieu x = d.TimChiTieu(cho.Pop());
                if (x == null || !tham.Add(x.Id) || x.CachCoSo != CachCoSo.CongThuc) continue;
                if (x.Id == ct.Id) return "Công thức vòng tròn (" + x.Ma + " dùng lại chính nó)";
                string l2;
                BieuThuc b2 = BieuThuc.Doc(x.CongThuc, out l2);
                if (b2 == null) continue;
                var m2 = new List<string>();
                b2.CacMa(m2);
                foreach (string s in m2)
                {
                    if (string.Equals(s, ct.Ma, StringComparison.OrdinalIgnoreCase)) return "Công thức vòng tròn (" + x.Ma + " dùng " + ct.Ma + ")";
                    cho.Push(s);
                }
            }
            return null;
        }

        public List<CanhBao> KiemTra(KyBaoCao k)
        {
            var ra = new List<CanhBao>();
            int so = k.SoThu;
            double nguong = d.CaiDat.NguongCanhBao;
            bool baoTT = false, baoCap1 = false;
            var donVi = d.DonVi.Where(x => !x.Ngung).Select(x => x.Id).ToList();
            foreach (ChiTieu ct in d.ChiTieu)
            {
                if (ct.LaNhom) continue;
                if (ct.CachCoSo == CachCoSo.ThatThoat && !Thang(ct, 0, so).HasValue)
                {
                    bool cap1 = ct.Nguon == NguonThatThoat.KhaiThac || ct.Nguon == NguonThatThoat.KhaiThacGieng || ct.Nguon == NguonThatThoat.KhaiThacMat;
                    if (!lk.CoDuLieu ? !(baoTT || baoCap1) : (cap1 ? !baoCap1 : !baoTT))
                        ra.Add(new CanhBao
                        {
                            ChiTieuId = ct.Id, DonViId = 0, MucDo = 1,
                            NoiDung = !lk.CoDuLieu ? (lk.Loi ?? "Chưa nối phần mềm thất thoát nước") + " — xem trang Cài đặt"
                                : cap1 ? "Phần mềm thất thoát nước chưa có chỉ số đồng hồ cấp 1 " + k.Ten + " (" + ct.Ma + " còn trống)"
                                       : "Phần mềm thất thoát nước chưa có báo cáo " + k.Ten + " (" + ct.Ma + " còn trống" + (ct.NhapThayLienKet ? ", nhập tay cho từng đội" : "") + ")"
                        });
                    if (!lk.CoDuLieu) baoTT = baoCap1 = true;
                    else if (cap1) baoCap1 = true; else baoTT = true;
                }
                var cacO = new List<int>();
                if (ct.CoODonVi) cacO.AddRange(donVi);
                cacO.Add(0);
                foreach (int dv in cacO)
                {
                    double? v = Thang(ct, dv, so);
                    string ten = ct.Ma + " " + ct.Ten + " — " + d.TenDonVi(dv);
                    if (ct.NhapDuoc(dv) && !v.HasValue)
                    {
                        ra.Add(new CanhBao { ChiTieuId = ct.Id, DonViId = dv, MucDo = 1, NoiDung = "Chưa nhập: " + ten });
                        continue;
                    }
                    if (!v.HasValue) continue;
                    if (v.Value < 0 && ct.CachCoSo != CachCoSo.CongThuc)
                        ra.Add(new CanhBao { ChiTieuId = ct.Id, DonViId = dv, MucDo = 2, NoiDung = "Số âm: " + ten + " = " + HienSo(ct, v) });
                    if (ct.Dvt.Trim() == "%" && (v.Value > 100 || v.Value < -100))
                        ra.Add(new CanhBao { ChiTieuId = ct.Id, DonViId = dv, MucDo = 2, NoiDung = "Tỷ lệ vượt 100%: " + ten + " = " + HienSo(ct, v) });
                    if (ct.SoChenhLech || !ct.NhapDuoc(dv)) continue;
                    double? truoc = Thang(ct, dv, so - 1);
                    if (truoc.HasValue && Math.Abs(truoc.Value) > 1e-9)
                    {
                        double tg = (v.Value - truoc.Value) / Math.Abs(truoc.Value) * 100;
                        if (Math.Abs(tg) >= nguong)
                            ra.Add(new CanhBao
                            {
                                ChiTieuId = ct.Id, DonViId = dv, MucDo = 0,
                                NoiDung = (tg > 0 ? "Tăng " : "Giảm ") + So.P0(Math.Abs(tg)) + "% so tháng trước: " + ten + " (" + HienSo(ct, truoc) + " → " + HienSo(ct, v) + ")"
                            });
                    }
                }
            }
            return ra.OrderByDescending(c => c.MucDo).ToList();
        }

        public static string HienSo(ChiTieu ct, double? v)
        {
            return So.Hien(v, ct.SoLe);
        }
    }
}
