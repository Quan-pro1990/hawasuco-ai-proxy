# Zalo OA tra cứu hóa đơn điện tử

Khách hàng nhắn tin vào Zalo OA **3108780914212871878** theo mẫu:

```
TRACUU <Mã khách hàng> <Số điện thoại đã đăng ký>
```

Máy chủ kiểm tra mã + số điện thoại qua eBillTracking (`KHGetList` → `TTGetList`), rồi gửi lại
5 hóa đơn gần nhất kèm liên kết tải PDF / XML (`HDDTGet` / `INVGet`). Liên kết ký HMAC, hết hạn sau 24 giờ,
tên file ngẫu nhiên.

Luồng: `Khách → Zalo OA → POST /zalo/webhook → eBillTracking (SOAP) → tin nhắn trả lời`.

## Cần làm trước (phải tự thực hiện, không thể làm thay từ máy chủ)

1. Đăng nhập tài khoản quản trị của OA 3108780914212871878 và tạo / liên kết **Zalo App** tại developers.zalo.me.
2. Trong app: lấy **App ID** và **Secret Key**.
3. Đặt **Webhook URL** = `https://<tên-miền-của-bạn>/zalo/webhook`, bật sự kiện `follow` và `user_send_text`.
4. Chạy luồng OAuth của OA để lấy **refresh token** (dùng một lần, điền vào `ZALO_REFRESH_TOKEN`).
5. Máy chủ phải có HTTPS công khai (Zalo chỉ gọi webhook HTTPS). Đặt IIS hoặc Nginx làm reverse proxy trước cổng 3000.

## Chạy

```bash
cp .env.example .env        # điền giá trị thật, không commit file .env
npm test                    # chạy unit test (không cần mạng)
npm start
```

Yêu cầu Node.js 18.17 trở lên, không có thư viện ngoài.

## Trước khi bật thật: xác nhận với hệ thống eBill

Môi trường phát triển không truy cập được `eos.capnuochaugiang.vn:9999` nên các tên tham số và tên phần tử
trong `lib/ebill.js` lấy đúng theo tài liệu, **chưa kiểm chứng với WSDL thật**. Chạy:

```bash
npm run wsdl
```

Đối chiếu kết quả và sửa nếu khác:

- Tham số `KHGetList` (đang dùng `maKH`, `tenKH`, `maKV`), `TTGetList` (`IDKH`), `HDDTGet` / `INVGet` (`NAM`, `THANG`, `IDHD`).
- Tên phần tử bản ghi trong XML trả về: đặt `EBILL_TAG_KH` và `EBILL_TAG_HD` trong `.env`.
- Tên trường khách hàng dùng để so khớp (`MaKH`, `DienThoai`, `IDKH`) và trường hóa đơn (`SoHD`, `TongTien`, `NgayLap`) nằm trong `lib/tracuu.js`
  và `lib/tracuu.js → dong()`; sửa theo WSDL nếu tên khác.

Lưu ý phân trang: tài liệu ghi danh sách hóa đơn có phân trang 10 dòng/trang. Bản hiện tại chỉ lấy trang đầu
(và chỉ hiển thị 5 hóa đơn mới nhất). Nếu cần tra cứu sâu hơn, bổ sung tham số trang.

## Điểm cần kiểm chứng với Zalo

Phần xác thực webhook theo công thức `mac = sha256(appId + body + timestamp + secretKey)` trong header
`X-ZEvent-Signature`, cùng endpoint và cấu trúc sự kiện trong `lib/zalo.js`, được viết từ kiến thức về Zalo OA API v3
và chưa đối chiếu với tài liệu hiện hành. Hãy kiểm tra lại trên developers.zalo.me trước khi đưa vào sử dụng.
Zalo có thể yêu cầu xác minh tên miền bằng một file đặt ở gốc website.

## Bảo mật

- Tra cứu chỉ trả hóa đơn khi **mã khách hàng và số điện thoại khớp**. Cả hai trường hợp sai đều trả cùng một thông báo,
  nên không thể dò xem một mã có tồn tại hay không.
- Giới hạn 5 lần tra cứu / 10 phút cho mỗi người dùng Zalo (bộ nhớ trong process; nếu chạy nhiều process cần chuyển sang kho dùng chung).
- Webhook từ chối mọi yêu cầu sai chữ ký và kiểm tra `recipient.id` đúng OA ID.
- Liên kết tải hóa đơn được ký bằng `LINK_SECRET`; đổi khóa là vô hiệu toàn bộ liên kết cũ.
- Không ghi bí mật vào code. Token Zalo được lưu trong `data/zalo_tokens.json` (mode 600, đã nằm trong `.gitignore`).

## Cấu trúc

```
server.js          HTTP: webhook Zalo, tải hóa đơn, health
lib/config.js      đọc biến môi trường, kiểm tra thiếu cấu hình
lib/zalo.js        xác thực webhook, làm mới token, gửi tin CS
lib/ebill.js       client SOAP eBillTracking (KHGetList, TTGetList, HDDTGet, INVGet)
lib/tracuu.js      phân tích lệnh TRACUU, logic tra cứu, giới hạn tần suất
lib/link.js        liên kết tải có chữ ký và hạn
lib/xml.js         đọc / ghi XML tối thiểu
scripts/wsdl.js    đọc WSDL để đối chiếu tên hàm
test/              unit test (node --test)
```
