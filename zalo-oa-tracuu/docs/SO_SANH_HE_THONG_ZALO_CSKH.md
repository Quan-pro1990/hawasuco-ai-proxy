# So sánh hệ thống Zalo CSKH hiện có với dịch vụ zalo-oa-tracuu

Nguồn: gói `Zalo.rar` (558 file) gồm web quản trị ASP.NET MVC, hai dịch vụ Windows gửi tin nhắn,
ứng dụng WinForms và cơ sở dữ liệu SQL Server `ZaloCSKH`. Tài liệu này không chép mật khẩu hay chuỗi kết nối
có trong file cấu hình. **Cấu hình hiện tại lưu mật khẩu SQL dạng văn bản; cần đổi và chuyển sang
cấu hình bảo mật.**

## 1. Hệ thống cũ gồm những gì

| Thành phần | Chức năng |
|---|---|
| **Web quản trị** (`web/`) | Đăng nhập; Quản lý khách hàng (liên kết Zalo ↔ IDKH, xóa liên kết); Tổng quan liên kết theo khu vực / điểm (đã liên kết / còn lại); Điểm thu tiền nước (địa chỉ, bản đồ); Kênh nhờ thu (VNPay, VNPTPay, link thanh toán); Mẫu tin nhắn có ngày áp dụng; Quản lý admin |
| **Dịch vụ `BaoChiSoNuocHangThang`** | Gửi tin báo chỉ số nước hằng tháng. Lịch cấu hình: ngày gửi lần 1 (`NGAYSEGUI`), ngày gửi lần 2 (`NGAYSEGUILANHAI`), giờ gửi lần 2 (`GIOGUILANHAI`) |
| **Dịch vụ `BaoThanhToanThanhCong`** | Gửi tin xác nhận khi khách thanh toán thành công |
| **Ứng dụng WinForms `ZaloApplication`** | Ứng dụng máy tính đi kèm; `deploy/ngrok.exe` dùng để nhận callback từ Zalo khi thử nghiệm |
| **CSDL `ZaloCSKH`** | Bảng liên kết, nhật ký gửi tin, mẫu tin, điểm thu, kênh thu |

Hệ thống kết nối **hai cơ sở dữ liệu**: `ZaloCSKH` (dữ liệu Zalo) và `QLKH` (phần mềm quản lý khách hàng của công ty).
Đây là nguồn công nợ và thông tin khách hàng thật. Dịch vụ zalo-oa-tracuu hiện chưa kết nối trực tiếp `QLKH`.

### Bảng dữ liệu chính

- `KhachHang_Zalo` (IDKH, ZALOID, SDT, THUTU): **một Zalo có thể liên kết nhiều IDKH**, có thứ tự.
- `Zalo_NhanTin` (ZaloID, Loai, Makv): đăng ký nhận từng loại tin theo khu vực.
- `Zalo_SMSLogs` (ZaloID, idkh, thang, nam, noidung, ketqua, donvigui, NgayGui): nhật ký gửi, khóa theo kỳ.
- `Zalo_TinNhanConfig` (LOAITINNHAN, NOIDUNG, APTU, APDUNGDEN): mẫu tin có thời hạn áp dụng.
- `DiemThuTienNuoc`, `KenhNhoThu`: điểm thu và kênh thanh toán.

## 2. Đối chiếu với zalo-oa-tracuu

| Tính năng | Hệ thống cũ | zalo-oa-tracuu hiện tại |
|---|---|---|
| Tra cứu hóa đơn (mã KH + SĐT) | Không thấy trong gói | **Có** (`TRACUU`) |
| Liên kết Zalo ↔ khách hàng | Có, qua web quản trị | **Có**, khách tự gửi `LIENKET` |
| Hủy liên kết | Có (xóa trên web) | **Có** (`HUYLIENKET`) |
| Một Zalo liên kết nhiều khách hàng | **Có** | Chưa (mỗi Zalo chỉ 1 mã KH) |
| Thông báo tiền định kỳ | Có (gửi 2 lần/tháng, theo ngày cấu hình) | **Có** nhưng gửi 1 lần/kỳ; nguồn công nợ là file |
| Chống gửi trùng theo kỳ | Có (`Zalo_SMSLogs`) | **Có** (`store.sent`) |
| Thông báo khi thanh toán thành công | Có | Chưa |
| Tổng quan liên kết theo khu vực | Có | Chưa |
| Điểm thu tiền nước, kênh thanh toán | Có | Chưa |
| Mẫu tin có thời hạn | Có | Chưa (mẫu nằm trong ZNS đã duyệt) |
| Đăng nhập quản trị | Có | Chưa (dịch vụ không có giao diện quản trị) |
| Nguồn dữ liệu công nợ | Đọc trực tiếp CSDL `QLKH` | File JSON xuất thủ công |

## 3. Việc nên làm tiếp (theo thứ tự ưu tiên đề xuất)

1. **Kết nối trực tiếp với CSDL `QLKH`** để lấy công nợ và thông tin khách hàng. Đây là điểm quan trọng nhất
   vì hiện tại phải xuất file thủ công.
2. **Hỗ trợ nhiều khách hàng cho một Zalo** (cấu trúc giống `KhachHang_Zalo`).
3. **Lịch gửi 2 lần mỗi tháng** theo `NGAYSEGUI`, `NGAYSEGUILANHAI`, `GIOGUILANHAI`.
4. **Thông báo thanh toán thành công** (cần biết cách hệ thống thu tiền gửi sự kiện cho ta).
5. **Giao diện quản trị** có đăng nhập: tổng quan, quản lý liên kết, mẫu tin.

Các mục 1 đến 3 có thể làm trong dịch vụ hiện tại. Mục 4 phụ thuộc kênh thanh toán. Mục 5 cần quyết định
người dùng và quyền truy cập.

## 4. Rủi ro bảo mật cần xử lý trước khi triển khai

- Mật khẩu SQL Server (tài khoản quản trị) đang nằm dạng văn bản trong `Web.config` và file `.dbml`. Cần đổi mật khẩu
  và chuyển chuỗi kết nối sang biến môi trường hoặc kho bí mật.
- Tài khoản dùng cho dịch vụ nên có quyền tối thiểu (chỉ đọc bảng cần thiết trong `QLKH`).
- Thư mục `Logs` của dịch vụ gửi tin rất lớn (khoảng 390 file, hơn 5 MB mỗi ngày); cần chính sách xoay vòng log.
