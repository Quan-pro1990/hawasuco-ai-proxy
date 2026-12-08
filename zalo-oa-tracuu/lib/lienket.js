'use strict';
// Liên kết khách hàng với Zalo: LIENKET <Mã KH> <SĐT>, HUYLIENKET.
// Kiểm tra mã + SĐT với phần mềm trước khi lưu, cùng quy tắc với tra cứu.
const { pick } = require('./xml');
const { sdtKhop } = require('./tracuu');

const LK = /^\s*(?:lien\s*ket|lienket)\s+(\S+)\s+(.+?)\s*$/i;
const HUY = /^\s*(?:huy\s*lien\s*ket|huylienket)\s*$/i;

function parseLienKet(text) {
  const m = LK.exec(String(text || ''));
  return m ? { maKH: m[1].trim(), sdt: m[2].replace(/\D/g, '') } : null;
}

const laHuy = (text) => HUY.test(String(text || ''));

const KHONG_KHOP = 'Không tìm thấy khách hàng khớp với mã và số điện thoại. Vui lòng kiểm tra lại.';
const HUONG_DAN_LK =
  'Để nhận thông báo tiền nước, vui lòng gửi:\nLIENKET <Mã khách hàng> <Số điện thoại đã đăng ký>\n' +
  'Ví dụ: LIENKET KH00123 0912345678\nGửi HUYLIENKET để hủy nhận thông báo.';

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

  return async function xuLyTin(userId, text) {
    const send = (t) => zalo.sendText(userId, t);

    const lk = parseLienKet(text);
    if (lk) {
      if (lk.sdt.length < 9) return send('Số điện thoại chưa đúng. ' + HUONG_DAN_LK);
      const kh = await timKhach(lk.maKH, lk.sdt);
      if (!kh) return send(KHONG_KHOP);
      store.link(userId, { maKH: lk.maKH.toUpperCase(), sdt: lk.sdt });
      return send(`Đã liên kết mã khách hàng ${lk.maKH.toUpperCase()}. Bạn sẽ nhận thông báo tiền nước khi có công nợ.\nGửi HUYLIENKET để hủy.`);
    }

    if (laHuy(text)) {
      const ok = store.unlink(userId);
      return send(ok ? 'Đã hủy nhận thông báo tiền nước.' : 'Bạn chưa liên kết mã khách hàng nào.');
    }

    // Mọi tin khác (TRACUU hoặc không hợp lệ) để luồng tra cứu xử lý.
    return tracuu(userId, text);
  };
}

module.exports = { createLienKet, parseLienKet, laHuy, HUONG_DAN_LK };
