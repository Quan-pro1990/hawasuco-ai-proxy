# TaiNhanh – phần mềm tải tệp, tự bắt link từ trình duyệt

Chạy trên Windows 10/11, không cần quyền quản trị. Tệp cài: `TaiNhanh-Setup.exe`.

## Cài đặt

1. Chạy `TaiNhanh-Setup.exe`. Tệp chưa có chữ ký số nên Windows có thể hiện "Windows protected your PC": bấm **More info → Run anyway**.
2. Cài xong, cửa sổ **Gắn tiện ích vào trình duyệt** tự mở. Với Chrome, Edge, Cốc Cốc, Brave, làm một lần cho mỗi trình duyệt:
   - mở trang tiện ích (`chrome://extensions`, `edge://extensions`…), bật **Chế độ dành cho nhà phát triển**;
   - bấm **Tải tiện ích đã giải nén**, chọn thư mục `%LOCALAPPDATA%\Programs\TaiNhanh\TienIch\chrome`.
3. Firefox bản thường chỉ nhận tiện ích đã ký. Khi chưa ký, phải gắn tạm qua `about:debugging` và gắn lại sau mỗi lần mở Firefox.

Trình duyệt không cho phần mềm ngoài tự gắn tiện ích. Muốn bỏ bước 2 thì phải đưa tiện ích lên Chrome Web Store / Edge Add-ons / addons.mozilla.org. Mã tiện ích trên cửa hàng sẽ khác, khi đó sửa `IdChrome` trong `src/KetNoi.cs`.

## Dùng

- **Tệp:** bấm link tải như bình thường, TaiNhanh tự nhận. Muốn tải ngay không hỏi: *Cài đặt → bỏ chọn "Hỏi trước khi tải"*.
- **Video:** phát video, nút **⬇ Tải video** hiện trên trình phát. Danh sách đầy đủ nằm ở biểu tượng TaiNhanh trên thanh công cụ.
- **Cả trang:** chuột phải → *Tải tất cả link trong trang bằng TaiNhanh*.
- Đóng cửa sổ thì phần mềm vẫn chạy ở khay hệ thống. Thoát hẳn: chuột phải biểu tượng ở khay → *Thoát*.

## Không tải được

- YouTube, Netflix và các trang dùng DRM hoặc cách phát riêng; luồng DASH (`.mpd`).
- Video HLS tách riêng hình và tiếng, buổi phát trực tiếp.
- Tệp sinh ra từ biểu mẫu (POST) hoặc `blob:`, và cửa sổ ẩn danh: để trình duyệt tự tải.

## Build và kiểm thử

- Linux: `./build.sh`. Windows: `build.ps1` (cần NSIS 3 để đóng gói).
- `kiemthu/KiemThuLoi.cs` thử lõi tải, `kiemthu/dau-cuoi.js` thử trọn vòng với Chromium; cả hai dùng máy chủ giả lập `kiemthu/maychu.js`.
