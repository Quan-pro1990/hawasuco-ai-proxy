using System;
using System.Threading;
using System.Windows.Forms;

namespace TinhLuong
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            // 2 cửa sổ cùng ghi 1 file thì bản lưu sau đè mất bản trước: chỉ cho mở 1.
            bool moi;
            using (var mutex = new Mutex(true, "TinhLuong_SingleInstance", out moi))
            {
                if (!moi)
                {
                    MessageBox.Show("Phần mềm đang mở rồi.", UngDung.Ten, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (s, e) =>
                    MessageBox.Show("Đã xảy ra lỗi:\n\n" + e.Exception.Message, UngDung.Ten, MessageBoxButtons.OK, MessageBoxIcon.Error);
                KhoDuLieu kho;
                try { kho = KhoDuLieu.Mo(); }
                catch (Exception ex)
                {
                    MessageBox.Show("Không mở được dữ liệu:\n\n" + ex.Message, UngDung.Ten, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                MainForm f;
                do
                {
                    f = new MainForm(kho);
                    Application.Run(f);
                } while (f.MoLai);
                GC.KeepAlive(mutex);
            }
        }
    }
}
