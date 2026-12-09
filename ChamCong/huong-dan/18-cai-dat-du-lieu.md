# Cài đặt & dữ liệu
<!-- trang: caidat | nhom: Thiết lập -->

**Dùng để:** các tham số chung của đơn vị và sao lưu dữ liệu.

> Mỗi công ty (CNHG, HAWASUCO, CTĐT HG) có cài đặt riêng. Đổi công ty: nút **tên công ty** trên thanh tiêu đề.
> Chạy 1 file trên máy: thêm, đổi tên công ty ở cuối thẻ *Đơn vị & chữ ký* (**Các công ty trong hệ thống**).

## Các thẻ
- **Đơn vị & chữ ký**: logo, logo chìm trên phiếu lương (mặc định logo, kèm chữ dưới logo nếu có; chọn ảnh khác hoặc không in),
  **chữ dưới logo** (chữ xanh dương dưới con dấu, mặc định *HAWASUCO* cho cả 3 công ty; để trống = chỉ có con dấu), tên đơn vị, mã số thuế, địa chỉ, địa danh, mẫu biểu (TT 133 / TT 200), tiêu đề bảng lương,
  ô **Có các đội** (CNHG và CTĐT HG bật – gọi đơn vị là *phòng / đội*; HAWASUCO – Công ty Cổ phần tắt – gọi là *phòng, ban* trên mọi màn hình, bản in và file Excel),
  người ký bảng lương và bảng chấm công; bật / tắt **nói câu hỏi bằng micro** cho trợ lý ảo.
- **Giao diện** (của máy đang dùng, mỗi máy nhớ riêng; khi in luôn dùng màu gốc):
  **kiểu giao diện** – *Hiện đại*, **Giống Quản lý công văn** (phẳng, gọn như phần mềm Quản lý công văn, Thất thoát nước; chọn kiểu này thì
  bảng màu tự đổi sang *Công văn*) hoặc **Ban đầu** (giao diện lúc đầu của phần mềm, màu gốc), có hình xem trước; *Sáng*, *Tối (dịu mắt)* hoặc *Theo Windows*; **bảng màu** (10 màu có sẵn hoặc *Màu khác…*);
  **cỡ chữ** (Nhỏ / Vừa / Lớn / Rất lớn); **mật độ hiển thị** (Thoáng / Gọn); nút *Về giao diện mặc định*.
  Đổi nhanh bằng nút **Giao diện** (biểu tượng bảng màu) và nút mặt trăng / mặt trời trên thanh tiêu đề – mọi tài khoản đều dùng được.
- **Kỳ công & giờ làm**: ngày bắt đầu kỳ công (mặc định 21), ngày nghỉ hằng tuần, thứ bảy nửa ngày, phép năm cơ bản (12 ngày) và số năm thâm niên được cộng 1 ngày phép (5 năm),
  giờ vào – ra, ngưỡng đủ / nửa công, làm thêm, *không trả lương thời gian quá công chuẩn*.
- **Lương & làm thêm**: hệ số làm thêm (150 / 200 / 300%), giờ ban đêm (22:00 – 06:00) và hệ số làm thêm ban đêm (200%; đêm ngày lễ, Tết theo hệ số ngày lễ),
  cảnh báo làm thêm vượt 40 giờ/tháng, tiền làm thêm chi bảng riêng, ngừng việc, hệ số đi làm ngày lễ / Tết,
  **thử việc** (% lương mặc định, không đóng BH khi thử việc), làm tròn, phạt đi muộn,
  **Có chấm công, lương sản phẩm** (CNHG bật; HAWASUCO và CTĐT HG tắt – ẩn thẻ *Sản phẩm (ghi TLK)*, ký hiệu *SP*, cột *Lương sản phẩm*).
- **Bảo hiểm & công đoàn**: tỷ lệ đóng, vùng và lương tối thiểu vùng, lương cơ sở (ẩn khi công ty không dùng), ngưỡng nghỉ không lương không đóng BH,
  **Lương đóng BH theo bậc lương hiện tại** (mặc định bật).
- **Thuế TNCN**: giảm trừ bản thân, người phụ thuộc, biểu thuế lũy tiến, khấu trừ 10%.
- **Sao lưu dữ liệu** (trên máy chủ: **Dữ liệu & tài khoản**): sao lưu ra file / khôi phục; trên máy chủ còn có bản sao lưu hằng ngày
  (thẻ *Nơi lưu dữ liệu và bản sao lưu* cho biết dữ liệu nằm ở ổ nào, còn trống bao nhiêu; nằm ở ổ C thì cảnh báo và chỉ cách chuyển sang ổ D),
  **tài khoản đăng nhập** và nhật ký – xem [Tài khoản & phân quyền](#huongdan?p=tai-khoan-phan-quyen); khung **Trợ lý ảo AI (Claude)** để bật bộ não AI
  cho trợ lý (khóa API hoặc máy chủ AI trung gian) – xem [Trợ lý ảo](#huongdan?p=tro-ly-ao).

> Thay đổi tỷ lệ, mức pháp lý chỉ ảnh hưởng các kỳ chưa chốt. Lương cơ sở đổi từ một tháng: dùng [Mức lương theo kỳ](#mucluong).
