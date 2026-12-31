using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml;
using TT = ThatThoatNuoc;

namespace BaoCaoSXKD
{
    /// <summary>
    /// Đọc file Excel nhị phân .xlsb (zip + bản ghi BIFF12) không cần Excel: tên trang và giá trị ô
    /// (số, chữ, kết quả công thức). Không đọc công thức. Kết quả cùng dạng với XlsxReader
    /// (dòng, cột đánh số từ 1).
    /// </summary>
    public static class XlsbReader
    {
        // Mã bản ghi (MS-XLSB 2.3.2)
        const int BrtRowHdr = 0, BrtCellBlank = 1, BrtCellRk = 2, BrtCellError = 3, BrtCellBool = 4,
                  BrtCellReal = 5, BrtCellSt = 6, BrtCellIsst = 7, BrtFmlaString = 8, BrtFmlaNum = 9,
                  BrtFmlaBool = 10, BrtFmlaError = 11, BrtSSTItem = 19, BrtBundleSh = 156;

        /// <summary>Đọc .xlsb hoặc .xlsx/.xlsm tuỳ đuôi file.</summary>
        public static List<TT.TrangXls> DocExcel(string path)
        {
            if (string.Equals(Path.GetExtension(path), ".xlsb", StringComparison.OrdinalIgnoreCase)) return Doc(path);
            if (string.Equals(Path.GetExtension(path), ".xls", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("File .xls (Excel 97-2003) chưa đọc được. Mở bằng Excel rồi \"Lưu thành\" .xlsx hoặc .xlsb.");
            return TT.XlsxReader.Doc(path);
        }

        public static List<TT.TrangXls> Doc(string path)
        {
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Read))
            {
                byte[] wb = TaiPhan(zip, "xl/workbook.bin");
                if (wb == null) throw new InvalidDataException("File không phải Excel .xlsb hợp lệ");
                var shared = DocChuoiChung(TaiPhan(zip, "xl/sharedStrings.bin"));
                var rels = DocQuanHe(zip, "xl/_rels/workbook.bin.rels");
                var result = new List<TT.TrangXls>();
                foreach (var r in new DocBanGhi(wb).TatCa())
                {
                    if (r.Ma != BrtBundleSh) continue;
                    var b = new DocByte(r.Du);
                    b.U32(); b.U32();                       // hsState, iTabID
                    string rid = b.ChuoiCoTheRong();
                    string ten = b.Chuoi();
                    string target;
                    if (rid == null || !rels.TryGetValue(rid, out target)) continue;   // trang biểu đồ, macro...
                    string part = target.StartsWith("/") ? target.Substring(1) : "xl/" + target;
                    byte[] data = TaiPhan(zip, part);
                    if (data == null) continue;
                    var trang = new TT.TrangXls { Ten = ten };
                    DocTrang(data, shared, trang);
                    result.Add(trang);
                }
                return result;
            }
        }

        static void DocTrang(byte[] data, List<string> shared, TT.TrangXls trang)
        {
            int dong = 0;   // 0-based
            foreach (var r in new DocBanGhi(data).TatCa())
            {
                if (r.Ma == BrtRowHdr)
                {
                    var h = new DocByte(r.Du);
                    dong = (int)h.U32();
                    if (r.Du.Length >= 12)
                    {
                        h.U32(); h.U16();                                       // ixfe, miyRw
                        if (((h.U16() >> 12) & 1) != 0) trang.DongAn.Add(dong + 1); // fDyZero: dòng ẩn
                    }
                    continue;
                }
                if (r.Ma < BrtCellBlank || r.Ma > BrtFmlaError || r.Du.Length < 8) continue;
                var b = new DocByte(r.Du);
                int cot = (int)b.U32();
                b.U32();                                                        // kiểu định dạng + cờ
                var o = new TT.OXls();
                switch (r.Ma)
                {
                    case BrtCellBlank: continue;
                    case BrtCellRk: o.Number = DocRk(b.U32()); break;
                    case BrtCellReal:
                    case BrtFmlaNum: o.Number = b.F64(); break;
                    case BrtCellSt:
                    case BrtFmlaString: o.Text = b.Chuoi(); break;
                    case BrtCellIsst:
                        {
                            uint i = b.U32();
                            o.Text = i < shared.Count ? shared[(int)i] : "";
                            break;
                        }
                    case BrtCellBool:
                    case BrtFmlaBool: o.Text = b.U8() != 0 ? "TRUE" : "FALSE"; break;
                    case BrtCellError:
                    case BrtFmlaError: o.Text = TenLoi(b.U8()); break;
                }
                trang.Dat(dong + 1, cot + 1, o);
            }
        }

        static double DocRk(uint rk)
        {
            double v;
            if ((rk & 2) != 0) v = (int)rk >> 2;
            else v = BitConverter.Int64BitsToDouble((long)(rk & 0xFFFFFFFC) << 32);
            if ((rk & 1) != 0) v /= 100;
            return v;
        }

        static string TenLoi(int ma)
        {
            switch (ma)
            {
                case 0x00: return "#NULL!";
                case 0x07: return "#DIV/0!";
                case 0x0F: return "#VALUE!";
                case 0x17: return "#REF!";
                case 0x1D: return "#NAME?";
                case 0x24: return "#NUM!";
                case 0x2A: return "#N/A";
                default: return "#ERR";
            }
        }

        static List<string> DocChuoiChung(byte[] data)
        {
            var list = new List<string>();
            if (data == null) return list;
            foreach (var r in new DocBanGhi(data).TatCa())
            {
                if (r.Ma != BrtSSTItem) continue;
                var b = new DocByte(r.Du);
                b.U8();                         // cờ chữ định dạng / phiên âm (bỏ qua, chỉ lấy chữ)
                list.Add(b.Chuoi());
            }
            return list;
        }

        static byte[] TaiPhan(ZipArchive zip, string name)
        {
            ZipArchiveEntry e = zip.GetEntry(name);
            if (e == null) return null;
            using (Stream s = e.Open())
            using (var ms = new MemoryStream())
            {
                s.CopyTo(ms);
                return ms.ToArray();
            }
        }

        static Dictionary<string, string> DocQuanHe(ZipArchive zip, string name)
        {
            var d = new Dictionary<string, string>();
            ZipArchiveEntry e = zip.GetEntry(name);
            if (e == null) return d;
            var doc = new XmlDocument();
            using (Stream s = e.Open()) doc.Load(s);
            foreach (XmlElement r in doc.GetElementsByTagName("Relationship"))
                d[r.GetAttribute("Id")] = r.GetAttribute("Target");
            return d;
        }

        struct BanGhi
        {
            public int Ma;
            public byte[] Du;
        }

        /// <summary>Tách luồng bản ghi: mã (1–2 byte) và độ dài (1–4 byte), mỗi byte 7 bit, bit cao = còn tiếp.</summary>
        class DocBanGhi
        {
            readonly byte[] d;
            int p;
            public DocBanGhi(byte[] data) { d = data; }

            public IEnumerable<BanGhi> TatCa()
            {
                while (p < d.Length)
                {
                    int ma = 0;
                    for (int i = 0; i < 2 && p < d.Length; i++)
                    {
                        byte x = d[p++];
                        ma |= x << (8 * i);
                        if ((x & 0x80) == 0) break;
                    }
                    // Mã giữ nguyên bit cao theo đặc tả; bỏ bit đó để ra số hiệu bản ghi.
                    ma = (ma & 0x7F) | ((ma >> 8 & 0x7F) << 7);
                    int len = 0;
                    for (int i = 0; i < 4 && p < d.Length; i++)
                    {
                        byte x = d[p++];
                        len |= (x & 0x7F) << (7 * i);
                        if ((x & 0x80) == 0) break;
                    }
                    if (len < 0 || p + len > d.Length) yield break;
                    var du = new byte[len];
                    Buffer.BlockCopy(d, p, du, 0, len);
                    p += len;
                    yield return new BanGhi { Ma = ma, Du = du };
                }
            }
        }

        class DocByte
        {
            readonly byte[] d;
            int p;
            public DocByte(byte[] data) { d = data; }

            void Can(int n) { if (p + n > d.Length) throw new InvalidDataException("Bản ghi .xlsb bị cắt"); }
            public int U8() { Can(1); return d[p++]; }
            public int U16() { Can(2); int v = BitConverter.ToUInt16(d, p); p += 2; return v; }
            public uint U32() { Can(4); uint v = BitConverter.ToUInt32(d, p); p += 4; return v; }
            public double F64() { Can(8); double v = BitConverter.ToDouble(d, p); p += 8; return v; }

            public string Chuoi()
            {
                uint n = U32();
                if (n > 32767) throw new InvalidDataException("Chuỗi .xlsb quá dài");
                Can((int)n * 2);
                string s = Encoding.Unicode.GetString(d, p, (int)n * 2);
                p += (int)n * 2;
                return s;
            }

            public string ChuoiCoTheRong()
            {
                Can(4);
                if (BitConverter.ToUInt32(d, p) == 0xFFFFFFFF) { p += 4; return null; }
                return Chuoi();
            }
        }
    }
}
