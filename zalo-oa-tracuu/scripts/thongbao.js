'use strict';
// Chạy job thông báo tiền nước. Ví dụ (đặt vào cron hằng tháng):
//   node scripts/thongbao.js --ky 2026-12 --dry-run     xem trước, không gửi
//   node scripts/thongbao.js --ky 2026-12               gửi thật
//   node scripts/thongbao.js --dot 1                    gửi lần 1 cho tháng hiện tại
//   node scripts/thongbao.js --dot 2                    gửi lần 2 (nhắc lại cho khách còn nợ)
const path = require('path');
const { loadConfig, thieu } = require('../lib/config');
const { LinkStore } = require('../lib/store');
const { FileCongNo } = require('../lib/congno');
const { ZaloOA } = require('../lib/zalo');
const { ZnsSender } = require('../lib/zns');
const { chayThongBao } = require('../lib/thongbao');
const { SqlCongNo } = require('../lib/congno-sql');

function arg(name) {
  const i = process.argv.indexOf(name);
  return i >= 0 ? process.argv[i + 1] : undefined;
}

// Chọn nguồn công nợ: 'sql' (CSDL QLKH, chỉ đọc) hoặc 'file' (JSON xuất thủ công).
function taoNguonCongNo(nguon) {
  if (nguon === 'sql') {
    for (const b of ['QLKH_SERVER', 'QLKH_DATABASE', 'QLKH_USER', 'QLKH_PASSWORD', 'CONGNO_SQL_FILE']) {
      if (!process.env[b]) { console.error('Thiếu ' + b); process.exit(2); }
    }
    return new SqlCongNo({
      server: process.env.QLKH_SERVER,
      database: process.env.QLKH_DATABASE,
      user: process.env.QLKH_USER,
      password: process.env.QLKH_PASSWORD,
      encrypt: process.env.QLKH_ENCRYPT !== 'false',
      trustServerCertificate: process.env.QLKH_TRUST_CERT === 'true',
      queryFile: process.env.CONGNO_SQL_FILE,
    });
  }
  if (!process.env.CONGNO_FILE) { console.error('Thiếu CONGNO_FILE hoặc cấu hình QLKH_*'); process.exit(2); }
  return new FileCongNo(process.env.CONGNO_FILE);
}

(async () => {
  const cfg = loadConfig();
  const dryRun = process.argv.includes('--dry-run');
  // Kỳ: mặc định tháng hiện tại (theo múi giờ của máy chủ).
  const now = new Date();
  const ky = arg('--ky') || `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}`;
  if (!/^\d{4}-\d{2}$/.test(ky)) {
    console.error('Sai --ky (dạng YYYY-MM, ví dụ 2026-12)');
    process.exit(2);
  }
  // Lịch 2 lần/tháng: --dot 1 (ngày gửi lần 1) hoặc --dot 2 (lần nhắc lại). Không có --dot thì gửi một lần cho kỳ.
  const dot = arg('--dot');
  if (dot !== undefined && dot !== '1' && dot !== '2') {
    console.error('Sai --dot (chỉ 1 hoặc 2)');
    process.exit(2);
  }
  const period = dot ? `${ky}-L${dot}` : ky;
  const nguon = process.env.CONGNO_SOURCE || (process.env.QLKH_SERVER ? 'sql' : 'file');

  const thieuBien = thieu(cfg).filter((x) => !x.startsWith('LINK_SECRET') && !x.startsWith('PUBLIC_BASE_URL'));
  if (!dryRun && thieuBien.length) { console.error('Thiếu cấu hình: ' + thieuBien.join(', ')); process.exit(1); }
  if (!process.env.ZNS_TEMPLATE_ID && !dryRun) { console.error('Thiếu ZNS_TEMPLATE_ID'); process.exit(1); }

  const store = new LinkStore(process.env.STORE_FILE || path.join(__dirname, '..', 'data', 'lienket.json'));
  const congno = taoNguonCongNo(nguon);
  const zalo = new ZaloOA({ ...cfg.zalo });
  const zns = new ZnsSender({ zalo, templateId: process.env.ZNS_TEMPLATE_ID });

  try {
    const ket = await chayThongBao({
      store, congno, zns, period, dryRun,
      linkTraCuu: cfg.publicBaseUrl || '',
    });
    console.log(JSON.stringify({ kyThongBao: period, dryRun, nguonCongNo: nguon, ...ket }, null, 2));
  } finally {
    if (congno.close) await congno.close();
  }
})().catch((e) => { console.error(e); process.exit(1); });
