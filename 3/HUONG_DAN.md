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

Kiểm tra nhanh và nạp file không cần mở giao diện:

```
BaoCaoSXKD.exe --tu-kiem-tra [thatthoat.xml] [thư mục xuất thử] [DuLieu\sxkd.xml]
BaoCaoSXKD.exe --nhap-sxkd <file báo cáo SXKD .xlsb> <thư mục DuLieu>
```

## Dữ liệu có sẵn

Thư mục `DuLieu` đã nạp sẵn file **SO LIEU BAO CAO SXKD T11.done.xlsb**:

- tháng 1 → 11/2026 của 6 đội (trang T1 … T11): sản lượng phát ra, chuẩn thu, doanh thu, lắp đặt, thay và chăm sóc
  thủy lượng kế, thu hoá đơn, phân loại khách hàng, PAC, clo, điện, dầu, nhân sự;
- cùng kỳ năm 2025 (các cột "cùng kỳ" của mỗi trang tháng);
- kế hoạch năm 2026 (theo đội và toàn công ty);
- doanh thu khác, chi phí, lợi nhuận tháng 11 và lũy kế 1–11 (trang tổng hợp T11.2026).

Đã đối chiếu lại với file: 1.695 ô khớp (sản lượng, tỷ lệ thất thoát, doanh thu, lũy kế, định mức PAC/clo/điện,
tổng doanh thu, chi phí, lợi nhuận). Các chỗ lệch đều do chính file, cần anh/chị xem lại:

1. Trang tổng hợp T11.2026, dòng "Sản lượng nước sản xuất" ghi 1.695.189 m³ và "nước mua sỉ" 1.012.730 m³:
   đây là số **tháng 10** (bảng 3 tháng 11 là 1.742.875 và 1.039.508). Phần mềm dùng số của bảng 3.
2. "Tỷ lệ thu hoá đơn nước" tháng 11 ghi 92,94%, nhưng bảng 6 tính ra 985.076 / 992.237 = 99,28%. Phần mềm dùng 99,28%.
3. Thay thủy lượng kế lũy kế ghi 2.755 cái, cộng 11 trang tháng ra 2.739.
4. Clo lũy kế từ tháng 7 lệch với cộng các tháng (đổi cách quy đổi clo bột sang clo hơi từ tháng 7).
5. Doanh thu tiền nước cùng kỳ 11/2025 dòng tổng ghi 11.687.413.000 đ, cộng 6 đội ra 11.475.717.000 đ
   (phần chênh 211.696.000 đ có lẽ của vùng Tăng áp - Cái tắc trước khi chuyển đội).
6. Doanh thu khác, chi phí, lợi nhuận chỉ có ở trang tổng hợp tháng 11, nên các tháng 1–10 của nhóm này để trống;
   lũy kế 1–11 lấy đúng cột lũy kế của trang đó.

Chưa nạp: phụ lục mua sỉ theo từng nhà đầu tư, các bảng 11–15 (rác, công trình đô thị: số liệu cũ, nhiều ô lỗi #REF!),
điện năng lượng mặt trời, và số của từng khu vực nhỏ trong đội (2.1, 2.2 …). Cần thì thêm chỉ tiêu ở trang Danh mục.

## Danh mục chỉ tiêu

Theo mẫu báo cáo của công ty, 6 đơn vị là **Đội CN số 1 … 6**:

| Nhóm | Chỉ tiêu |
|---|---|
| I. Sản xuất nước | SX1 phát ra, SX2 mua sỉ liên doanh, SX3–SX5 sản lượng tính định mức, SX6 điện, SX7 dầu, SX8 PAC, SX9 clo, SX10–SX12 mức dùng PAC, clo (g/m³), điện (W/m³) |
| II. Kinh doanh | KD1 chuẩn thu, KD2 tỷ lệ thất thoát, KD3 doanh thu tiền nước, KD4 giá bán bình quân, KD5 lắp đặt TLK, KD6 thay TLK (= hư + định kỳ), KD9–KD15 nâng dời, bồi hoàn, kiểm tra, bấm chì, sửa chữa, cúp, mở nước, KD16 số khách hàng (4 loại giá) |
| III. Thu hoá đơn | TH1–TH5 hoá đơn tồn, phát hành, thu được, tồn cuối kỳ; TH6 tỷ lệ thu hoá đơn; TH7 tỷ lệ tồn (‰) |
| IV. Lao động | LD1 nhân sự các đội, LD2 tổng nhân sự công ty |
| V. Doanh thu - chi phí - lợi nhuận | TC1–TC7 doanh thu (1.000đ), TC8–TC13 chi phí, TC14 lợi nhuận trước thuế (chỉ cấp công ty) |

Tỷ lệ, mức dùng, giá bán đều **tính bằng công thức** từ số gốc, nên toàn công ty và lũy kế tính lại đúng (không cộng tỷ lệ).
Sửa được hết ở trang **Danh mục chỉ tiêu**.

## Nhập file báo cáo các tháng sau

Khi có file báo cáo tháng mới (cùng mẫu, .xlsb hoặc .xlsx): **Cài đặt → Nhập số liệu từ file Excel…** (hoặc menu ⋯ ở trang
Nhập số liệu) → chọn file. Phần mềm nhận ra đúng mẫu, cho xem trước số tháng / số ô, rồi nạp tất cả các trang T1, T2 …
và trang tổng hợp. Số cũ ở các ô đó được thay bằng số trong file; bản trước khi nạp vẫn còn trong thư mục SaoLuu.
File khác mẫu thì chọn từng cột như bình thường. File .xls (Excel 97-2003) cần "Lưu thành" .xlsx trước.

## Còn để giai đoạn sau

- Một người nhập cho tất cả đơn vị qua bảng "tất cả đơn vị"; chưa phân quyền theo đội.
- Chưa có chế độ máy chủ IIS / điện thoại như phần mềm Thất thoát nước.
- In ấn qua file Excel xuất ra (đã đặt khổ A4 ngang, lặp dòng tiêu đề).

## Liên kết với phần mềm Thất thoát nước

Sản lượng phát ra (SX1) và chuẩn thu (KD1) lấy thẳng từ file
`thatthoat.xml` của phần mềm Thất thoát nước, tính bằng chính bộ tính của phần mềm đó (số hiện màu xanh);
nhờ vậy có luôn số năm 2025 để so cùng kỳ tỷ lệ thất thoát.

Phần mềm tự tìm file theo thứ tự: đường dẫn đã chọn trong Cài đặt → `DuLieu\thatthoat.xml` cạnh `BaoCaoSXKD.exe`
→ thư mục `ThatThoatNuoc\DuLieu` bên cạnh → `%AppData%\ThatThoatNuoc\DuLieu`.
Phần mềm cũng tự tìm ở thư mục bên cạnh có `ThatThoatNuoc.exe` (vd giữ nguyên hai thư mục `2` và `3` như trong kho mã).
Tháng nào phần mềm Thất thoát nước chưa có số (vd tháng 10, 11/2026) thì dùng số nhập tay hoặc số nạp từ file báo cáo
(ô nền vàng); tháng đã có thì số màu xanh lấy từ phần mềm đó. Số hai bên đã khớp nhau ở các tháng 1–9/2026.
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
