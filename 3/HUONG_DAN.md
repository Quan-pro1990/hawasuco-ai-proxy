# Phần mềm Báo cáo sản xuất kinh doanh (SXKD)

Nhập số liệu SXKD hằng tháng của từng đơn vị → phần mềm tự cộng toàn công ty, tính các chỉ tiêu
công thức (định mức điện, giá bán bình quân, tỷ lệ thu tiền…), lũy kế, so tháng trước / cùng kỳ năm trước /
kế hoạch năm, vẽ biểu đồ và xuất báo cáo Excel. Cách tổ chức giống phần mềm Thất thoát nước:
**Danh mục chỉ tiêu → Nhập liệu → Tổng hợp → Biểu đồ → Xuất báo cáo**.

Mở phần mềm: chạy `BaoCaoSXKD.exe` (không cần cài đặt; dùng .NET Framework 4.8 có sẵn trên Windows 10/11).

## Biên dịch

Chạy `build.bat` trong thư mục `3`. File `BaoCaoSXKD.exe` được tạo ngay trong thư mục `3`.
Phần mềm dùng chung mã của phần mềm Thất thoát nước (`2/src`: đọc file dữ liệu, bộ tính thất thoát,
đọc/ghi Excel), nên phải giữ nguyên hai thư mục `2` và `3` cạnh nhau khi biên dịch.

Kiểm tra nhanh không cần mở giao diện:

```
BaoCaoSXKD.exe --tu-kiem-tra [đường dẫn thatthoat.xml] [thư mục xuất thử]
```

## Giả định tạm (sẽ sửa khi có file `SO LIEU BAO CAO SXKD T11.done.xlsb`)

Phần mềm được dựng trước khi đọc được file báo cáo SXKD tháng 11, nên một số điểm là giả định:

1. **Danh mục chỉ tiêu là bản nháp** (nhóm A Sản xuất, B Kinh doanh, C Kỹ thuật, D Tài chính - Lao động, khoảng 25 chỉ tiêu).
   Tất cả sửa được trong trang **Danh mục chỉ tiêu** mà không cần sửa mã; khi có file mẫu sẽ thay bằng đúng danh mục thật.
2. **Đơn vị báo số là 6 đội cấp nước** (Đội 1 … Đội 6), khớp với 6 đội trong phần mềm Thất thoát nước.
   Thêm / đổi tên / ngừng đơn vị trong tab **Đơn vị**.
3. **Là phần mềm riêng** (`BaoCaoSXKD.exe`, dữ liệu `DuLieu\sxkd.xml`), không gộp vào phần mềm Thất thoát nước.
4. **Một người nhập cho tất cả đơn vị** qua bảng "tất cả đơn vị" (dán được từ Excel). Chưa có phân quyền theo đơn vị.
5. **Chưa có chế độ máy chủ IIS / điện thoại** như phần mềm Thất thoát nước (để giai đoạn sau).
6. **In ấn qua file Excel xuất ra** (đã đặt khổ A4 ngang, lặp dòng tiêu đề).
7. Nhập từ Excel đọc được thẳng file `.xlsx` và `.xlsb`; riêng file `.xls` cũ cần **Lưu thành .xlsx** trước.

## Liên kết với phần mềm Thất thoát nước

Các chỉ tiêu sản lượng khai thác, phát ra, chuẩn thu, tỷ lệ thất thoát **không nhập tay** mà lấy thẳng từ file
`thatthoat.xml` của phần mềm Thất thoát nước, tính bằng chính bộ tính của phần mềm đó (số hiện màu xanh).
Kế hoạch tỷ lệ thất thoát cũng lấy từ đó nếu chưa nhập.

Phần mềm tự tìm file theo thứ tự: đường dẫn đã chọn trong Cài đặt → `DuLieu\thatthoat.xml` cạnh `BaoCaoSXKD.exe`
→ thư mục `ThatThoatNuoc\DuLieu` bên cạnh → `%AppData%\ThatThoatNuoc\DuLieu`.
Cách đơn giản nhất: **đặt `BaoCaoSXKD.exe` cùng thư mục với `ThatThoatNuoc.exe`**.
Khi phần mềm Thất thoát nước lưu số mới, phần mềm SXKD tự đọc lại.

## Làm báo cáo một tháng

1. **Nhập số liệu tháng** → **+ Tạo tháng**. Tạo tháng 1 thì phần mềm nhắc nhập kế hoạch năm mới.
2. Chọn cách xem:
   - **Bảng tất cả đơn vị**: mỗi dòng một chỉ tiêu, mỗi cột một đơn vị, cột cuối là toàn công ty. Nhanh nhất khi một người nhập hết.
   - **Một đơn vị** hoặc **Toàn công ty**: thêm các cột tháng trước, cùng kỳ, lũy kế, kế hoạch năm, % hoàn thành, ghi chú.
3. Gõ số vào ô nền vàng, Enter xuống ô kế tiếp. Ctrl+V dán cả khối từ Excel. Delete xoá ô. Mỗi lần sửa đều tự lưu.
4. Xem khung **Kiểm tra số liệu** phía dưới: chỉ tiêu chưa nhập, số âm, tỷ lệ trên 100%, tăng/giảm bất thường so với
   tháng trước (ngưỡng mặc định 30%, đổi trong Cài đặt). Bấm đúp một dòng để tới ô cần sửa.
5. **Thông tin kỳ**: ngày lập, nội dung giải trình, 3 người ký. **Khoá số** khi đã chốt để tránh sửa nhầm.
6. **Xuất Excel** báo cáo tháng (toàn công ty + theo đơn vị tháng này + theo đơn vị lũy kế).

## Các trang khác

- **Tổng quan**: thẻ các chỉ tiêu chính (đánh dấu "Tổng quan" trong danh mục) với so cùng kỳ, % kế hoạch;
  bấm thẻ để xem biểu đồ 12 tháng; danh sách đơn vị còn thiếu số.
- **Tổng hợp**: chỉ tiêu × đơn vị theo tháng, quý, 6 tháng, 9 tháng, cả năm, lũy kế; hoặc chỉ tiêu × 12 tháng.
- **Biểu đồ**: xu hướng 12 tháng (năm nay, năm trước, kế hoạch bình quân), so sánh các đơn vị,
  % hoàn thành kế hoạch năm so với tiến độ thời gian. Lưu được ảnh PNG.
- **Kế hoạch năm**: kế hoạch từng đơn vị và toàn công ty, thực hiện lũy kế, % hoàn thành. Chép được kế hoạch năm trước.
- **Danh mục chỉ tiêu**: thêm / sửa / sắp xếp chỉ tiêu. Mỗi chỉ tiêu chọn:
  - Có số từ: nhập hằng tháng, công thức (vd `B5 / B3 * 100`), hoặc lấy từ phần mềm Thất thoát nước;
  - Toàn công ty: cộng các đơn vị, tính theo công thức, hoặc chỉ nhập cho toàn công ty;
  - Lũy kế: cộng các tháng, lấy số tháng cuối kỳ (vd số khách hàng), bình quân, hoặc tính lại theo công thức;
  - Chiều tốt (tăng là tốt / giảm là tốt), so sánh bằng chênh lệch (±) hay %, số chữ số lẻ.
  Đổi mã chỉ tiêu thì các công thức dùng mã đó tự đổi theo. Không xoá được chỉ tiêu đang dùng trong công thức.
- **Xuất báo cáo**: báo cáo tháng, tổng hợp theo đơn vị, số liệu 12 tháng, kế hoạch năm, sổ cả năm (một file nhiều trang).
- **Cài đặt**: tên công ty, người ký mặc định, ngưỡng cảnh báo, file `thatthoat.xml`, sao lưu, nhập số liệu từ Excel.

## Dữ liệu và sao lưu

- Dữ liệu ở `DuLieu\sxkd.xml` cạnh file exe (nếu thư mục đó không ghi được thì ở `%AppData%\BaoCaoSXKD\DuLieu`).
- Mỗi lần lưu giữ bản trước ở `sxkd.xml.bak`; mỗi ngày một bản trong `DuLieu\SaoLuu`, giữ 90 ngày.
- Nếu file hỏng, phần mềm tự mở lại từ bản `.bak`.

Phím tắt: Ctrl+1 … Ctrl+8 chuyển trang.
