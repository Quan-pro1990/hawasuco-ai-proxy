using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ToolkitIT
{
    /// <summary>1 bản Windows trong tệp .wim / .esd (vd Windows 11 Pro).</summary>
    public class BanWindows
    {
        public int Index;
        public string Ten;
        public long KichThuoc;

        public override string ToString()
        {
            return Index + ". " + Ten + (KichThuoc > 0 ? "  (" + HeThong.Gb(KichThuoc) + " khi bung)" : "");
        }
    }

    /// <summary>Bung Windows từ tệp ghost / bộ cài: đọc bản Windows trong .wim / .esd / .iso, chép từ ISO, bung trực tiếp bằng DISM.</summary>
    static class BungWindows
    {
        public static bool LaWim(string tep)
        {
            string d = Path.GetExtension(tep ?? "").ToLowerInvariant();
            return d == ".wim" || d == ".esd" || d == ".iso";
        }

        const string TIM_WIM_TRONG_ISO =
            "$img = Mount-DiskImage -ImagePath $iso -PassThru\r\n" +
            "Start-Sleep -Seconds 2\r\n" +
            "$o = [string]($img | Get-Volume).DriveLetter + ':\\sources\\'\r\n" +
            "$anh = @(($o + 'install.wim'), ($o + 'install.esd')) | Where-Object { Test-Path $_ } | Select-Object -First 1\r\n" +
            "if (-not $anh) { throw 'ISO không có sources\\install.wim hoặc install.esd (không phải bộ cài Windows, hoặc install.swm chia nhỏ).' }\r\n";

        /// <summary>Các bản Windows trong tệp; tepWim trả về đường dẫn install.wim / .esd thật (với ISO là đường dẫn bên trong ISO).</summary>
        public static List<BanWindows> DocBan(string tep, out string loi)
        {
            loi = null;
            bool iso = tep.EndsWith(".iso", StringComparison.OrdinalIgnoreCase);
            string ps =
                "$ErrorActionPreference = 'Stop'\r\n" +
                "$iso = " + HeThong.Ps(iso ? tep : "") + "; $anh = " + HeThong.Ps(iso ? "" : tep) + "; $img = $null\r\n" +
                "try {\r\n" +
                (iso ? TIM_WIM_TRONG_ISO : "") +
                "  Get-WindowsImage -ImagePath $anh | ForEach-Object { Write-Output ('@@' + $_.ImageIndex + '|' + $_.ImageName + '|' + $_.ImageSize) }\r\n" +
                "} catch { Write-Output ('@@LOI|' + $_.Exception.Message) }\r\n" +
                "finally { if ($img) { Dismount-DiskImage -ImagePath $iso | Out-Null } }";
            var kq = new List<BanWindows>();
            foreach (string dong in HeThong.KetQuaPS(ps, 120000).Split('\n'))
            {
                string d = dong.Trim();
                if (!d.StartsWith("@@")) continue;
                string[] p = d.Substring(2).Split(new[] { '|' }, 3);
                if (p[0] == "LOI") { loi = p.Length > 1 ? p[1] : "lỗi không rõ"; continue; }
                int i;
                long kt;
                if (p.Length < 3 || !int.TryParse(p[0], out i)) continue;
                long.TryParse(p[2], out kt);
                kq.Add(new BanWindows { Index = i, Ten = p[1], KichThuoc = kt });
            }
            if (kq.Count == 0 && loi == null) loi = "Không đọc được bản Windows nào trong tệp.";
            return kq;
        }

        /// <summary>Chép install.wim / .esd từ ISO ra phân vùng khác (WinPE không gắn được ISO). Trả về đường dẫn tệp đã chép.</summary>
        public static string ChepTuIso(NhatKy log, string iso, string chuDich)
        {
            var duLieu = new List<string>();
            string thuMuc = chuDich + ":\\ITTK_Win";
            int ma = HeThong.ChayPS(log,
                "$ErrorActionPreference = 'Stop'\r\n" +
                "$iso = " + HeThong.Ps(iso) + "; $img = $null\r\n" +
                "try {\r\n" + TIM_WIM_TRONG_ISO +
                "  New-Item -ItemType Directory -Force -Path " + HeThong.Ps(thuMuc) + " | Out-Null\r\n" +
                "  $dich = Join-Path " + HeThong.Ps(thuMuc) + " (Split-Path $anh -Leaf)\r\n" +
                "  Write-Output ('Chép ' + (Split-Path $anh -Leaf) + ' (' + [math]::Round((Get-Item $anh).Length / 1GB, 1) + ' GB) ra ' + $dich + '...')\r\n" +
                "  Copy-Item -LiteralPath $anh -Destination $dich -Force\r\n" +
                "  Write-Output ('@@' + $dich)\r\n" +
                "} finally { if ($img) { Dismount-DiskImage -ImagePath $iso | Out-Null } }", duLieu);
            if (ma != 0 || duLieu.Count == 0) throw new LoiTacVu("Không chép được bộ cài từ ISO.");
            return duLieu[duLieu.Count - 1];
        }

        /// <summary>
        /// Bung .wim / .esd / .iso vào phân vùng KHÁC ổ Windows đang chạy, ngay trong Windows (không khởi động lại):
        /// định dạng → DISM bung → nạp driver máy này (nếu chọn) → thêm mục khởi động (Windows hiện tại vẫn là mặc định).
        /// </summary>
        public static void BungTrongWindows(NhatKy log, string tep, int index, PhanVung dich, bool giuDriver)
        {
            if (dich.LaWindows || (dich.Chu + ":").Equals(WinPE.OHeThong, StringComparison.OrdinalIgnoreCase))
                throw new LoiTacVu("Không bung trực tiếp vào ổ Windows đang chạy — phải qua WinPE.");
            if (WinPE.DangMaHoa(dich.Chu + ":")) throw new LoiTacVu("Ổ " + dich.Chu + ": đang mã hóa BitLocker — tắt BitLocker trước.");
            bool iso = tep.EndsWith(".iso", StringComparison.OrdinalIgnoreCase);
            string thuDriver = giuDriver ? Path.Combine(HeThong.ThuMucTam, "Driver_" + DateTime.Now.ToString("yyyyMMddHHmmss")) : "";
            int ma = HeThong.ChayPS(log, ScriptBungTrongWindows(iso ? tep : "", iso ? "" : tep, index, dich.Chu, thuDriver));
            if (ma != 0) throw new LoiTacVu("Bung Windows không thành công (xem lỗi ở trên).");
        }

        public static string ScriptBungTrongWindows(string iso, string anh, int index, string chu, string thuDriver)
        {
            return
                "$ErrorActionPreference = 'Stop'\r\n" +
                "$iso = " + HeThong.Ps(iso) + "; $anh = " + HeThong.Ps(anh) + "; $index = " + index + "; $chu = " + HeThong.Ps(chu) +
                "; $drv = " + HeThong.Ps(thuDriver) + "; $img = $null\r\n" +
                "try {\r\n" +
                "  if ($iso) {\r\n" + TIM_WIM_TRONG_ISO + "  }\r\n" +
                "  if ($drv) {\r\n" +
                "    Write-Output 'Sao lưu driver của máy này...'\r\n" +
                "    New-Item -ItemType Directory -Force -Path $drv | Out-Null\r\n" +
                "    pnputil /export-driver * $drv | Out-Null\r\n" +
                "  }\r\n" +
                "  Write-Output ('Định dạng ổ ' + $chu + ': (NTFS, nhãn Windows)...')\r\n" +
                "  Format-Volume -DriveLetter $chu -FileSystem NTFS -NewFileSystemLabel 'Windows' -Force -Confirm:$false | Out-Null\r\n" +
                "  Write-Output 'Bung Windows bằng DISM (5–20 phút)...'\r\n" +
                "  & dism.exe /Apply-Image ('/ImageFile:' + $anh) ('/Index:' + $index) ('/ApplyDir:' + $chu + ':\\')\r\n" +
                "  if ($LASTEXITCODE -ne 0) { throw ('DISM bung lỗi, mã ' + $LASTEXITCODE) }\r\n" +
                "  if ($drv) {\r\n" +
                "    Write-Output 'Nạp driver của máy này vào Windows mới...'\r\n" +
                "    & dism.exe ('/Image:' + $chu + ':\\') /Add-Driver ('/Driver:' + $drv) /Recurse\r\n" +
                "    Remove-Item -LiteralPath $drv -Recurse -Force -ErrorAction SilentlyContinue\r\n" +
                "  }\r\n" +
                "  $ten = 'Windows (' + $chu + ':) - IT Toolkit'\r\n" +
                "  $kq = (& bcdedit.exe /copy '{current}' /d $ten) -join ' '\r\n" +
                "  $g = [regex]::Match($kq, '\\{[0-9a-fA-F-]{36}\\}').Value\r\n" +
                "  if (-not $g) { throw ('Không tạo được mục khởi động: ' + $kq) }\r\n" +
                "  & bcdedit.exe /set $g device ('partition=' + $chu + ':') | Out-Null\r\n" +
                "  & bcdedit.exe /set $g osdevice ('partition=' + $chu + ':') | Out-Null\r\n" +
                "  & bcdedit.exe /timeout 10 | Out-Null\r\n" +
                "  Write-Output ('Xong: đã thêm \"' + $ten + '\" vào menu khởi động. Windows hiện tại vẫn là mặc định — chọn Windows mới khi bật máy.')\r\n" +
                "} finally { if ($img) { Dismount-DiskImage -ImagePath $iso | Out-Null } }";
        }
    }
}
