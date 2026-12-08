'use strict';
// Nguồn công nợ. Hiện có nguồn file JSON do phần mềm quản lý khách hàng xuất ra:
//   { "KH00123": { "tong": 150000, "ky": [ { "ky": "09/2026", "soTien": 150000, "hanTT": "15/10/2026" } ] } }
// Khi có API công nợ thật, viết một provider khác có cùng hàm get(maKH).
const fs = require('fs');

class FileCongNo {
  constructor(file) {
    this.file = file;
    this.cache = null;
  }

  load() {
    if (!this.cache) {
      this.cache = JSON.parse(fs.readFileSync(this.file, 'utf8'));
    }
    return this.cache;
  }

  async get(maKH) {
    const row = this.load()[String(maKH).trim()];
    if (!row) return null;
    const ky = Array.isArray(row.ky) ? row.ky : [];
    const tong = Number(row.tong ?? ky.reduce((s, k) => s + Number(k.soTien || 0), 0));
    return { maKH, tong, ky };
  }
}

module.exports = { FileCongNo };
