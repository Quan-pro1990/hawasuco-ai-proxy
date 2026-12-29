# Phần mềm Tính lương – Thuế TNCN – Công đoàn

Chạy `TinhLuong.exe` trên Windows 10/11 (không cần cài đặt, không cần Internet, không cần Excel).
Chép file `.exe` vào một thư mục riêng rồi mở. Dữ liệu nằm trong thư mục `DuLieu` cạnh file `.exe`.

## Làm lương mỗi tháng

1. **Cài đặt** (lần đầu): tên đơn vị, vùng lương tối thiểu, người ký; tích "Thứ bảy là ngày làm việc" nếu có.
2. **Nhân viên**: thêm từng người, hoặc bấm *Xuất Excel / lấy mẫu* → điền → *Nhập từ Excel* (trùng mã thì cập nhật; ô trống giữ giá trị cũ).
3. Bấm **+ Tạo bảng lương tháng** ở thanh bên trái.
4. **Bảng lương**: nhập ô vàng (ngày công, giờ làm thêm, thưởng, tạm ứng...). Có thể chép một khối ô từ Excel rồi Ctrl+V. Tên màu đỏ là có cảnh báo; chọn dòng đó để xem.
5. Xem **Công đoàn**, **Bảo hiểm**, **Thuế TNCN tháng**; xuất Excel hoặc in.
6. **Chốt tháng** khi xong: tháng đã chốt không sửa được và không đổi theo Cài đặt.
7. Cuối năm: **Quyết toán thuế năm**.

## Cách tính

| Khoản | Cách tính |
|---|---|
| Lương, phụ cấp, ăn ca | Mức tháng × ngày công ÷ công chuẩn. Khoán không chịu thuế: trả đủ, không chia theo công |
| Làm thêm | (Lương chính + phụ cấp chức vụ) ÷ công chuẩn ÷ 8 × số giờ × hệ số |
| Bảo hiểm | Lương đóng BH (để trống = lương chính + phụ cấp chức vụ). Tối đa 20 × lương cơ sở (BHXH, BHYT), 20 × lương tối thiểu vùng (BHTN). Nghỉ không lương từ 14 ngày làm việc thì không đóng |
| Đoàn phí | 0,5% lương đóng BHXH, tối đa 10% lương cơ sở; trừ vào lương đoàn viên, không được giảm trừ thuế. Đoàn viên không thuộc diện đóng BHXH: 0,5% lương cơ sở |
| Kinh phí công đoàn | 2% quỹ lương đóng BHXH, đơn vị đóng |
| Thuế, HĐLĐ từ 3 tháng | (Chịu thuế − bảo hiểm − giảm trừ) theo biểu 5 bậc 5/10/20/30/35% |
| Thuế, vãng lai | 10% khi thu nhập trong tháng từ 5 triệu và không có cam kết (coi mỗi tháng là 1 lần chi trả) |
| Thuế, không cư trú | 20% thu nhập chịu thuế |
| Quyết toán năm | Biểu 5 bậc × 12, giảm trừ bản thân đủ 12 tháng, người phụ thuộc theo từng tháng |

## Các mức cài sẵn

| Từ | Nội dung |
|---|---|
| 01/2026 | Lương cơ sở 2.340.000; giảm trừ 15,5 triệu và 6,2 triệu (NQ 110/2025/UBTVQH15); biểu 5 bậc (Luật 109/2025/QH15); ăn ca miễn thuế 730.000 |
| 07/2026 | Lương cơ sở 2.530.000 (NĐ 161/2026); ăn ca miễn thuế 1.200.000, ngưỡng khấu trừ vãng lai 5 triệu (NĐ 253/2026) |
| 01/2027 | Lương tối thiểu vùng I–IV: 5.700.000 / 5.080.000 / 4.450.000 / 4.040.000 (NĐ 399/2026) |

Các mức này lấy từ trang tổng hợp luật, chưa đối chiếu với bản gốc: kế toán cần soát lại ở trang Cài đặt trước khi trả lương.
Khi nhà nước đổi mức: Cài đặt → *Thêm mốc áp dụng* → sửa các ô thay đổi. Tháng cũ vẫn tính theo mốc cũ.

## Chưa có

- Không xuất tờ khai XML cho HTKK / eTax và hồ sơ điện tử BHXH; dùng bảng Excel để nhập.
- Không có mật khẩu. `DuLieu\luong.xml` là văn bản đọc được: đặt trong tài khoản Windows riêng hoặc ổ đĩa có mã hóa, không để ở thư mục dùng chung.
- Không dùng chung nhiều máy cùng lúc.

## Sao lưu

Mỗi lần sửa đều tự lưu; bản liền trước là `luong.xml.bak`, mỗi ngày một bản trong `DuLieu\SaoLuu` (giữ 60 bản).
Nên định kỳ bấm Cài đặt → *Sao lưu dữ liệu ra tệp* và cất sang nơi khác.

## Biên dịch lại

Chạy `build.bat` (dùng trình biên dịch có sẵn của Windows). Kiểm tra cách tính: `powershell -ExecutionPolicy Bypass -File build.ps1 -KiemTra`.
