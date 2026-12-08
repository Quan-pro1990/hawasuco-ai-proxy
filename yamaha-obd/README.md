# Đọc và xoá mã lỗi xe Yamaha

Phần mềm đọc mã lỗi (DTC), xem đèn báo lỗi (MIL) và xoá lỗi qua adapter **ELM327**
theo chuẩn OBD-II.

## Thành phần

| File | Vai trò |
|---|---|
| `obd_core.py` | Lõi giao thức: gửi lệnh, giải mã mã lỗi, bảng mô tả tiếng Việt, giả lập ECU |
| `dtc_tool.py` | Công cụ dòng lệnh: `scan` (đọc) và `clear` (xoá) |
| `dtc_gui.py` | Giao diện đồ hoạ Tkinter |
| `test_obd_core.py` | Kiểm thử bằng giả lập |

## Cài đặt

Yêu cầu Python 3.9 trở lên. Chỉ cần `pyserial` để nói chuyện với adapter thật:

```bash
pip install pyserial
```

Giao diện Tkinter có sẵn trong bản Python chuẩn trên Windows và macOS.

## Cách dùng

Kết nối adapter ELM327 (USB hoặc Bluetooth đã ghép cặp), bật khoá điện (không cần nổ máy),
rồi xác định cổng: Windows dùng `COM3`, `COM4`..., Linux dùng `/dev/rfcomm0` hoặc `/dev/ttyUSB0`.

```bash
# Đọc lỗi
python dtc_tool.py scan --cong COM3

# Xoá lỗi (sẽ hỏi xác nhận; thêm --yes để bỏ qua hỏi)
python dtc_tool.py clear --cong COM3

# Thử phần mềm khi không có xe: dùng giả lập ECU
python dtc_tool.py scan --sim

# Mở giao diện đồ hoạ
python dtc_gui.py

# Chạy kiểm thử
python -m unittest -v test_obd_core
```

## Lưu ý quan trọng

- **Ghi lại mã lỗi trước khi xoá.** Xoá lỗi chỉ xoá bản ghi và tắt đèn; nguyên nhân vẫn còn.
  Lỗi có thể quay lại ngay hoặc sau vài chuyến chạy.
- **Tương thích với xe Yamaha chưa được kiểm chứng trên xe thật.** Phần mềm dùng lệnh OBD-II chuẩn
  (mode 01, 03, 04, 07). Nhiều xe Yamaha EFI dùng giao thức K-line (ISO 14230 / KWP2000) hoặc giao thức
  riêng, và đầu nối không phải OBD-II 16 chân. Cần kiểm tra loại đầu nối và đời xe trước khi dùng.
  Nếu adapter không đọc được, dùng phần mềm chẩn đoán chính hãng **YDT (Yamaha Diagnostic Tool)**.
- **Mã riêng của Yamaha** (thường là P1xxx hoặc mã nhà sản xuất khác) không có trong bảng mô tả
  `MO_TA_MA` của `obd_core.py`. Phần mềm sẽ báo "Chưa có trong bảng mô tả". Bổ sung mô tả khi đã tra được
  trong tài liệu sửa chữa.
- Ngắt kết nối khi không dùng nữa để tránh hao ắc quy.

## Mở rộng

- Thêm mô tả mã: sửa `MO_TA_MA` trong `obd_core.py`.
- Thêm giao thức K-line: viết một lớp `TransportBase` mới trong `obd_core.py` và truyền vào `Obd`.
  Phần giải mã mã lỗi và xoá lỗi giữ nguyên.
