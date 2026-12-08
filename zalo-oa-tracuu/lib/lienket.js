'use strict';
// Liên kết khách hàng với Zalo (một Zalo có thể liên kết nhiều mã khách hàng):
//   LIENKET <Mã KH> <SĐT>        thêm một mã
//   HUYLIENKET <Mã KH>           hủy một mã (có thể bỏ mã nếu chỉ còn một mã)
//   DANHSACH                     xem các mã đang liên kết
const { pick } = require('./xml');
const { sdtKhop } = require('./tracuu');
const { MAX_MA_KH } = require('./store');

const LK = /^\s*(?:lien\s*ket|lienket)\s+(\S+)\s+(.+?)\s*$/i;
const HUY = /^\s*(?:huy\s*lien\s*ket|huylienket)(?:\s+(\S+))?\s*$/i;
const DS = /^\s*(?:danh\s*sach|danhsach|dskh)\s*$/i;

function parseLienKet(text) {
  const m = LK.exec(String(text || ''));
  return m ? { maKH: m[1].trim(), sdt: m[2].replace(/\D/g, '') } : null;
}

// Trả về { maKH: string|null } nếu là lệnh hủy, ngược lại null.
function parseHuy(text) {
  const m = HUY.exec(String(text || ''));
  if (!m) return null;
  return { maKH: m[1] ? m[1].trim() : null };
}

const laDanhSach = (text) => DS.test(String(text || ''));

const KHONG_KHOP = 'Không tìm thấy khách hàng khớp với mã và số điện thoại. Vui lòng kiểm tra lại.';
const HUONG_DAN_LK =
  'Để nhận thông báo tiền nước, vui lòng gửi:\nLIENKET <Mã khách hàng> <Số điện thoại đã đăng ký>\n' +
  'Ví dụ: LIENKET KH00123 0912345678\n' +
  'Có nhiều mã khách hàng thì gửi LIENKET cho từng mã.\nGửi DANHSACH để xem các mã đã liên kết.';

// deps: { ebill, zalo, store, tracuu(handler tra cứu) }
function createLienKet(deps) {
  const { ebill, zalo, store, tracuu } = deps;

  async function timKhach(maKH, sdt) {
    const ds = await ebill.khachHangTim({ maKH });
    const kh = ds.find((k) => pick(k, ['MaKH', 'MaKhachHang', 'MA_KH']).toUpperCase() === maKH.toUpperCase());
    if (!kh) return null;
    if (!sdtKhop(pick(kh, ['DienThoai', 'SoDienThoai', 'SDT', 'DT']), sdt)) return null;
    return kh;
  }

  const dsMa = (userId) => store.listar(userId).map((l) => l.maKH);

  return async function xuLyTin(userId, text) {
    const send = (t) => zalo.sendText(userId, t);

    const lk = parseLienKet(text);
    if (lk) {
      if (lk.sdt.length < 9) return send('Số điện thoại chưa đúng. ' + HUONG_DAN_LK);
      const ma = lk.maKH.toUpperCase();
      if (store.tim(userId, ma)?.hoatDong) {
        return send(`Mã ${ma} đã được liên kết trước đó.`);
      }
      const kh = await timKhach(ma, lk.sdt);
      if (!kh) return send(KHONG_KHOP);
      const kq = store.link(userId, { maKH: ma, sdt: lk.sdt });
      if (kq === 'vuot-gioi-han') {
        return send(`Mỗi người dùng liên kết tối đa ${MAX_MA_KH} mã khách hàng. Gửi HUYLIENKET <Mã KH> để bỏ bớt mã.`);
      }
      if (kq === 'da-co') return send(`Mã ${ma} đã được liên kết trước đó.`);
      return send(`Đã liên kết mã khách hàng ${ma}. Bạn sẽ nhận thông báo tiền nước của mã này khi có công nợ.\n` +
        `Các mã đang liên kết: ${dsMa(userId).join(', ')}`);
    }

    const huy = parseHuy(text);
    if (huy) {
      const ds = dsMa(userId);
      if (ds.length === 0) return send('Bạn chưa liên kết mã khách hàng nào.');
      let ma = huy.maKH ? huy.maKH.toUpperCase() : null;
      if (!ma) {
        if (ds.length > 1) {
          return send(`Bạn đang liên kết nhiều mã: ${ds.join(', ')}.\nGửi HUYLIENKET <Mã KH> để hủy từng mã.`);
        }
        ma = ds[0];
      }
      if (!store.unlink(userId, ma)) return send(`Mã ${ma} chưa được liên kết.`);
      const con = dsMa(userId);
      return send(`Đã hủy nhận thông báo của mã ${ma}.` +
        (con.length ? ` Còn lại: ${con.join(', ')}.` : ''));
    }

    if (laDanhSach(text)) {
      const ds = dsMa(userId);
      return send(ds.length ? `Các mã đang liên kết: ${ds.join(', ')}` : 'Bạn chưa liên kết mã khách hàng nào.');
    }

    // Mọi tin khác (TRACUU hoặc không hợp lệ) để luồng tra cứu xử lý.
    return tracuu(userId, text);
  };
}

module.exports = { createLienKet, parseLienKet, parseHuy, laDanhSach, HUONG_DAN_LK };
