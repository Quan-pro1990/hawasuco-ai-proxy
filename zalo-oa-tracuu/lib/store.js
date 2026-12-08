'use strict';
// Kho liên kết Zalo ↔ khách hàng và nhật ký đã gửi thông báo. Lưu JSON, ghi nguyên tử.
const fs = require('fs');
const path = require('path');

class LinkStore {
  constructor(file) {
    this.file = file;
    this.data = { links: {}, sent: {} };
    try {
      const d = JSON.parse(fs.readFileSync(file, 'utf8'));
      this.data = { links: d.links || {}, sent: d.sent || {} };
    } catch { /* chưa có file */ }
  }

  save() {
    fs.mkdirSync(path.dirname(this.file), { recursive: true });
    const tmp = this.file + '.tmp';
    fs.writeFileSync(tmp, JSON.stringify(this.data, null, 2), { mode: 0o600 });
    fs.renameSync(tmp, this.file);
  }

  // Liên kết: { maKH, sdt, ngay, hoatDong }
  link(zaloId, { maKH, sdt }) {
    this.data.links[String(zaloId)] = { maKH, sdt, ngay: new Date().toISOString(), hoatDong: true };
    this.save();
  }

  unlink(zaloId) {
    const l = this.data.links[String(zaloId)];
    if (!l || !l.hoatDong) return false;
    l.hoatDong = false;
    l.huyNgay = new Date().toISOString();
    this.save();
    return true;
  }

  get(zaloId) { return this.data.links[String(zaloId)] || null; }

  activeLinks() {
    return Object.entries(this.data.links).filter(([, l]) => l.hoatDong);
  }

  wasSent(period, maKH) {
    return Boolean(this.data.sent[period] && this.data.sent[period][maKH]);
  }

  markSent(period, maKH) {
    this.data.sent[period] = this.data.sent[period] || {};
    this.data.sent[period][maKH] = new Date().toISOString();
    this.save();
  }
}

module.exports = { LinkStore };
