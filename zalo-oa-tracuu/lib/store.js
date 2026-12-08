'use strict';
// Kho liên kết Zalo ↔ khách hàng (một Zalo có nhiều mã khách hàng) và nhật ký đã gửi thông báo.
// Lưu JSON, ghi nguyên tử. Đọc được cả định dạng cũ (mỗi Zalo một object).
const fs = require('fs');
const path = require('path');

const MAX_MA_KH = Number(process.env.MAX_MA_KH || 10);

class LinkStore {
  constructor(file) {
    this.file = file;
    this.data = { links: {}, sent: {} };
    try {
      const d = JSON.parse(fs.readFileSync(file, 'utf8'));
      this.data.sent = d.sent || {};
      for (const [zid, v] of Object.entries(d.links || {})) {
        // Định dạng cũ: { maKH, sdt, ngay, hoatDong } → chuyển thành danh sách.
        this.data.links[zid] = Array.isArray(v) ? v : [v];
      }
    } catch { /* chưa có file */ }
  }

  save() {
    fs.mkdirSync(path.dirname(this.file), { recursive: true });
    const tmp = this.file + '.tmp';
    fs.writeFileSync(tmp, JSON.stringify(this.data, null, 2), { mode: 0o600 });
    fs.renameSync(tmp, this.file);
  }

  // Các mã khách hàng đang hoạt động của một Zalo.
  listar(zaloId) {
    return (this.data.links[String(zaloId)] || []).filter((l) => l.hoatDong);
  }

  tim(zaloId, maKH) {
    const ma = String(maKH).toUpperCase();
    return (this.data.links[String(zaloId)] || []).find((l) => l.maKH === ma) || null;
  }

  // Thêm hoặc kích hoạt lại một mã. Trả về 'them' | 'da-co' | 'vuot-gioi-han'.
  link(zaloId, { maKH, sdt }) {
    const zid = String(zaloId);
    const ma = String(maKH).toUpperCase();
    const list = (this.data.links[zid] = this.data.links[zid] || []);
    const cu = list.find((l) => l.maKH === ma);
    if (cu && cu.hoatDong) {
      if (cu.sdt !== sdt) { cu.sdt = sdt; this.save(); }
      return 'da-co';
    }
    if (this.listar(zid).length >= MAX_MA_KH) return 'vuot-gioi-han';
    if (cu) {
      Object.assign(cu, { sdt, hoatDong: true, ngay: new Date().toISOString(), huyNgay: undefined });
    } else {
      list.push({ maKH: ma, sdt, ngay: new Date().toISOString(), hoatDong: true });
    }
    this.save();
    return 'them';
  }

  // Hủy một mã của Zalo. Trả về true nếu có hủy.
  unlink(zaloId, maKH) {
    const l = this.tim(zaloId, maKH);
    if (!l || !l.hoatDong) return false;
    l.hoatDong = false;
    l.huyNgay = new Date().toISOString();
    this.save();
    return true;
  }

  // Mọi liên kết đang hoạt động, dạng [zaloId, link] — mỗi mã khách hàng một dòng.
  activeLinks() {
    const out = [];
    for (const [zid, list] of Object.entries(this.data.links)) {
      for (const l of list) if (l.hoatDong) out.push([zid, l]);
    }
    return out;
  }

  // Khóa gửi theo kỳ: mỗi (Zalo, mã KH) nhận một thông báo cho một kỳ.
  wasSent(period, key) {
    return Boolean(this.data.sent[period] && this.data.sent[period][key]);
  }

  markSent(period, key) {
    this.data.sent[period] = this.data.sent[period] || {};
    this.data.sent[period][key] = new Date().toISOString();
    this.save();
  }
}

module.exports = { LinkStore, MAX_MA_KH };
