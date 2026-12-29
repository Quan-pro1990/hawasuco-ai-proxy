using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Serialization;

namespace TinhLuong
{
    /// <summary>
    /// Đọc / ghi DuLieu\luong.xml cạnh file .exe (không ghi được thì dùng thư mục AppData của người dùng).
    /// Ghi ra file tạm rồi mới thay file chính; bản trước giữ thành .bak; mỗi ngày giữ 1 bản trong SaoLuu.
    /// </summary>
    public class KhoDuLieu
    {
        public readonly string ThuMuc;
        public DuLieu DuLieu;
        public string DuongDan { get { return Path.Combine(ThuMuc, "luong.xml"); } }

        public KhoDuLieu(string thuMuc)
        {
            ThuMuc = thuMuc;
            Directory.CreateDirectory(thuMuc);
            Doc();
        }

        public static KhoDuLieu Mo()
        {
            string canh = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DuLieu");
            string rieng = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TinhLuong");
            return new KhoDuLieu(GhiDuoc(canh) ? canh : rieng);
        }

        static bool GhiDuoc(string thuMuc)
        {
            try
            {
                Directory.CreateDirectory(thuMuc);
                string f = Path.Combine(thuMuc, "~thu.tmp");
                File.WriteAllText(f, "");
                File.Delete(f);
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        void Doc()
        {
            string bak = DuongDan + ".bak";
            if (File.Exists(DuongDan))
            {
                try { DuLieu = DocFile(DuongDan); }
                catch (InvalidOperationException)
                {
                    if (!File.Exists(bak)) throw;
                    DuLieu = DocFile(bak);
                    File.Copy(DuongDan, DuongDan + ".hong-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"), true);
                }
            }
            else if (File.Exists(bak)) DuLieu = DocFile(bak);
            else DuLieu = new DuLieu();
            if (DuLieu.Luat.Count == 0) DuLieu.Luat = MucLuat.MacDinh();
        }

        public static DuLieu DocFile(string f)
        {
            using (var r = XmlReader.Create(f)) return (DuLieu)new XmlSerializer(typeof(DuLieu)).Deserialize(r);
        }

        public static void GhiFile(string f, DuLieu dl)
        {
            using (var w = XmlWriter.Create(f, new XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(false) }))
                new XmlSerializer(typeof(DuLieu)).Serialize(w, dl);
        }

        public void Luu()
        {
            string tmp = DuongDan + ".tmp";
            GhiFile(tmp, DuLieu);
            if (File.Exists(DuongDan))
            {
                SaoLuuNgay();
                File.Copy(DuongDan, DuongDan + ".bak", true);
                File.Delete(DuongDan);
            }
            File.Move(tmp, DuongDan);
        }

        void SaoLuuNgay()
        {
            try
            {
                string dir = Path.Combine(ThuMuc, "SaoLuu");
                Directory.CreateDirectory(dir);
                string f = Path.Combine(dir, "luong_" + DateTime.Now.ToString("yyyy-MM-dd") + ".xml");
                if (File.Exists(f)) return;
                File.Copy(DuongDan, f);
                foreach (string cu in Directory.GetFiles(dir, "luong_????-??-??.xml").OrderByDescending(x => x).Skip(60)) File.Delete(cu);
            }
            catch (IOException) { }                      // không sao lưu được thì vẫn phải lưu file chính
            catch (UnauthorizedAccessException) { }
        }
    }
}
