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
  và hàm `dong()` trong `lib/tracuu.js`; sửa theo WSDL nếu tên khác.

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

## Liên kết khách hàng và thông báo tiền nước

Khách tự liên kết trong OA:

- `LIENKET <Mã KH> <SĐT>`: kiểm tra mã và SĐT với eBill, khớp thì lưu liên kết.
- `HUYLIENKET`: hủy liên kết, không nhận thông báo nữa.

Thông báo tiền gửi bằng ZNS (không dùng tin CS, vì tin CS chỉ gửi được trong thời gian ngắn sau khi khách nhắn):

```bash
node scripts/thongbao.js --ky 2026-12 --dry-run   # xem trước danh sách, không gửi
node scripts/thongbao.js --ky 2026-12             # gửi thật
```

Yêu cầu:

1. `CONGNO_FILE`: file JSON công nợ theo mã KH. Hiện chưa có API công nợ, nên cần xuất file từ phần mềm quản lý khách hàng trước mỗi đợt.
2. `ZNS_TEMPLATE_ID`: template ZNS đã duyệt, có các biến `ma_kh`, `ky`, `so_tien`, `han_tt`, `link`.
3. Đặt lệnh trên vào cron hằng tháng (ví dụ ngày 5, 08:00).

Quy tắc:

- Mỗi khách chỉ nhận một thông báo cho mỗi kỳ. Chạy lại không gửi trùng.
- Lỗi của một khách không làm dừng cả đợt. Khách lỗi được ghi log và thử lại ở đợt sau.
- Dữ liệu liên kết lưu tại `STORE_FILE` (mode 600, nằm trong `data/`).

**Chưa kiểm chứng:** endpoint ZNS (`lib/zns.js`) và định dạng phản hồi được viết từ kiến thức chung về Zalo; cần đối chiếu trên developers.zalo.me và đặt đúng `ZNS_URL` trước khi gửi thật.

## Đọc công nợ trực tiếp từ phần mềm quản lý khách hàng (QLKH)

Mặc định job thông báo đọc công nợ từ file JSON. Để đọc trực tiếp từ CSDL QLKH (SQL Server):

1. IT cấp một **tài khoản chỉ đọc** cho QLKH (chỉ có quyền SELECT trên bảng cần dùng).
2. Viết câu truy vấn theo mẫu `config/congno.sql.example`, thay tên bảng và cột thật. Quy ước: một tham số `@MaKH`, trả về các cột `ky`, `so_tien`, `han_tt`.
3. Trong `.env`, đặt `CONGNO_SOURCE=sql`, điền `QLKH_SERVER`, `QLKH_DATABASE`, `QLKH_USER`, `QLKH_PASSWORD`, `CONGNO_SQL_FILE`.
4. Chạy thử: `node scripts/thongbao.js --ky 2026-12 --dry-run`. Kiểm tra số khách và số tiền có đúng với phần mềm không trước khi gửi thật.

Dịch vụ từ chối câu truy vấn có lệnh ghi (INSERT, UPDATE, DELETE, SELECT INTO, EXEC...) hoặc có nhiều câu lệnh.
Mật khẩu chỉ nằm trong biến môi trường, không ghi vào code hay repo.

## Lịch gửi 2 lần mỗi tháng

Lần 1 gửi cho tất cả khách còn nợ. Lần 2 nhắc lại cho khách vẫn còn nợ (khách đã gửi ở lần 1 vẫn được gửi lại ở lần 2, vì mỗi lần có khóa riêng).

Đặt trong `.env` (giống cấu hình hệ thống cũ):

```
NGAYSEGUI=5        # ngày gửi lần 1
NGAYSEGUILANHAI=20 # ngày gửi lần 2
GIOGUILANHAI=8     # giờ gửi (cả hai lần)
```

Cron trên máy chủ (đổi giá trị theo `.env`; nên đặt múi giờ Việt Nam):

```bash
CRON_TZ=Asia/Ho_Chi_Minh
0 8 5 * *   cd /duong-dan/zalo-oa-tracuu && node scripts/thongbao.js --dot 1 >> data/thongbao.log 2>&1
0 8 20 * *  cd /duong-dan/zalo-oa-tracuu && node scripts/thongbao.js --dot 2 >> data/thongbao.log 2>&1
```

Trước khi bật, chạy `--dot 1 --dry-run` để xem danh sách. Lệnh cron phải khớp với `NGAYSEGUI`, `NGAYSEGUILANHAI`, `GIOGUILANHAI`.

## Một Zalo liên kết nhiều mã khách hàng

- `LIENKET <Mã KH> <SĐT>`: thêm một mã. Mỗi mã kiểm tra riêng với SĐT của nó.
- `DANHSACH`: xem các mã đang liên kết.
- `HUYLIENKET <Mã KH>`: hủy một mã. Nếu chỉ còn một mã, có thể gửi `HUYLIENKET` không kèm mã.
- Số mã tối đa mỗi Zalo: `MAX_MA_KH` (mặc định 10).
- Mỗi mã nhận thông báo riêng, theo SĐT đã đăng ký cho mã đó.

## Cài đặt trên máy Windows (một lần bấm)

1. Chép cả thư mục `zalo-oa-tracuu` vào máy chủ (ví dụ `D:\ZaloOA-TraCuu`).
2. Bấm đúp **`cai-dat.cmd`**. Chọn **Yes** khi Windows hỏi quyền Administrator.
3. Khi được hỏi, nhập các thông tin Zalo (App ID, Secret Key, Refresh token, ID template ZNS).
4. Khi được hỏi đường dẫn `Web.config` của hệ thống cũ, kéo file đó vào cửa sổ rồi Enter. Trình cài đặt tự lấy thông tin kết nối QLKH, mật khẩu không hiển thị. Để trống nếu muốn bỏ qua.

Trình cài đặt sẽ: cài Node.js nếu chưa có, cài thư viện, tạo `.env`, đăng ký dịch vụ chạy khi máy khởi động, đăng ký lịch gửi thông báo theo `NGAYSEGUI` và `NGAYSEGUILANHAI`, rồi kiểm tra dịch vụ.

Vẫn cần làm ngoài máy: tên miền HTTPS trỏ về máy chủ và chuyển tiếp cổng 443 (IT thực hiện).

**Chưa hoàn tất:** kết nối QLKH đã lấy được, nhưng câu truy vấn công nợ (`config/congno.sql`) chưa có vì chưa biết tên bảng và thủ tục thật trong CSDL EOSHG. Trước khi chuyển `CONGNO_SOURCE=sql`, cần IT cung cấp câu truy vấn hoặc tên thủ tục công nợ. Cho đến lúc đó, job vẫn dùng file `data/congno.json`.
