using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using TT = ThatThoatNuoc;

namespace BaoCaoSXKD
{
    /// <summary>
    /// Tỷ lệ thất thoát (KD2) từng tháng của 6 đội và toàn công ty, thêm dòng "Tháng 2 + 3" (gộp sản lượng 2 tháng),
    /// kế hoạch thất thoát năm (kế hoạch KD2). Dùng cho bảng tổng hợp và biểu đồ tỷ lệ thất thoát.
    /// </summary>
    public class TyLeThatThoatNam
    {
        public class Cot { public int DvId; public string Ten, TenKh; public double? KeHoach; public readonly Dictionary<string, double?> Gt = new Dictionary<string, double?>(); }

        public int Nam;
        public int ThangCuoi;                       // tháng cuối có số
        public readonly List<string> Dong = new List<string>();    // "1","2","3","2+3","4",...,"12","LK"
        public readonly List<Cot> Cac = new List<Cot>();

        public static string TenDong(string d) { return d == "2+3" ? "Tháng 2 + 3" : d == "LK" ? "Luỹ kế" : "Tháng " + d; }

        public static TyLeThatThoatNam Tinh(PhienLam p, int nam)
        {
            var t = new TyLeThatThoatNam { Nam = nam };
            foreach (string d in new[] { "1", "2", "3", "2+3", "4", "5", "6", "7", "8", "9", "10", "11", "12", "LK" }) t.Dong.Add(d);
            ChiTieu kd2 = p.Dl.TimChiTieu("KD2");
            var dv = p.Dl.DonViDangDung.ToList();
            foreach (DonVi d in dv)
                t.Cac.Add(new Cot { DvId = d.Id, Ten = d.SoDoiThatThoat > 0 ? "ĐCNS" + d.SoDoiThatThoat : d.TenHien, TenKh = d.SoDoiThatThoat > 0 ? "Đội " + d.SoDoiThatThoat : d.TenHien });
            t.Cac.Add(new Cot { DvId = DonVi.ToanCongTy, Ten = "TOÀN CÔNG TY", TenKh = "Công ty" });
            if (kd2 == null) return t;
            foreach (Cot c in t.Cac)
            {
                c.KeHoach = p.Bt.KeHoach(kd2, c.DvId, nam);
                for (int th = 1; th <= 12; th++)
                {
                    double? v = p.Bt.Thang(kd2, c.DvId, KyBaoCao.TinhSoThu(nam, th));
                    c.Gt[th.ToString()] = v;
                    if (v.HasValue) t.ThangCuoi = Math.Max(t.ThangCuoi, th);
                }
                c.Gt["2+3"] = c.Gt["2"].HasValue && c.Gt["3"].HasValue ? p.Bt.Gop(kd2, c.DvId, KyBaoCao.TinhSoThu(nam, 2), KyBaoCao.TinhSoThu(nam, 3)) : null;
                c.Gt["LK"] = t.ThangCuoi > 0 ? p.Bt.Gop(kd2, c.DvId, KyBaoCao.TinhSoThu(nam, 1), KyBaoCao.TinhSoThu(nam, t.ThangCuoi)) : null;
            }
            return t;
        }

        /// <summary>Các cột biểu đồ (theo thứ tự trong ảnh mẫu): tháng 1, 2, 3, 2+3, 4 ... tháng cuối có số.</summary>
        public List<string> DongBieuDo()
        {
            var l = new List<string> { "1", "2", "3", "2+3" };
            for (int th = 4; th <= Math.Max(4, ThangCuoi); th++) l.Add(th.ToString());
            return l;
        }

        public string TieuDeBieuDo { get { return "BIỂU ĐỒ TỶ LỆ THẤT THOÁT " + Math.Max(1, ThangCuoi) + " THÁNG"; } }
        public string TieuDePhu { get { return "(KỲ 2/" + Nam + " - KỲ " + (Math.Max(1, ThangCuoi) + 1) + "/" + Nam + ")"; } }

        /// <summary>4 biểu đồ như ảnh mẫu: (Đội 1, Đội 4), (Đội 2, Đội 3), (Đội 5, Đội 6), toàn công ty.</summary>
        public List<List<Cot>> NhomBieuDo()
        {
            var doi = Cac.Where(c => c.DvId != DonVi.ToanCongTy).ToList();
            var kq = new List<List<Cot>>();
            int[][] cap = { new[] { 0, 3 }, new[] { 1, 2 }, new[] { 4, 5 } };
            if (doi.Count == 6) foreach (var c in cap) kq.Add(new List<Cot> { doi[c[0]], doi[c[1]] });
            else for (int i = 0; i < doi.Count; i += 2) kq.Add(doi.Skip(i).Take(2).ToList());
            kq.Add(new List<Cot> { Cac.Last() });
            return kq;
        }
    }

    public static class XuatTyLeThatThoat
    {
        static readonly TT.XKieu TieuDe = new TT.XKieu { Co = 13, Dam = true, Ngang = "center", Khung = true };
        static readonly TT.XKieu Dau = new TT.XKieu { Co = 13, Dam = true, Ngang = "center", Khung = true, XuongDong = true };
        static readonly TT.XKieu Nhan = new TT.XKieu { Co = 13, Dam = true, Ngang = "center", Khung = true, XuongDong = true };
        static readonly TT.XKieu So = new TT.XKieu { Co = 13, Ngang = "center", Khung = true, DinhDang = "#,##0.00" };
        static readonly TT.XKieu KhChu = new TT.XKieu { Co = 11, Phong = "Calibri" };
        static readonly TT.XKieu KhSo = new TT.XKieu { Co = 11, Phong = "Calibri", Ngang = "right", DinhDang = "0.0#" };

        public static string TenFileBang(int nam) { return "Bang tong hop ty le that thoat toan cong ty " + nam; }
        public static string TenFileBieuDo(int nam) { return "Bieu do ty le that thoat " + nam; }

        /// <summary>File 1: bảng tổng hợp tỷ lệ thất thoát toàn công ty (tháng × đội) và bảng kế hoạch thất thoát năm.</summary>
        public static TT.XSo SoBang(TyLeThatThoatNam t)
        {
            var so = new TT.XSo();
            var s = so.Them("Tổng hợp TLTT");
            s.Ngang = true;
            s.RongCot[1] = 14; s.RongCot[2] = 13; s.RongCot[3] = 3;
            s.RongCot[4] = 12;
            int n = t.Cac.Count;
            for (int c = 0; c < n; c++) s.RongCot[5 + c] = t.Cac[c].DvId == DonVi.ToanCongTy ? 19 : 10.5;
            // bảng kế hoạch (bên trái)
            s.Dat(4, 1, "Kế hoạch thất thoát năm " + t.Nam, new TT.XKieu { Co = 9, Phong = "Calibri" });
            s.Dat(5, 1, "Đơn vị", KhChu);
            s.Dat(5, 2, "% thất thoát", KhChu.Voi(k => k.Ngang = "right"));
            int r = 6;
            foreach (var c in t.Cac)
            {
                s.Dat(r, 1, c.TenKh, KhChu);
                if (c.KeHoach.HasValue) s.Dat(r, 2, c.KeHoach.Value, KhSo);
                r++;
            }
            // bảng tổng hợp
            int cuoi = 4 + n;
            s.GopO(1, 4, 1, cuoi, "BẢNG TỔNG HỢP TỶ LỆ THẤT THOÁT TOÀN CÔNG TY", TieuDe);
            s.CaoDong[1] = 21; s.CaoDong[2] = 48;
            s.Dat(2, 4, "KỲ HĐ", Dau);
            for (int c = 0; c < n; c++) s.Dat(2, 5 + c, t.Cac[c].Ten, Dau);
            r = 3;
            foreach (string d in t.Dong)
            {
                bool dam = d == "2+3" || d == "LK";
                s.Dat(r, 4, TyLeThatThoatNam.TenDong(d), Nhan);
                if (dam) s.CaoDong[r] = 33;
                for (int c = 0; c < n; c++)
                {
                    double? v = t.Cac[c].Gt[d];
                    var k = So.Voi(x => x.Dam = dam);
                    if (v.HasValue && v.Value < 0) k = k.Voi(x => x.Mau = "FFFF0000");
                    if (v.HasValue) s.Dat(r, 5 + c, Math.Round(v.Value, 2), k); else s.Kieu(r, 5 + c, k);
                }
                r++;
            }
            s.CoDinhDong = 2;
            return so;
        }

        /// <summary>File 2: 4 biểu đồ cột (Excel, sửa được) có đường kế hoạch đỏ nét đứt; số liệu nguồn ở trang thứ hai.</summary>
        public static byte[] FileBieuDo(TyLeThatThoatNam t)
        {
            var so = new TT.XSo();
            var bd = so.Them("Biểu đồ");
            bd.Ngang = true;
            for (int c = 1; c <= 20; c++) bd.RongCot[c] = 9.5;
            var sl = so.Them("Số liệu biểu đồ");
            sl.Ngang = true;
            sl.RongCot[1] = 16; sl.RongCot[2] = 12; sl.RongCot[3] = 14;
            var dau = new TT.XKieu { Co = 11, Dam = true, Ngang = "center", Khung = true, XuongDong = true, Nen = "FFDDEBF7" };
            var o = new TT.XKieu { Co = 11, Ngang = "center", Khung = true };
            var oSo = o.Voi(k => k.DinhDang = "#,##0.00");
            var cot = t.DongBieuDo();
            var nhom = t.NhomBieuDo();
            var dsBd = new List<BieuDoExcel.BieuDo>();
            int r = 1;
            for (int i = 0; i < nhom.Count; i++)
            {
                var g = nhom[i];
                sl.GopO(r, 1, r, 3 + g.Count, "Biểu đồ " + (i + 1) + ": " + string.Join(", ", g.Select(x => x.Ten)), new TT.XKieu { Co = 11, Dam = true });
                r++;
                sl.Dat(r, 1, "Đơn vị", dau); sl.Dat(r, 2, "Tháng", dau); sl.Dat(r, 3, "TL thất thoát (%)", dau);
                for (int j = 0; j < g.Count; j++) sl.Dat(r, 4 + j, "Kế hoạch " + g[j].Ten, dau);
                sl.CaoDong[r] = 30;
                r++;
                int r1 = r;
                var b = new BieuDoExcel.BieuDo { TieuDe = t.TieuDeBieuDo, TieuDePhu = t.TieuDePhu, Trang = sl.Ten };
                for (int j = 0; j < g.Count; j++)
                {
                    foreach (string d in cot)
                    {
                        string nhan = d == "2+3" ? "T2+3" : "T" + d;
                        sl.Dat(r, 1, d == cot[0] ? g[j].Ten : "", o);
                        sl.Dat(r, 2, nhan, o);
                        double? v = g[j].Gt[d];
                        if (v.HasValue) sl.Dat(r, 3, Math.Round(v.Value, 2), oSo); else sl.Kieu(r, 3, oSo);
                        for (int q = 0; q < g.Count; q++)
                        {
                            if (q == j && g[q].KeHoach.HasValue) sl.Dat(r, 4 + q, g[q].KeHoach.Value, oSo); else sl.Kieu(r, 4 + q, oSo);
                        }
                        b.Ngoai.Add(d == cot[0] ? g[j].Ten : null);
                        b.Trong.Add(nhan);
                        b.Gt.Add(v.HasValue ? Math.Round(v.Value, 2) : (double?)null);
                        b.Dam.Add(d == "2+3");
                        r++;
                    }
                }
                b.DongTu = r1; b.DongDen = r - 1;
                for (int j = 0; j < g.Count; j++)
                {
                    var kh = new List<double?>();
                    for (int q = 0; q < g.Count; q++) foreach (string d in cot) kh.Add(q == j ? g[j].KeHoach : null);
                    b.KeHoach.Add(new KeyValuePair<string, List<double?>>("Kế hoạch " + g[j].Ten, kh));
                }
                dsBd.Add(b);
                r += 2;
            }
            // vị trí 4 biểu đồ trên trang "Biểu đồ": lưới 2 × 2
            for (int i = 0; i < dsBd.Count; i++)
            {
                dsBd[i].TuCot = (i % 2) * 10; dsBd[i].TuDong = (i / 2) * 24 + 1;
                dsBd[i].DenCot = dsBd[i].TuCot + 9; dsBd[i].DenDong = dsBd[i].TuDong + 22;
            }
            return BieuDoExcel.Them(so.LuuBytes(), 1, dsBd);
        }

        public static void LuuBytes(IWin32Window owner, PhienLam p, Func<byte[]> tao, string tenFile)
        {
            using (var dlg = new SaveFileDialog())
            {
                dlg.Filter = "Excel (*.xlsx)|*.xlsx";
                dlg.FileName = tenFile + ".xlsx";
                string dir = p.Dl.CaiDat.ThuMucXuat;
                dlg.InitialDirectory = !string.IsNullOrEmpty(dir) && Directory.Exists(dir) ? dir : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (dlg.ShowDialog(owner) != DialogResult.OK) return;
                try { File.WriteAllBytes(dlg.FileName, tao()); }
                catch (IOException ex) { Ui.Error(owner, "Không ghi được file (có thể file đang mở trong Excel):\n" + ex.Message); return; }
                p.Dl.CaiDat.ThuMucXuat = Path.GetDirectoryName(dlg.FileName);
                try { p.Kho.Luu(); } catch (Exception) { }
                if (Ui.Confirm(owner, "Đã xuất:\n" + dlg.FileName + "\n\nMở file ngay?")) Ui.OpenFile(owner, dlg.FileName);
            }
        }
    }

    /// <summary>Chèn biểu đồ cột + đường (DrawingML chart) vào file .xlsx đã dựng bằng XSo.</summary>
    public static class BieuDoExcel
    {
        public class BieuDo
        {
            public string TieuDe, TieuDePhu, Trang;
            public int DongTu, DongDen;                 // vùng số liệu ở trang [Trang]: cột A đơn vị, B tháng, C tỷ lệ, D.. kế hoạch
            public readonly List<string> Ngoai = new List<string>(), Trong = new List<string>();
            public readonly List<double?> Gt = new List<double?>();
            public readonly List<bool> Dam = new List<bool>();
            public readonly List<KeyValuePair<string, List<double?>>> KeHoach = new List<KeyValuePair<string, List<double?>>>();
            public int TuCot, TuDong, DenCot, DenDong;  // neo (chỉ số từ 0)
        }

        const string NsC = "http://schemas.openxmlformats.org/drawingml/2006/chart";
        const string NsA = "http://schemas.openxmlformats.org/drawingml/2006/main";
        const string NsR = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        static string E(string s) { return TT.XSo.Esc(s ?? ""); }

        /// <param name="trang">thứ tự trang (từ 1) đặt biểu đồ</param>
        public static byte[] Them(byte[] xlsx, int trang, List<BieuDo> ds)
        {
            using (var ms = new MemoryStream())
            {
                ms.Write(xlsx, 0, xlsx.Length);
                using (var zip = new ZipArchive(ms, ZipArchiveMode.Update, true))
                {
                    string sheet = "xl/worksheets/sheet" + trang + ".xml";
                    string xml = Doc(zip, sheet);
                    xml = xml.Replace("</worksheet>", "<drawing r:id=\"rIdBd1\"/></worksheet>");
                    Ghi(zip, sheet, xml);
                    string rels = "xl/worksheets/_rels/sheet" + trang + ".xml.rels";
                    string rx = zip.GetEntry(rels) != null ? Doc(zip, rels) : "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"></Relationships>";
                    rx = rx.Replace("</Relationships>", "<Relationship Id=\"rIdBd1\" Type=\"" + NsR + "/drawing\" Target=\"../drawings/drawing1.xml\"/></Relationships>");
                    Ghi(zip, rels, rx);

                    var dr = new StringBuilder("<xdr:wsDr xmlns:xdr=\"http://schemas.openxmlformats.org/drawingml/2006/spreadsheetDrawing\" xmlns:a=\"" + NsA + "\">");
                    var drRels = new StringBuilder("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
                    var types = new StringBuilder("<Override PartName=\"/xl/drawings/drawing1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.drawing+xml\"/>");
                    for (int i = 0; i < ds.Count; i++)
                    {
                        BieuDo b = ds[i];
                        int n = i + 1;
                        dr.Append("<xdr:twoCellAnchor editAs=\"oneCell\"><xdr:from><xdr:col>").Append(b.TuCot).Append("</xdr:col><xdr:colOff>0</xdr:colOff><xdr:row>").Append(b.TuDong)
                          .Append("</xdr:row><xdr:rowOff>0</xdr:rowOff></xdr:from><xdr:to><xdr:col>").Append(b.DenCot).Append("</xdr:col><xdr:colOff>0</xdr:colOff><xdr:row>").Append(b.DenDong)
                          .Append("</xdr:row><xdr:rowOff>0</xdr:rowOff></xdr:to><xdr:graphicFrame macro=\"\"><xdr:nvGraphicFramePr><xdr:cNvPr id=\"").Append(n + 1).Append("\" name=\"Biểu đồ ").Append(n)
                          .Append("\"/><xdr:cNvGraphicFramePr/></xdr:nvGraphicFramePr><xdr:xfrm><a:off x=\"0\" y=\"0\"/><a:ext cx=\"0\" cy=\"0\"/></xdr:xfrm><a:graphic><a:graphicData uri=\"" + NsC + "\">")
                          .Append("<c:chart xmlns:c=\"" + NsC + "\" xmlns:r=\"" + NsR + "\" r:id=\"rIdC").Append(n).Append("\"/></a:graphicData></a:graphic></xdr:graphicFrame><xdr:clientData/></xdr:twoCellAnchor>");
                        drRels.Append("<Relationship Id=\"rIdC").Append(n).Append("\" Type=\"" + NsR + "/chart\" Target=\"../charts/chart").Append(n).Append(".xml\"/>");
                        types.Append("<Override PartName=\"/xl/charts/chart").Append(n).Append(".xml\" ContentType=\"application/vnd.openxmlformats-officedocument.drawingml.chart+xml\"/>");
                        Ghi(zip, "xl/charts/chart" + n + ".xml", Chart(b));
                    }
                    dr.Append("</xdr:wsDr>");
                    drRels.Append("</Relationships>");
                    Ghi(zip, "xl/drawings/drawing1.xml", dr.ToString());
                    Ghi(zip, "xl/drawings/_rels/drawing1.xml.rels", drRels.ToString());
                    string ct = Doc(zip, "[Content_Types].xml");
                    Ghi(zip, "[Content_Types].xml", ct.Replace("</Types>", types + "</Types>"));
                }
                return ms.ToArray();
            }
        }

        static string Doc(ZipArchive z, string ten)
        {
            using (var r = new StreamReader(z.GetEntry(ten).Open(), Encoding.UTF8)) return r.ReadToEnd();
        }

        static void Ghi(ZipArchive z, string ten, string noiDung)
        {
            var cu = z.GetEntry(ten);
            if (cu != null) cu.Delete();
            using (var w = new StreamWriter(z.CreateEntry(ten).Open(), new UTF8Encoding(false))) w.Write(noiDung);
        }

        static string Chu(int co, bool dam, string mau)
        {
            return "<c:txPr><a:bodyPr/><a:lstStyle/><a:p><a:pPr><a:defRPr sz=\"" + co + "\" b=\"" + (dam ? 1 : 0) + "\">" + (mau != null ? "<a:solidFill><a:srgbClr val=\"" + mau + "\"/></a:solidFill>" : "")
                + "<a:latin typeface=\"Times New Roman\"/><a:cs typeface=\"Times New Roman\"/></a:defRPr></a:pPr><a:endParaRPr lang=\"vi-VN\"/></a:p></c:txPr>";
        }

        static string Run(string t, int co, bool dam)
        {
            return "<a:p><a:pPr><a:defRPr sz=\"" + co + "\" b=\"" + (dam ? 1 : 0) + "\"/></a:pPr><a:r><a:rPr lang=\"vi-VN\" sz=\"" + co + "\" b=\"" + (dam ? 1 : 0) + "\"><a:latin typeface=\"Times New Roman\"/><a:cs typeface=\"Times New Roman\"/></a:rPr><a:t>" + E(t) + "</a:t></a:r></a:p>";
        }

        static string Ref(string trang, string cot1, string cot2, int r1, int r2)
        {
            return E(TT.XSo.ThamChieuTrang(trang) + "$" + cot1 + "$" + r1 + ":$" + cot2 + "$" + r2);
        }

        static string Cat(BieuDo b)
        {
            int n = b.Gt.Count;
            var s = new StringBuilder("<c:cat><c:multiLvlStrRef><c:f>" + Ref(b.Trang, "A", "B", b.DongTu, b.DongDen) + "</c:f><c:multiLvlStrCache><c:ptCount val=\"" + n + "\"/><c:lvl>");
            for (int i = 0; i < n; i++) s.Append("<c:pt idx=\"" + i + "\"><c:v>" + E(b.Trong[i]) + "</c:v></c:pt>");
            s.Append("</c:lvl><c:lvl>");
            for (int i = 0; i < n; i++) if (b.Ngoai[i] != null) s.Append("<c:pt idx=\"" + i + "\"><c:v>" + E(b.Ngoai[i]) + "</c:v></c:pt>");
            s.Append("</c:lvl></c:multiLvlStrCache></c:multiLvlStrRef></c:cat>");
            return s.ToString();
        }

        static string Val(string f, List<double?> v)
        {
            var s = new StringBuilder("<c:val><c:numRef><c:f>" + f + "</c:f><c:numCache><c:formatCode>0.00</c:formatCode><c:ptCount val=\"" + v.Count + "\"/>");
            for (int i = 0; i < v.Count; i++) if (v[i].HasValue) s.Append("<c:pt idx=\"" + i + "\"><c:v>" + v[i].Value.ToString("R", Inv) + "</c:v></c:pt>");
            s.Append("</c:numCache></c:numRef></c:val>");
            return s.ToString();
        }

        static string Fill(string mau)
        {
            return "<c:spPr><a:solidFill><a:srgbClr val=\"" + mau + "\"/></a:solidFill><a:ln w=\"9525\"><a:solidFill><a:srgbClr val=\"000000\"/></a:solidFill></a:ln></c:spPr>";
        }

        static string Chart(BieuDo b)
        {
            var s = new StringBuilder();
            s.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><c:chartSpace xmlns:c=\"" + NsC + "\" xmlns:a=\"" + NsA + "\" xmlns:r=\"" + NsR + "\"><c:roundedCorners val=\"0\"/><c:chart>");
            s.Append("<c:title><c:tx><c:rich><a:bodyPr/><a:lstStyle/>" + Run(b.TieuDe, 1200, true) + Run(b.TieuDePhu, 1000, true) + "</c:rich></c:tx><c:overlay val=\"0\"/></c:title><c:autoTitleDeleted val=\"0\"/>");
            s.Append("<c:plotArea><c:layout/>");
            // cột
            s.Append("<c:barChart><c:barDir val=\"col\"/><c:grouping val=\"clustered\"/><c:varyColors val=\"0\"/><c:ser><c:idx val=\"0\"/><c:order val=\"0\"/><c:tx><c:v>Tỷ lệ thất thoát (%)</c:v></c:tx>");
            s.Append(Fill("5B9BD5")).Append("<c:invertIfNegative val=\"0\"/>");
            for (int i = 0; i < b.Dam.Count; i++)
                if (b.Dam[i]) s.Append("<c:dPt><c:idx val=\"" + i + "\"/><c:invertIfNegative val=\"0\"/><c:bubble3D val=\"0\"/>" + Fill("1F3864") + "</c:dPt>");
            s.Append("<c:dLbls><c:spPr><a:noFill/><a:ln><a:noFill/></a:ln></c:spPr>" + Chu(900, true, null) + "<c:dLblPos val=\"outEnd\"/><c:showLegendKey val=\"0\"/><c:showVal val=\"1\"/><c:showCatName val=\"0\"/><c:showSerName val=\"0\"/><c:showPercent val=\"0\"/><c:showBubbleSize val=\"0\"/></c:dLbls>");
            s.Append(Cat(b)).Append(Val(Ref(b.Trang, "C", "C", b.DongTu, b.DongDen), b.Gt));
            s.Append("</c:ser><c:gapWidth val=\"0\"/><c:overlap val=\"0\"/><c:axId val=\"5001\"/><c:axId val=\"5002\"/></c:barChart>");
            // đường kế hoạch
            s.Append("<c:lineChart><c:grouping val=\"standard\"/><c:varyColors val=\"0\"/>");
            for (int j = 0; j < b.KeHoach.Count; j++)
            {
                string cot = TT.XlsxReader.TenCot(4 + j);
                s.Append("<c:ser><c:idx val=\"" + (j + 1) + "\"/><c:order val=\"" + (j + 1) + "\"/><c:tx><c:v>" + E(b.KeHoach[j].Key) + "</c:v></c:tx>");
                s.Append("<c:spPr><a:ln w=\"28575\" cap=\"rnd\"><a:solidFill><a:srgbClr val=\"FF0000\"/></a:solidFill><a:prstDash val=\"dash\"/></a:ln></c:spPr><c:marker><c:symbol val=\"none\"/></c:marker>");
                s.Append(Cat(b)).Append(Val(Ref(b.Trang, cot, cot, b.DongTu, b.DongDen), b.KeHoach[j].Value)).Append("<c:smooth val=\"0\"/></c:ser>");
            }
            s.Append("<c:marker val=\"1\"/><c:axId val=\"5001\"/><c:axId val=\"5002\"/></c:lineChart>");
            string truc = "<c:spPr><a:ln w=\"9525\"><a:solidFill><a:srgbClr val=\"000000\"/></a:solidFill></a:ln></c:spPr>";
            s.Append("<c:catAx><c:axId val=\"5001\"/><c:scaling><c:orientation val=\"minMax\"/></c:scaling><c:delete val=\"0\"/><c:axPos val=\"b\"/><c:numFmt formatCode=\"General\" sourceLinked=\"0\"/><c:majorTickMark val=\"none\"/><c:minorTickMark val=\"none\"/><c:tickLblPos val=\"low\"/>"
                + truc + Chu(800, true, null) + "<c:crossAx val=\"5002\"/><c:crosses val=\"autoZero\"/><c:auto val=\"1\"/><c:lblAlgn val=\"ctr\"/><c:lblOffset val=\"100\"/><c:noMultiLvlLbl val=\"0\"/></c:catAx>");
            s.Append("<c:valAx><c:axId val=\"5002\"/><c:scaling><c:orientation val=\"minMax\"/></c:scaling><c:delete val=\"0\"/><c:axPos val=\"l\"/>"
                + "<c:title><c:tx><c:rich><a:bodyPr rot=\"-5400000\" vert=\"horz\"/><a:lstStyle/>" + Run("TỶ LỆ THẤT THOÁT (%)", 1000, true) + "</c:rich></c:tx><c:overlay val=\"0\"/></c:title>"
                + "<c:numFmt formatCode=\"General\" sourceLinked=\"0\"/><c:majorTickMark val=\"out\"/><c:minorTickMark val=\"none\"/><c:tickLblPos val=\"nextTo\"/>" + truc + Chu(900, true, null)
                + "<c:crossAx val=\"5001\"/><c:crosses val=\"autoZero\"/><c:crossBetween val=\"between\"/></c:valAx>");
            s.Append("<c:spPr><a:noFill/><a:ln><a:noFill/></a:ln></c:spPr></c:plotArea><c:plotVisOnly val=\"1\"/><c:dispBlanksAs val=\"gap\"/></c:chart>");
            s.Append("<c:spPr><a:solidFill><a:srgbClr val=\"FFFFFF\"/></a:solidFill><a:ln w=\"12700\"><a:solidFill><a:srgbClr val=\"000000\"/></a:solidFill></a:ln></c:spPr>" + Chu(1000, false, null) + "</c:chartSpace>");
            return s.ToString();
        }
    }

    /// <summary>Vẽ 4 biểu đồ tỷ lệ thất thoát bằng GDI+ (xem trước trên màn hình, lưu ảnh) — cùng bố cục file Excel.</summary>
    public static class VeTyLeThatThoat
    {
        public static Bitmap Anh(TyLeThatThoatNam t, int rong, int cao)
        {
            var bmp = new Bitmap(rong, cao);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.White);
                var nhom = t.NhomBieuDo();
                float pad = 14, w = (rong - pad * 3) / 2f, h = (cao - pad * 3) / 2f;
                for (int i = 0; i < nhom.Count && i < 4; i++)
                    Ve(g, new RectangleF(pad + (i % 2) * (w + pad), pad + (i / 2) * (h + pad), w, h), t, nhom[i]);
            }
            return bmp;
        }

        static void Ve(Graphics g, RectangleF r, TyLeThatThoatNam t, List<TyLeThatThoatNam.Cot> nhom)
        {
            g.DrawRectangle(Pens.Black, r.X, r.Y, r.Width, r.Height);
            using (var f1 = new Font("Times New Roman", 12, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var f2 = new Font("Times New Roman", 10.5f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var fNhan = new Font("Times New Roman", 9.5f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var fTruc = new Font("Times New Roman", 10, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                var giua = new StringFormat { Alignment = StringAlignment.Center };
                g.DrawString(t.TieuDeBieuDo, f1, Brushes.Black, new RectangleF(r.X, r.Y + 8, r.Width, 16), giua);
                g.DrawString(t.TieuDePhu, f2, Brushes.Black, new RectangleF(r.X, r.Y + 24, r.Width, 14), giua);
                var cot = t.DongBieuDo();
                var gt = new List<double?>();
                foreach (var c in nhom) foreach (string d in cot) gt.Add(c.Gt[d]);
                double max = Math.Max(5, gt.Where(v => v.HasValue).Select(v => v.Value).DefaultIfEmpty(0).Max());
                foreach (var c in nhom) if (c.KeHoach.HasValue) max = Math.Max(max, c.KeHoach.Value);
                double min = Math.Min(0, gt.Where(v => v.HasValue).Select(v => v.Value).DefaultIfEmpty(0).Min());
                double buoc = max > 30 ? 5 : 5;
                max = Math.Ceiling(max / buoc) * buoc;
                if (min < 0) min = Math.Floor(min / buoc) * buoc;
                var ve = new RectangleF(r.X + 52, r.Y + 50, r.Width - 66, r.Height - 80);
                Func<double, float> Y = v => (float)(ve.Bottom - (v - min) / (max - min) * ve.Height);
                // trục
                for (double v = min; v <= max + 1e-9; v += buoc)
                {
                    float y = Y(v);
                    g.DrawLine(Pens.Black, ve.X - 4, y, ve.X, y);
                    string s = v.ToString("0", So.VN);
                    SizeF sz = g.MeasureString(s, fTruc);
                    g.DrawString(s, fTruc, Brushes.Black, ve.X - 6 - sz.Width, y - sz.Height / 2);
                }
                g.DrawLine(Pens.Black, ve.X, ve.Y, ve.X, ve.Bottom);
                g.DrawLine(Pens.Black, ve.X, Y(0), ve.Right, Y(0));
                var st = g.Save();
                g.TranslateTransform(r.X + 14, ve.Y + ve.Height / 2);
                g.RotateTransform(-90);
                g.DrawString("TỶ LỆ THẤT THOÁT (%)", fTruc, Brushes.Black, new RectangleF(-ve.Height / 2, -8, ve.Height, 16), giua);
                g.Restore(st);
                // cột
                int nCot = cot.Count;
                float wNhom = ve.Width / nhom.Count;
                float wCot = wNhom * 0.84f / nCot;
                using (var xanh = new SolidBrush(Color.FromArgb(0x5B, 0x9B, 0xD5)))
                using (var dam = new SolidBrush(Color.FromArgb(0x1F, 0x38, 0x64)))
                using (var kh = new Pen(Color.Red, 2.5f) { DashStyle = DashStyle.Dash })
                    for (int j = 0; j < nhom.Count; j++)
                    {
                        float x0 = ve.X + j * wNhom + wNhom * 0.08f;
                        for (int i = 0; i < nCot; i++)
                        {
                            double? v = nhom[j].Gt[cot[i]];
                            if (!v.HasValue) continue;
                            float y = Y(v.Value), y0 = Y(0);
                            var rc = new RectangleF(x0 + i * wCot, Math.Min(y, y0), wCot, Math.Abs(y0 - y));
                            g.FillRectangle(cot[i] == "2+3" ? dam : xanh, rc);
                            g.DrawRectangle(Pens.Black, rc.X, rc.Y, rc.Width, rc.Height);
                            string s = Math.Round(v.Value, 2).ToString("0.##", So.VN);
                            SizeF sz = g.MeasureString(s, fNhan);
                            g.DrawString(s, fNhan, Brushes.Black, rc.X + wCot / 2 - sz.Width / 2, v.Value >= 0 ? rc.Y - sz.Height : rc.Bottom);
                        }
                        if (nhom[j].KeHoach.HasValue)
                        {
                            float y = Y(nhom[j].KeHoach.Value);
                            g.DrawLine(kh, x0 + wCot / 2, y, x0 + (nCot - 0.5f) * wCot, y);
                        }
                        g.DrawString(nhom[j].Ten, fTruc, Brushes.Black, new RectangleF(ve.X + j * wNhom, ve.Bottom + 6, wNhom, 16), giua);
                    }
            }
        }
    }

    /// <summary>Cửa sổ xem trước 4 biểu đồ, xuất Excel (biểu đồ sửa được) hoặc lưu ảnh.</summary>
    class XemBieuDoTltt : Form
    {
        public static void Hien(IWin32Window owner, PhienLam p, int nam)
        {
            var t = TyLeThatThoatNam.Tinh(p, nam);
            using (var f = new XemBieuDoTltt(p, t)) f.ShowDialog(owner);
        }

        XemBieuDoTltt(PhienLam p, TyLeThatThoatNam t)
        {
            Text = "Xem trước - Biểu đồ tỷ lệ thất thoát năm " + t.Nam;
            Font = Ui.Base;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(Ui.S(1300), Ui.S(860));
            WindowState = FormWindowState.Maximized;
            ShowInTaskbar = false;
            var anh = VeTyLeThatThoat.Anh(t, 1500, 940);
            var khung = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.FromArgb(0xE5, 0xE8, 0xEC) };
            khung.Controls.Add(new PictureBox { Image = anh, SizeMode = PictureBoxSizeMode.AutoSize, Location = new Point(Ui.S(12), Ui.S(12)) });
            var nut = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = Ui.Pad(10, 8, 10, 8) };
            var bX = Ui.MakeButton("Xuất Excel…", true);
            bX.Click += (s, e) => XuatTyLeThatThoat.LuuBytes(this, p, () => XuatTyLeThatThoat.FileBieuDo(t), XuatTyLeThatThoat.TenFileBieuDo(t.Nam));
            var bA = Ui.MakeButton("Lưu ảnh…", false);
            bA.Click += (s, e) =>
            {
                using (var d = new SaveFileDialog { Filter = "Ảnh PNG (*.png)|*.png", FileName = XuatTyLeThatThoat.TenFileBieuDo(t.Nam) + ".png" })
                    if (d.ShowDialog(this) == DialogResult.OK) anh.Save(d.FileName, System.Drawing.Imaging.ImageFormat.Png);
            };
            var bD = Ui.MakeButton("Đóng", false);
            bD.Click += (s, e) => Close();
            nut.Controls.Add(bX); nut.Controls.Add(bA); nut.Controls.Add(bD);
            nut.Controls.Add(Ui.MakeLabel("   File Excel có 4 biểu đồ cột sửa được (đường kế hoạch đỏ nét đứt) và trang số liệu nguồn.", Ui.Small, Ui.Muted));
            Controls.Add(khung);
            Controls.Add(nut);
        }
    }
}
