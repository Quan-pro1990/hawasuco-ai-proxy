'use strict';
// Logic tra cứu hóa đơn khi khách nhắn tin vào Zalo OA.
// Khách gửi: TRACUU <Mã khách hàng> <Số điện thoại đã đăng ký>

const { pick } = require('./xml');

const MAU = 'TRACUU <Mã khách hàng> <Số điện thoại đã đăng ký>\nVí dụ: TRACUU KH00123 0912345678';
const HUONG_DAN = 'Chào bạn! Để tra cứu hóa đơn điện tử, vui lòng gửi theo mẫu:\n' + MAU;
const KHONG_KHOP = 'Không tìm thấy khách hàng khớp với mã và số điện thoại. Vui lòng kiểm tra lại.';
const SO_HD_TOI_DA = 5;

const LENH = /^\s*(?:tra\s*cuu|tc)\s+(\S+)\s+(.+?)\s*$/i;

const digits = (s) => String(s || '').replace(/\D/g, '');

function parseCommand(text) {
  const m = LENH.exec(String(text || ''));
  if (!m) return null;
  return { maKH: m[1].trim(), sdt: digits(m[2]) };
}

// So khớp số điện thoại theo 9 số cuối (bỏ qua số 0 đầu / mã quốc gia 84).
function sdtKhop(a, b) {
  const x = digits(a), y = digits(b);
  if (x.length < 9 || y.length < 9) return false;
  return x.slice(-9) === y.slice(-9);
}

// Giới hạn số lần tra cứu theo người dùng Zalo để tránh dò mã khách hàng.
class Limiter {
  constructor(max = 5, windowMs = 10 * 60 * 1000) {
    this.max = max;
    this.windowMs = windowMs;
    this.hits = new Map();
  }
  allow(key, now = Date.now()) {
    const arr = (this.hits.get(key) || []).filter((t) => now - t < this.windowMs);
    if (arr.length >= this.max) { this.hits.set(key, arr); return false; }
    arr.push(now);
    this.hits.set(key, arr);
    return true;
  }
}

function dong(hd, linkFor) {
  const nam = pick(hd, ['NAM']);
  const thang = pick(hd, ['THANG']);
  const idhd = pick(hd, ['IDHD']);
  const soHd = pick(hd, ['SoHD', 'SoHoaDon', 'SoHDDT']) || idhd;
  const tien = pick(hd, ['TongTien', 'ThanhTien', 'TienThanhToan']);
  const ngay = pick(hd, ['NgayLap', 'NgayHD']);
  const head = `Kỳ ${thang}/${nam} · Số HĐ ${soHd}` + (ngay ? ` · ngày ${ngay}` : '') + (tien ? ` · ${tien}` : '');
  return {
    head,
    pdf: linkFor({ nam, thang, idhd, loai: 'pdf' }),
    xml: linkFor({ nam, thang, idhd, loai: 'xml' }),
  };
}

// deps: { ebill, zalo, linkFor(data)->url, limiter }
function createTraCuu(deps) {
  const { ebill, zalo, linkFor, limiter } = deps;

  return async function xuLy(userId, text) {
    const send = (t) => zalo.sendText(userId, t);
    const cmd = parseCommand(text);
    if (!cmd) return send(HUONG_DAN);

    if (limiter && !limiter.allow(String(userId))) {
      return send('Bạn đã tra cứu quá nhiều lần. Vui lòng thử lại sau ít phút.');
    }

    // Cùng một thông báo cho cả "sai mã" lẫn "sai số điện thoại" để không lộ thông tin khách hàng.
    const ds = await ebill.khachHangTim({ maKH: cmd.maKH });
    const kh = ds.find((k) => pick(k, ['MaKH', 'MaKhachHang', 'MA_KH']).toUpperCase() === cmd.maKH.toUpperCase());
    if (!kh || !sdtKhop(pick(kh, ['DienThoai', 'SoDienThoai', 'SDT', 'DT']), cmd.sdt)) {
      return send(KHONG_KHOP);
    }

    const idkh = pick(kh, ['IDKH', 'ID']);
    const hds = (await ebill.hoaDonList(idkh)).filter((h) => pick(h, ['IDHD']));
    if (!hds.length) return send('Chưa có hóa đơn điện tử nào cho mã khách hàng này.');

    const list = hds.slice(0, SO_HD_TOI_DA).map((h) => dong(h, linkFor));
    await send(
      `Tra cứu thành công. ${list.length} hóa đơn gần nhất:\n\n` +
      list.map((d, i) => `${i + 1}. ${d.head}\n   PDF: ${d.pdf}\n   XML: ${d.xml}`).join('\n\n') +
      '\n\nLiên kết có hiệu lực trong 24 giờ.'
    );
  };
}

module.exports = { parseCommand, sdtKhop, Limiter, createTraCuu, HUONG_DAN };
