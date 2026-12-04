# Tài khoản & phân quyền
<!-- trang: | nhom: Thiết lập | them: caidat -->

**Dùng để:** cấp tài khoản đăng nhập cho từng người / từng phòng, đội và giới hạn phần được xem, được sửa.
Chỉ có khi phần mềm **chạy trên máy chủ** (https://qlns.capnuochaugiang.vn/) và chỉ **tài khoản quản trị** làm được.

## Nhiều công ty – quản trị chung và quản trị công ty
Phần mềm dùng chung cho **3 công ty**, mỗi công ty một bộ dữ liệu riêng (nhân viên, phòng / đội, chấm công, bảng lương,
cài đặt, bản sao lưu, hồ sơ scan):
1. **CNHG** – Công ty TNHH MTV Cấp nước Hậu Giang (dữ liệu đang dùng từ trước giữ nguyên ở công ty này);
2. **HAWASUCO** – Công ty Cổ phần Cấp thoát nước - Công trình đô thị Hậu Giang;
3. **CTĐT HG** – Công ty TNHH MTV Công trình đô thị Hậu Giang.

| Tài khoản | Làm được |
|---|---|
| **Quản trị chung** | Mọi công ty: đổi công ty bằng nút tên công ty trên thanh tiêu đề, quản lý tài khoản của mọi công ty, danh sách công ty, trợ lý ảo AI |
| **Quản trị công ty** | Toàn quyền trong **1 công ty**: dữ liệu, tài khoản, sao lưu, nhật ký của công ty đó – không thấy công ty khác |
| Cấp công ty, cấp phòng / đội | Như trước, trong công ty của tài khoản |

- Tạo **quản trị công ty**: quản trị chung → **Thêm tài khoản** → *Mẫu phân quyền*: **Quản trị công ty** → ô **Công ty** chọn công ty → **Lưu**.
- Tạo **quản trị chung** khác: *Mẫu phân quyền*: **Quản trị chung** (ô Công ty: *Mọi công ty*). Phải còn ít nhất 1 quản trị chung.
- Tài khoản tạo trước khi có nhiều công ty: tài khoản quản trị thành **quản trị chung**, tài khoản khác thuộc **CNHG** (công ty đầu tiên trong danh sách).
- Máy chủ kiểm tra công ty của từng yêu cầu: tài khoản của công ty này không đọc, không sửa được dữ liệu công ty khác.
- Lần đầu mở một công ty chưa có dữ liệu: chọn **Dùng thiết lập giống …** (chép cài đặt, ký hiệu chấm công, phụ cấp, thang bảng lương,
  mức lương theo kỳ, ngày lễ – không chép nhân viên), nhập file sao lưu, dữ liệu trống hoặc dữ liệu mẫu.
- Quản trị chung đổi tên, thêm công ty ở thẻ **Các công ty trong hệ thống** (Cài đặt & dữ liệu → Dữ liệu & tài khoản).

## Thêm tài khoản
1. Đăng nhập bằng tài khoản **quản trị** → **Cài đặt & dữ liệu** → thẻ **Dữ liệu & tài khoản** → mục *Tài khoản đăng nhập*.
2. Bấm **Thêm tài khoản**: nhập *Tên đăng nhập* (không dấu cách, vd `chamcong.d1`), *Mật khẩu* (ít nhất 6 ký tự).
3. Chọn **Mẫu phân quyền** để điền nhanh, hoặc tự chọn:
   - **Công ty** (chỉ quản trị chung thấy): công ty của tài khoản; *Mọi công ty* = quản trị chung.
   - **Cấp**: *Quản trị* · *Cấp công ty* (mọi phòng, đội) · *Cấp phòng / đội* (đánh dấu các đơn vị được giao).
   - **Quyền từng phần** – Không / Xem / Sửa: *Chấm công*, *Nhân sự*, *Tiền lương*, *Thiết lập*
     (cấp phòng / đội: tiền lương tối đa *Xem*, không có thiết lập).
4. **Lưu**. Người dùng đăng nhập rồi tự đổi mật khẩu.

## Tạo nhanh cho tất cả phòng / đội
**Tạo tài khoản cho từng phòng / đội…** → chọn quyền (mặc định trưởng phòng / đội trưởng) → đánh dấu đơn vị → **Tạo tài khoản**.
Mật khẩu ngẫu nhiên **chỉ hiện 1 lần** – bấm **In danh sách** để phát.

## Mẫu phân quyền
| Mẫu | Phạm vi | Chấm công | Nhân sự | Tiền lương | Thiết lập |
|---|---|---|---|---|---|
| Quản trị chung | Mọi công ty | Sửa | Sửa | Sửa | Sửa |
| Quản trị công ty | 1 công ty | Sửa | Sửa | Sửa | Sửa |
| Kế toán tiền lương | Công ty | Xem | Xem | Sửa | Sửa |
| Cán bộ tổ chức – nhân sự | Công ty | Sửa | Sửa | Xem | Xem |
| Lãnh đạo | Công ty | Xem | Xem | Xem | Xem |
| Trưởng phòng, đội trưởng | Đơn vị | Sửa | Sửa | Xem | – |
| Chấm công đơn vị | Đơn vị | Sửa | – | – | – |

## Không thêm được tài khoản?
- Đang **chạy 1 file trên máy** (mở tệp `.html`): không có tài khoản – phải dùng bản trên máy chủ.
- Không phải tài khoản **quản trị**: thẻ *Dữ liệu & tài khoản* không có mục tài khoản – nhờ người quản trị.
- Báo lỗi khi lưu – đọc dòng báo đỏ góc phải dưới:
  - *Tên đăng nhập 2–40 ký tự, không có dấu cách* → bỏ dấu cách (vd `chamcong.doi1`).
  - *Mật khẩu phải có ít nhất 6 ký tự*.
  - *Chọn ít nhất 1 phòng / đội…* → tài khoản cấp phòng / đội phải đánh dấu đơn vị được giao.
  - *Chọn ít nhất 1 quyền Xem hoặc Sửa*.
- Vừa cập nhật phần mềm mà máy chủ vẫn chạy bản cũ: chạy lại `CaiDat-MayChu-IIS.bat` của bộ cài mới (dữ liệu, tài khoản giữ nguyên).

> Máy chủ kiểm tra lại quyền: phần không được xem thì không gửi về máy; phần chỉ được xem thì không lưu thay đổi;
> tài khoản đội không sửa được người ngoài đội, không sửa kỳ đã chốt.
