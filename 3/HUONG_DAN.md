# Phần mềm Báo cáo sản xuất kinh doanh (SXKD)

Nhập số liệu SXKD hằng tháng của từng đơn vị → phần mềm tự cộng toàn công ty, tính các chỉ tiêu
công thức (định mức điện, giá bán bình quân, tỷ lệ thu tiền…), lũy kế, so tháng trước / cùng kỳ năm trước /
kế hoạch năm, vẽ biểu đồ và xuất báo cáo Excel. Cách tổ chức giống phần mềm Thất thoát nước:
**Danh mục chỉ tiêu → Nhập liệu → Tổng hợp → Biểu đồ → Xuất báo cáo**.

Mở phần mềm: chạy `BaoCaoSXKD.exe` (không cần cài đặt; dùng .NET Framework 4.8 có sẵn trên Windows 10/11).

## Cập nhật phiên bản mới mà không mất số liệu

Số liệu nằm riêng trong thư mục `DuLieu` cạnh file exe, nên cập nhật chỉ là **thay file chương trình**:

1. Đóng phần mềm Báo cáo SXKD.
2. Giải nén gói `CapNhat-BaoCaoSXKD.zip` (chỉ có `BaoCaoSXKD.exe` và file hướng dẫn này).
3. Chép `BaoCaoSXKD.exe` mới đè lên file cũ trong thư mục đang dùng (thư mục có sẵn `DuLieu`). **Không** chép hay xoá thư mục `DuLieu`.
4. Mở phần mềm. Nếu bản mới có thêm chỉ tiêu trong danh mục mẫu mà dữ liệu cũ chưa có, phần mềm tự thêm vào
   (đúng vị trí, không sửa hay xoá chỉ tiêu và số liệu đã nhập), sao lưu file cũ thành
   `DuLieu\SaoLuu\sxkd_truoc-cap-nhat_<ngày giờ>.xml`, rồi báo danh sách đã thêm.
   Các chỉ tiêu mới thêm để trống số liệu các tháng cũ; muốn có số thì nhập lại file báo cáo .xlsb các tháng đó
   (Cài đặt → Nhập số liệu từ Excel). Nhập lại chỉ ghi đè các ô có trong file, không xoá ô khác.

Từ bản ngày 17/12/2026: tỷ lệ thu hoá đơn tháng lấy ở trang **Thu HĐ** (mục 6.1, số riêng của tháng); bảng 6 của các trang tháng là số
từ đầu năm nên được ghi vào lũy kế. Lũy kế chăm sóc khách hàng (kiểm tra, bấm chì, thay TLK…) lấy ở mục **b. Lũy kế** của trang CSKH.
Dữ liệu cũ cần **nhập lại file báo cáo .xlsb** một lần (Cài đặt → Nhập số liệu từ Excel) để cập nhật các số này.

Nếu lỡ chép đè cả `DuLieu` bằng bản trong gói đầy đủ: lấy lại file trong `DuLieu\SaoLuu` (bản mỗi ngày) hoặc `sxkd.xml.bak`.

## Xem trước, in và xuất báo cáo

Trang **Xuất báo cáo**: mỗi mẫu có nút **👁 Xem trước** và **Xuất Excel…**.
Xem trước mở báo cáo trên màn hình đúng như file Excel sẽ xuất (ô gộp, khung, màu, định dạng số):

- **Báo cáo** (với bộ phụ lục: chọn 1 trong 16 file), **Trang** (với file nhiều trang, vd sổ cả năm), **Thu phóng** (Vừa khung, 50–150%).
- **Xem trang in…**: xem từng tờ A4 ngang như khi in (vừa chiều rộng giấy, lặp dòng tiêu đề cột ở mỗi tờ).
- **In…** (Ctrl+P): chọn máy in và in cả báo cáo (với bộ phụ lục: in cả 16 file).
- **Xuất Excel…** / **Xuất cả bộ Excel…**: lưu file như nút ở trang Xuất báo cáo. Esc đóng cửa sổ.

## Bảng và biểu đồ tỷ lệ thất thoát toàn công ty

Hai mẫu này nằm ở trang **Xuất báo cáo**. Chọn năm, bấm Xem trước hoặc Xuất Excel.

- **Bảng tổng hợp tỷ lệ thất thoát toàn công ty**:
  - Tỷ lệ thất thoát (KD2) tháng 1 đến 12 của ĐCNS1 đến ĐCNS6 và toàn công ty.
  - Dòng "Tháng 2 + 3" tính gộp sản lượng hai tháng: (phát ra − chuẩn thu) / phát ra.
  - Thêm dòng luỹ kế. Bên trái là bảng kế hoạch thất thoát năm (kế hoạch KD2 ở trang Kế hoạch năm).
- **Biểu đồ tỷ lệ thất thoát**: 4 biểu đồ cột Excel sửa được (ĐCNS1 và 4, ĐCNS2 và 3, ĐCNS5 và 6, toàn công ty).
  - Mỗi cột là một tháng. Cột xanh đậm là tháng 2 + 3.
  - Đường đỏ nét đứt là kế hoạch.
  - Trang "Số liệu biểu đồ" là số nguồn của biểu đồ.

## Báo cáo thực hiện kế hoạch tháng

Cùng khổ với báo cáo tháng (tiêu đề công ty / quốc hiệu, Mã, Chỉ tiêu, ĐVT và 10 cột số, người ký), cho toàn công ty hoặc từng đơn vị:

| Cột | Nội dung |
|---|---|
| Kế hoạch năm | kế hoạch giao năm |
| Kế hoạch tháng | kế hoạch năm / 12; chỉ tiêu tỉ lệ, bình quân, số cuối kỳ (vd tỷ lệ thất thoát, số khách hàng) giữ nguyên kế hoạch năm |
| Thực hiện tháng | số tháng báo cáo |
| % đạt KH tháng | thực hiện / kế hoạch tháng (chỉ tiêu so bằng chênh lệch thì ghi ±) |
| Kế hoạch lũy kế | kế hoạch năm × số tháng / 12 |
| Thực hiện lũy kế | từ tháng 1 tới tháng báo cáo |
| % đạt KH lũy kế, % hoàn thành KH năm | so thực hiện lũy kế với kế hoạch lũy kế và kế hoạch năm |
| Kế hoạch còn lại | kế hoạch năm − thực hiện lũy kế (số âm là đã vượt) |
| Cần đạt bình quân / tháng còn lại | kế hoạch còn lại chia số tháng còn lại |

## Thất thoát vùng DMA (nhập liệu và báo cáo riêng)

Nhóm menu **THẤT THOÁT VÙNG DMA** có 2 trang, số liệu lưu riêng ở `DuLieu\thatthoat_dma.xml` (không trộn với số liệu SXKD tháng).
Bố cục theo file "Thất thoát Đ1". Phần mềm có sẵn số Đội 1 năm 2026, kỳ 01 đến kỳ 12. Bản cập nhật tự thêm số này ở lần mở đầu tiên.

- **Nhập số liệu DMA**: chọn đội, năm, rồi chọn một trong hai cách nhập:
  - *Nhập theo kỳ*: mỗi dòng một vùng.
  - *Cả năm một vùng*: mỗi dòng một kỳ.
  - Chỉ nhập 2 cột nền vàng: SL cấp vào vùng và SL chuẩn thu. SL thất thoát, TL TT, so kỳ trước và luỹ kế tự tính.
  - Kỳ chỉ có tỷ lệ thì gõ thẳng vào cột TL TT. Ctrl+V dán khối số từ Excel.
  - Năm báo cáo N gồm kỳ 02/N đến kỳ 01/N+1 (tháng 1 đến 12 năm N), giống báo cáo tỷ lệ thất thoát: báo cáo tháng 1/2026 là kỳ 02/2026, kỳ 01/2027 là kỳ cuối năm 2026. Luỹ kế năm cộng cả 12 kỳ.
  - Nút "Bảng tổng hợp tỷ lệ thất thoát nước năm" (trang Báo cáo thất thoát vùng DMA): xuất Excel theo mẫu phòng, mỗi DMZ một dòng, tỷ lệ từng tháng kèm kỳ HĐ đến tháng mới nhất, phát ra / chuẩn thu tháng, luỹ kế, so cùng kỳ (điểm %, khi năm trước đủ số). Cột So KH và Kế hoạch năm để trống cho phòng điền. DMZ / vùng chưa có số liệu trong năm được ẩn; DMA chỉ có số tổng thì hiện một dòng; không có dòng tổng đội.
  - Cột "Ghi chú" (nhập theo kỳ) ghi cho từng vùng trong kỳ; khi xem trước / xuất báo cáo tự in vào phần Ghi chú dạng "Kỳ 01/2027 - KDC DIC: …". Nút "Ghi chú báo cáo…" vẫn dùng cho ghi chú chung của cả năm.
- **+ Tạo kỳ …**: tạo kỳ kế tiếp sau kỳ cuối đã có số. Qua kỳ 12 thì sang kỳ 01 năm sau (sản lượng tháng 12). Kỳ vừa tạo được chọn sẵn để nhập.
- **Sửa tên vùng ngay trên lưới** (khi nhập theo kỳ): gõ đè vào ô Vùng DMA (đổi tên cả vùng), ô DMZ hoặc ô Số hộ.
- **Thêm / sửa vùng…** (hoặc bấm chuột phải trên lưới): thêm DMZ vào vùng đang chọn, thêm vùng DMA mới, sửa tên, số hộ và thông tin dòng, xoá dòng, mở bảng thông tin tất cả vùng.
- **Bảng thông tin tất cả vùng**: thêm, xoá, đổi thứ tự vùng DMA / DMZ. Ở đây cũng sửa số hộ, kích cỡ TLK, vị trí lắp và ghi chú.
  - Loại dòng "Tổng DMA" là đồng hồ tổng của vùng: in đậm, nền xanh.
  - Loại "Tổng đội" là toàn đội (SL phát ra). Số hộ để trống thì tự cộng.
- **Ghi chú báo cáo…**: các dòng ghi chú in ở cuối báo cáo tổng hợp.
- **Xuất file nhập liệu Excel… / Nhập từ Excel…**:
  - Xuất ra file gồm 4 trang: Hướng dẫn, Thông tin vùng, Nhập liệu (ô vàng, công thức tự tính), Ghi chú.
  - Đội điền vào file rồi nạp lại. Nạp file sẽ thay danh sách vùng và số liệu của năm ghi trong ô B2.
- **Báo cáo thất thoát DMA** có 4 mẫu, mẫu nào cũng có Xem trước, in và Xuất Excel:
  - Tổng hợp tỷ lệ thất thoát.
  - Số liệu chi tiết (khối 3 vùng).
  - Báo cáo đầy đủ (2 trang).
  - File nhập liệu.

- **Dashboard thất thoát DMA**: chọn đội, năm, kỳ. Bấm "Toàn màn hình" để xem cả màn hình (Esc để thoát), "Lưu ảnh…" để lưu PNG khổ rộng 1920. Cuộn xuống có bảng 5 "Thống kê vùng DMA và DMZ" (số hộ, phát ra, thất thoát, luỹ kế thất thoát, tỷ lệ, so tháng trước). Vùng có tỷ lệ thất thoát tăng so với tháng trước được tô đỏ, có ▲ đỏ, và hiện dòng cảnh báo đỏ ở đầu bảng và trên đầu trang. Tỷ lệ cao hơn kế hoạch của đội ghi chữ đỏ; 3 vùng thất thoát nhiều nhất tô ô đỏ.
  - 5 thẻ số của toàn đội: tổng số hộ (KD16 của tháng), SL cấp vào (đồng hồ tổng đội, chưa có thì lấy SX1), SL chuẩn thu (KD1), SL thất thoát, tỷ lệ thất thoát. Các SL tính theo m³/ngày.
  - 3 biểu đồ cơ cấu số hộ, SL cấp vào, SL thất thoát: phần đã quản lý bằng các vùng DMA (đồng hồ tổng DMA hoặc vùng lẻ) so với phần chưa quản lý.
  - Biểu đồ tỷ trọng đóng góp thất thoát theo từng vùng DMA.

## Nhập số liệu theo trạm cấp nước

Các phụ lục 2a, 2b, 3, 4, 7 có dòng từng trạm (Vị Thanh, TX. Long Mỹ, Huyện Long Mỹ, Cây Dương, Tân Phước Hưng, Ngã Bảy, Tăng áp - Cái Tắc, Ngã Sáu, Đông Phú, Tân Bình, Một Ngàn). Ở trang **Nhập số liệu tháng** bấm **"Nhập theo trạm cấp nước…"**: bảng giống phụ lục, mỗi đội rồi các trạm. Chọn nhóm chỉ tiêu ở ô trên cùng:
  - Sản lượng, chuẩn thu, doanh thu, lắp đặt mới (PL2a, 2b, 3, 4): SX1 phát ra, SX2 mua sỉ, KD1, KD3, KD5. Mỗi đội có thêm dòng "Súc xả mạng lưới đường ống" (SX13 của đội, gõ ở cột SX1): phát ra của đội = tổng các trạm - súc xả, như phần mềm thất thoát.
  - Chăm sóc khách hàng (PL5a, 5b): kiểm tra, bấm chì, thay TLK hư / nâng dời / bồi hoàn / hết kiểm định, sửa chữa, cúp nước, mở nước (tổng thay TLK tự cộng).
  - Khách hàng theo đối tượng (PL7): KD17 đến KD20, KD16 tổng khách hàng.
  - Hoá chất, điện, dầu, định mức (PL8c): SX3 đến SX9 (có SX7 dầu); mức dùng PAC, clo, điện (SX10 - SX12) tự tính cho từng trạm.
  - Hoặc "Tất cả chỉ tiêu có dòng trạm".
- Cột "Đạt % KH tháng" của phụ lục 5 chỉ có ở dòng đội (kế hoạch giao theo đội).
- Gõ số tháng của từng trạm vào ô vàng (ô cam là còn trống). Khi đã nhập đủ mọi trạm của một đội, số đội tự cộng từ các trạm (ô đội chuyển xám, không gõ tay nữa). Đội còn trạm chưa nhập thì số đội giữ như đã nhập, không bị thay bằng tổng thiếu.
- Ô đội chữ đỏ: số đội cũ khác tổng các trạm đã nhập đủ; rê chuột xem chênh lệch. Sửa một ô trạm của đội đó, hoặc bấm "Cập nhật số đội = tổng các trạm", để thay số đội bằng tổng.
- Nút "Đội chỉ có 1 trạm: lấy số của đội" điền nhanh trạm Vị Thanh bằng số Đội 1 (chỉ điền ô còn trống).
- Lũy kế của trạm trong phụ lục tự cộng các tháng đã nhập. Muốn nhập chỉ tiêu khác theo trạm thì chọn "Bảng đội và trạm cấp nước" ở ô chọn cách xem.

## Sổ theo dõi nước phát ra hàng ngày (sổ riêng)

Theo file "THEO DÕI NƯỚC PHÁT RA TOÀN CTY _ 2027.xlsx". Sổ này **không liên kết** với số liệu SXKD hay thất thoát DMA: dữ liệu nằm riêng trong `DuLieu/so_phat_ra.xml` (có bản `.bak` mỗi lần lưu). Lần đầu mở bản cập nhật, phần mềm tự tạo sổ với danh mục 23 đồng hồ của 6 đội và số liệu kỳ 1/2027 (20/11 đến 20/12/2026) lấy từ file mẫu. Tổng cộng khớp file mẫu: 1.730.193 m³, nước mua sỉ 1.039.230 m³ (60,06%).

**Nhập chỉ số hàng ngày** (menu SỔ NƯỚC PHÁT RA HÀNG NGÀY):
- Chọn ngày (◀ ▶, Hôm nay), lọc theo đơn vị nếu cần. Mỗi dòng là một đồng hồ; dòng xanh là tổng đội và toàn công ty.
- Gõ **chỉ số đồng hồ lúc chốt** vào cột "Chỉ số dd/MM" (ô vàng, ô cam nhạt là còn trống). Sản lượng = chỉ số hôm nay − chỉ số hôm trước (nhân hệ số nếu có). Ngày đầu tiên chưa có chỉ số hôm trước thì gõ luôn vào cột chỉ số hôm trước.
- Nguồn trước đây gõ thẳng sản lượng (Lương Tâm, Cây Dương, Ngã Sáu, Một Ngàn, Tân Bình…) nay cũng có ô chỉ số: gõ chỉ số hôm trước và hôm nay thì tự tính sản lượng; hoặc vẫn gõ thẳng sản lượng như cũ (số gõ thẳng được ưu tiên).
- Đồng hồ hỏng / thay đồng hồ: gõ thẳng sản lượng của ngày đó, ô thành màu cam (nhập tay). Xoá ô đó đi thì tính lại theo chỉ số. Chỉ số nhỏ hơn hôm trước thì phần mềm hỏi lại.
- Có cột so hôm trước (số âm chữ đỏ), công suất cho phép và % công suất (vượt 100% chữ đỏ), ghi chú trong ngày (in vào mục Ghi chú của sổ).
- Ctrl+V dán một cột chỉ số từ Excel, Delete xoá ô.

**Danh mục đồng hồ…**: thêm / sửa / xoá / đổi thứ tự đồng hồ, đổi tên và thêm đơn vị.
- Cách tính: *Theo chỉ số*, *Sản lượng hoặc chỉ số*, hoặc *Công thức* theo mã đồng hồ khác (vd `TN931 - TN931MN` = hướng 931 về Vị Thanh; `N7 - TA4` = NM Ngã Bảy; `DPT - AQ` = Đông Phú tự sản xuất).
- *Chỉ theo dõi*: đồng hồ có trong sổ đội nhưng không thành cột ở bảng toàn công ty (vd ĐH 931 tổng LD Tám Ngàn, ĐH tổng trạm Đông Phú).
- *Không cộng tổng*: có cột nhưng không cộng vào tổng đội (Tăng áp Đội 4, như file mẫu).
- *Nhóm tiêu đề* gộp tên các cột liền nhau (Nhà máy Tám Ngàn: Hướng 931, 61C). Đồng hồ mua sỉ ghi *Liên doanh bán sỉ* để vào bảng nước mua sỉ.

**Sổ theo dõi theo kỳ**: kỳ tính từ ngày 20 tháng trước đến ngày 19 (kỳ 1/2027 = 20/11 – 19/12/2026, kỳ 2/2027 = 20/12/2026 – 19/01/2027). Kỳ mới tự có khi nhập ngày thuộc kỳ đó. Xem từng trang ngay trên màn hình, "Xem trước / in cả sổ", "Xuất Excel cả sổ" hoặc chỉ trang đang xem, "Ghi chú kỳ…". File Excel gồm:
- **Báo cáo tháng** (nút "Xuất báo cáo tháng…", trang BC K{kỳ}{năm}): từng đội và từng nguồn nước: công suất cho phép, số ngày có số liệu, tổng sản lượng kỳ, bình quân ngày, ngày cao nhất / thấp nhất, % công suất, so với kỳ trước theo bình quân ngày (m³/ngày và %); toàn công ty, trong đó tự sản xuất / mua sỉ, tỷ lệ mua nước; nước mua sỉ theo từng liên doanh; ghi chú và chỗ ký.
- **K{kỳ}{năm}** (vd K12027): Nhật ký sản lượng nước phát ra toàn công ty: công suất cho phép, các đội (tự SX / mua sỉ / tổng đội), toàn công ty, trung bình, tổng cộng, ghi chú.
- **LD K{kỳ}{năm}**: nước mua sỉ theo liên doanh (Tám Ngàn, Long Mỹ, Miền Nam, Ngã Bảy, AquaOne), tổng mua nước, tỷ lệ mua nước (%).
- **ĐCNS 1 … ĐCNS 6**: sổ chỉ số đồng hồ từng ngày của đội: chỉ số cũ, chỉ số mới, sản lượng, so ngày trước, tổng đội, ghi chú.
- Các ô giữ công thức như sổ gốc (K lấy từ trang đội, LD lấy từ K), sửa chỉ số trong Excel thì tự tính lại.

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

7. Bảng 3 không có sản lượng phát ra cùng kỳ, chỉ có tỷ lệ thất thoát cùng kỳ (cột M). Phần mềm suy ra phát ra cùng kỳ
   = chuẩn thu cùng kỳ / (1 − tỷ lệ cùng kỳ), nên tỷ lệ cùng kỳ từng tháng khớp file; lũy kế cùng kỳ là cộng các tháng
   (vd tổng công ty −0,26 so với −0,46 file ghi). Cột "Cùng kỳ (±%)" của file ở Đội 3 (11,00) và Đội 4 (8,45) không khớp
   với chính cột tỷ lệ và tỷ lệ cùng kỳ của dòng đó (ra 4,98 và −2,22); phần mềm ra theo phép trừ.

Đã nạp thêm: từng khu vực trong đội (1.1 Vị Thanh, 2.1 TX. Long Mỹ …), nhân sự từng phòng và "các nội dung khác",
mua sỉ theo 5 nhà đầu tư (phụ lục 9), định mức PAC/clo/điện của bảng 8c (ghi làm kế hoạch năm của SX10–SX12).
Chưa nạp: các bảng 11–15 (rác, công trình đô thị: số liệu cũ, nhiều ô lỗi #REF!), điện năng lượng mặt trời.

## Dashboard toàn màn hình

Bấm **▣ Dashboard toàn màn hình** ở thanh bên (hoặc phím **F11**) để mở dashboard phủ kín màn hình, hợp cho TV phòng họp.
Có 4 trang:

1. **Tổng quan**: 12 thẻ chỉ tiêu chính (phát ra, tiêu thụ, tỷ lệ thất thoát, doanh thu, thu hoá đơn, khách hàng, lắp đặt,
   thay TLK, nhân sự, tổng doanh thu, chi phí, lợi nhuận) với so cùng kỳ, lũy kế và thanh % kế hoạch năm; biểu đồ 12 tháng,
   tỷ lệ thất thoát và doanh thu theo đội, cơ cấu khách hàng.
2. **Theo đội**: bảng mọi đội và khu vực: sản lượng, thất thoát, doanh thu, thu hoá đơn, khách hàng, lắp đặt, thay TLK,
   mức dùng điện / PAC so định mức, nhân sự.
3. **Tài chính - vận hành**: doanh thu - chi phí - lợi nhuận, mua nước sỉ theo nhà đầu tư, mức dùng so định mức, thu hoá đơn, nhân sự.
4. **Tất cả chỉ tiêu**: toàn bộ danh mục với số tháng, so cùng kỳ, lũy kế, % kế hoạch.

Phím: ← → đổi tháng, 1–4 đổi trang, Space bật/tắt tự chuyển trang (20 giây), F5 tải lại, Esc thoát.
Số màu xanh là tốt, đỏ / cam là chưa đạt (theo chiều tốt của từng chỉ tiêu và tiến độ thời gian của năm).
Dòng lệnh lưu ảnh: `BaoCaoSXKD.exe --anh-dashboard DuLieu <thư mục ra> 2026 11`.

## Bộ phụ lục báo cáo tháng (mỗi phụ lục một file)

**Xuất báo cáo → Bộ phụ lục báo cáo tháng** → chọn tháng → **Xuất Excel…** → chọn thư mục. Phần mềm tạo thư mục con
`Bao cao SXKD T11-2026` gồm 16 file theo đúng mẫu báo cáo của Công ty:

| File | Nội dung |
|---|---|
| 00 Ket qua SXKD | Kết quả SXKD tháng: chỉ tiêu sản xuất, doanh thu, chi phí, lợi nhuận; kế hoạch năm, đạt KHTB tháng, so cùng kỳ, lũy kế |
| 01 Danh gia thuc hien chi tieu | Bảng đánh giá kết quả thực hiện chỉ tiêu năm (toàn Công ty và 6 đội): 6 chỉ tiêu, đạt KHTB tháng, so cùng kỳ, lũy kế, Đạt/Chưa đạt, tổng hợp xét thi đua. Giữ công thức Excel như mẫu: sửa số chữ xanh thì tự tính lại |
| PL01 Nhan su | Nhân sự đầu năm, trong kỳ, so tháng trước, so đầu năm; các nội dung khác (HĐLĐ, điều động …) |
| PL02a San luong chuan thu | Phát ra (công ty sản xuất, mua đối tác), chuẩn thu, so KH, tháng trước, cùng kỳ, lũy kế |
| PL02b Doanh thu tien nuoc | Doanh thu trên hoá đơn kỳ sau, so sánh, lũy kế |
| PL03 Ty le that thoat | Phát ra, thất thoát, tỷ lệ, so KH / tháng trước / cùng kỳ (±), lũy kế |
| PL04 Lap dat TLK | Lắp đặt thủy lượng kế |
| PL05a, PL05b Cham soc khach hang | Kiểm tra, bấm chì, thay TLK (hư, nâng dời, bồi hoàn, định kỳ), sửa chữa, cúp, mở nước: tháng và lũy kế |
| PL07 Khach hang theo loai gia | Số hộ, tỷ lệ theo 4 loại giá, so tháng trước, cùng kỳ |
| PL08a, PL08b, PL08c | PAC, clo; điện, dầu; mức dùng thực tế / định mức Bộ Xây dựng |
| PL09 Mua nuoc si | Sản lượng, thành tiền từng nhà đầu tư, % sản lượng bao tiêu, lũy kế |
| PL09b Khoi luong mua si nam | Khối lượng mua sỉ cả năm: từng tháng (kỳ HĐ) × nhà đầu tư, tổng, SL bình quân/ngày; giá trước thuế, tiền nước, VAT, phí BVMT (AquaOne), tổng thanh toán, TB/tháng, đơn giá; tiền nước kỳ báo cáo so cùng kỳ |
| PL10 Hieu qua SXKD | Tổng doanh thu, chi phí, lợi nhuận (đồng) so KH, tháng trước, lũy kế, cùng kỳ |

Mỗi đội có dòng in đậm, các khu vực của đội in nghiêng ngay dưới; cột so kế hoạch của khu vực để "-" (kế hoạch giao
theo đội). Cách tính: đạt KHTB tháng = thực hiện / (kế hoạch năm / 12); tỷ lệ (thất thoát, thu hoá đơn) so bằng chênh lệch;
tỷ lệ thất thoát "đạt KH" = (2 × KH − TH) / KH như mẫu. Dòng lệnh: `BaoCaoSXKD.exe --xuat-phu-luc DuLieu 2026 11 <thư mục ra>`.

## Danh mục chỉ tiêu

Theo mẫu báo cáo của công ty, 6 đơn vị là **Đội CN số 1 … 6**:

| Nhóm | Chỉ tiêu |
|---|---|
| I. Sản xuất nước | SX1 phát ra, SX2 mua sỉ liên doanh, SX3–SX5 sản lượng tính định mức, SX6 điện, SX7 dầu, SX8 PAC, SX9 clo, SX10–SX12 mức dùng PAC, clo (g/m³), điện (W/m³) |
| II. Kinh doanh | KD1 chuẩn thu, KD2 tỷ lệ thất thoát, KD3 doanh thu tiền nước, KD4 giá bán bình quân, KD5 lắp đặt TLK, KD6 thay TLK (= hư + định kỳ), KD9–KD15 nâng dời, bồi hoàn, kiểm tra, bấm chì, sửa chữa, cúp, mở nước, KD16 số khách hàng (4 loại giá), KD21–KD23 xử lý truy thu KH gian lận (số vụ, lượng nước, tiền nước; bảng 5 cột Q, R, S) |
| III. Thu hoá đơn | TH1–TH5 hoá đơn tồn, phát hành, thu được, tồn cuối kỳ; TH6 tỷ lệ thu hoá đơn; TH7 tỷ lệ tồn (‰) |
| IV. Lao động | LD1 nhân sự các đội, LD2 tổng nhân sự (= đội + phòng ban), LD3–LD6 Ban Giám đốc và 3 phòng, LD7–LD14 các nội dung khác |
| VI. Mua nước sỉ | MS1–MS10 sản lượng và thành tiền của 5 nhà đầu tư |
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
   - **Bảng đội và khu vực**: như bảng tất cả đơn vị, thêm cột từng khu vực ngay sau đội của nó. Chọn riêng một khu vực
     (dòng "↳ …" trong danh sách) để xem tháng trước, cùng kỳ, lũy kế của khu vực đó. Số khu vực dùng cho các phụ lục theo khu vực.
   - Ô nhập **nền cam** là ô còn trống. Đánh dấu **Chỉ hiện ô còn thiếu** để chỉ còn các chỉ tiêu cần nhập thêm của tháng đang chọn.
   - **+ Thêm dòng** (như bên phần mềm thất thoát): thêm chỉ tiêu hoặc dòng tiêu đề ngay dưới dòng đang chọn, phần mềm gợi ý mã kế tiếp
     (vd sau KD23 là KD24). Dòng mới có ngay ở báo cáo tháng, tổng hợp, biểu đồ. Sắp xếp, xoá, đổi mã ở trang Danh mục chỉ tiêu.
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
- **Xuất báo cáo**: xem trước / in / xuất Excel: bộ phụ lục tháng (mỗi phụ lục 1 file), báo cáo thực hiện kế hoạch tháng, báo cáo tháng, tổng hợp theo đơn vị, số liệu 12 tháng, kế hoạch năm, sổ cả năm (một file nhiều trang).
- **Cài đặt**: tên công ty, người ký mặc định, ngưỡng cảnh báo, file `thatthoat.xml`, sao lưu, nhập số liệu từ Excel.

## Dữ liệu và sao lưu

- Dữ liệu ở `DuLieu\sxkd.xml` cạnh file exe (nếu thư mục đó không ghi được thì ở `%AppData%\BaoCaoSXKD\DuLieu`).
- Mỗi lần lưu giữ bản trước ở `sxkd.xml.bak`; mỗi ngày một bản trong `DuLieu\SaoLuu`, giữ 90 ngày.
- Nếu file hỏng, phần mềm tự mở lại từ bản `.bak`.

Phím tắt: Ctrl+1 … Ctrl+8 chuyển trang.
