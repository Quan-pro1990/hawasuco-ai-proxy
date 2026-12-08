'use strict';
// Job thông báo tiền nước: gửi ZNS cho khách đang liên kết có công nợ > 0.
// Mỗi khách chỉ nhận một thông báo cho một kỳ (period, vd "2026-12"); chạy lại không gửi trùng.

const fmtTien = (n) => Number(n).toLocaleString('vi-VN') + ' đ';

async function chayThongBao({ store, congno, zns, period, dryRun = false, linkTraCuu = '', log = console.log }) {
  const ket = { tong: 0, gui: 0, bo: 0, daGui: 0, loi: 0, mau: [] };

  for (const [zaloId, l] of store.activeLinks()) {
    ket.tong++;
    const khoa = `${zaloId}:${l.maKH}`;
    if (store.wasSent(period, khoa)) { ket.daGui++; continue; }

    let cn;
    try { cn = await congno.get(l.maKH); } catch (e) { ket.loi++; log(`[loi-congno] ${l.maKH}: ${e.message}`); continue; }
    if (!cn || !(cn.tong > 0)) { ket.bo++; continue; }

    const kyMoi = cn.ky && cn.ky[0] ? cn.ky[0] : {};
    const data = {
      ma_kh: l.maKH,
      ky: kyMoi.ky || period,
      so_tien: fmtTien(cn.tong),
      han_tt: kyMoi.hanTT || '',
      link: linkTraCuu,
    };

    if (dryRun) {
      ket.gui++;
      if (ket.mau.length < 3) ket.mau.push({ zaloId, ...data });
      continue;
    }
    try {
      await zns.send(l.sdt, data, `${period}-${l.maKH}`);
      store.markSent(period, khoa);
      ket.gui++;
    } catch (e) {
      ket.loi++;
      log(`[loi-zns] ${l.maKH}: ${e.message}`);
    }
  }
  return ket;
}

module.exports = { chayThongBao, fmtTien };
