using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace TaiNhanh
{
    static class TenTepTai
    {
        static readonly HashSet<string> tenCam = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            "CON","PRN","AUX","NUL","COM1","COM2","COM3","COM4","COM5","COM6","COM7","COM8","COM9",
            "LPT1","LPT2","LPT3","LPT4","LPT5","LPT6","LPT7","LPT8","LPT9" };

        static readonly Dictionary<string, string> duoiTheoMime = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
            {"video/mp4","mp4"},{"video/webm","webm"},{"video/x-matroska","mkv"},{"video/quicktime","mov"},{"video/x-flv","flv"},
            {"audio/mpeg","mp3"},{"audio/mp4","m4a"},{"audio/ogg","ogg"},{"audio/wav","wav"},{"audio/webm","webm"},{"audio/flac","flac"},
            {"application/pdf","pdf"},{"application/zip","zip"},{"application/x-zip-compressed","zip"},{"application/x-7z-compressed","7z"},
            {"application/vnd.rar","rar"},{"application/x-rar-compressed","rar"},{"application/x-msdownload","exe"},{"application/x-msi","msi"},
            {"application/vnd.android.package-archive","apk"},{"image/jpeg","jpg"},{"image/png","png"},{"image/gif","gif"},{"image/webp","webp"},
            {"application/msword","doc"},{"application/vnd.ms-excel","xls"},{"text/plain","txt"},{"text/csv","csv"},{"text/html","html"},
            {"application/vnd.openxmlformats-officedocument.wordprocessingml.document","docx"},
            {"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet","xlsx"},
            {"application/vnd.openxmlformats-officedocument.presentationml.presentation","pptx"} };

        /// <summary>Bỏ đường dẫn, ký tự cấm và tên dành riêng của Windows: tên do máy chủ gửi không đáng tin.</summary>
        public static string LamSach(string ten)
        {
            if (ten == null) return "";
            int i = ten.LastIndexOfAny(new[] { '/', '\\' });
            if (i >= 0) ten = ten.Substring(i + 1);
            var sb = new StringBuilder();
            foreach (char c in ten)
            {
                // Ký tự đảo chiều chữ dùng để giả đuôi tệp (vd "anh‮gpj.exe").
                if (c < 32 || c == 127 || (c >= '\u202A' && c <= '\u202E') || (c >= '\u2066' && c <= '\u2069') || c == '\u200E' || c == '\u200F') continue;
                sb.Append("<>:\"|?*".IndexOf(c) >= 0 ? '_' : c);
            }
            ten = sb.ToString().Trim().TrimEnd('.', ' ');
            if (ten.Length > 150)
            {
                string d = Path.GetExtension(ten);
                if (d.Length > 15) d = "";
                ten = ten.Substring(0, 150 - d.Length).TrimEnd('.', ' ') + d;
            }
            if (tenCam.Contains(ten.Split('.')[0].Trim())) ten = "_" + ten;
            return ten;
        }

        public static string TuUrl(string url)
        {
            Uri u;
            if (!Uri.TryCreate(url, UriKind.Absolute, out u)) return "";
            string p = u.AbsolutePath;
            p = p.Substring(p.LastIndexOf('/') + 1);
            try { p = Uri.UnescapeDataString(p); } catch (UriFormatException) { }
            return LamSach(p);
        }

        public static string TuContentDisposition(string cd)
        {
            if (string.IsNullOrEmpty(cd)) return "";
            Match m = Regex.Match(cd, @"filename\*\s*=\s*([\w-]+)'[^']*'([^;\s]+)", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                try
                {
                    if (m.Groups[1].Value.Equals("utf-8", StringComparison.OrdinalIgnoreCase))
                        return LamSach(Uri.UnescapeDataString(m.Groups[2].Value.Trim('"')));
                }
                catch (UriFormatException) { }
            }
            m = Regex.Match(cd, "filename\\s*=\\s*(?:\"((?:\\\\.|[^\"\\\\])*)\"|([^;]+))", RegexOptions.IgnoreCase);
            if (!m.Success) return "";
            string ten = m.Groups[1].Success ? Regex.Replace(m.Groups[1].Value, @"\\(.)", "$1") : m.Groups[2].Value.Trim();
            return LamSach(SuaUtf8(ten));
        }

        /// <summary>.NET đọc header theo Latin-1; nhiều máy chủ gửi thẳng UTF-8 nên phải đổi lại.</summary>
        static string SuaUtf8(string s)
        {
            if (s.All(c => c < 128) || s.Any(c => c > 255)) return s;
            try { return new UTF8Encoding(false, true).GetString(Encoding.GetEncoding(28591).GetBytes(s)); }
            catch (ArgumentException) { return s; }
        }

        public static string ThemDuoi(string ten, string mime)
        {
            if (string.IsNullOrEmpty(ten)) ten = "tai-xuong";
            string d;
            string m = (mime ?? "").Split(';')[0].Trim();
            if (!Regex.IsMatch(ten, @"\.\w{1,10}$") && duoiTheoMime.TryGetValue(m, out d)) ten += "." + d;
            return ten;
        }

        /// <summary>Tên chưa có trên đĩa và chưa bị tệp khác giữ: "a.zip" -> "a (2).zip".</summary>
        public static string KhongTrung(string thuMuc, string ten, Func<string, bool> daGiu)
        {
            string goc = Path.GetFileNameWithoutExtension(ten), duoi = Path.GetExtension(ten), kq = ten;
            for (int i = 2; File.Exists(Path.Combine(thuMuc, kq)) || Directory.Exists(Path.Combine(thuMuc, kq)) || (daGiu != null && daGiu(Path.Combine(thuMuc, kq))); i++)
                kq = goc + " (" + i + ")" + duoi;
            return kq;
        }
    }
}
