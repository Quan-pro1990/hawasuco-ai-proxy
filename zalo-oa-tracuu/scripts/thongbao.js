'use strict';
// Chạy job thông báo tiền nước. Ví dụ (đặt vào cron hằng tháng):
//   node scripts/thongbao.js --ky 2026-12 --dry-run     xem trước, không gửi
//   node scripts/thongbao.js --ky 2026-12               gửi thật
const path = require('path');
const { loadConfig, thieu } = require('../lib/config');
const { LinkStore } = require('../lib/store');
const { FileCongNo } = require('../lib/congno');
const { ZaloOA } = require('../lib/zalo');
const { ZnsSender } = require('../lib/zns');
const { chayThongBao } = require('../lib/thongbao');

function arg(name) {
  const i = process.argv.indexOf(name);
  return i >= 0 ? process.argv[i + 1] : undefined;
}

(async () => {
  const cfg = loadConfig();
  const dryRun = process.argv.includes('--dry-run');
  const period = arg('--ky');
  if (!period || !/^\d{4}-\d{2}$/.test(period)) {
    console.error('Thiếu hoặc sai --ky (dạng YYYY-MM, ví dụ 2026-12)');
    process.exit(2);
  }
  const congnoFile = process.env.CONGNO_FILE;
  if (!congnoFile) { console.error('Thiếu CONGNO_FILE'); process.exit(2); }

  const thieuBien = thieu(cfg).filter((x) => !x.startsWith('LINK_SECRET') && !x.startsWith('PUBLIC_BASE_URL'));
  if (!dryRun && thieuBien.length) { console.error('Thiếu cấu hình: ' + thieuBien.join(', ')); process.exit(1); }
  if (!process.env.ZNS_TEMPLATE_ID && !dryRun) { console.error('Thiếu ZNS_TEMPLATE_ID'); process.exit(1); }

  const store = new LinkStore(process.env.STORE_FILE || path.join(__dirname, '..', 'data', 'lienket.json'));
  const congno = new FileCongNo(congnoFile);
  const zalo = new ZaloOA({ ...cfg.zalo });
  const zns = new ZnsSender({ zalo, templateId: process.env.ZNS_TEMPLATE_ID });

  const ket = await chayThongBao({
    store, congno, zns, period, dryRun,
    linkTraCuu: cfg.publicBaseUrl || '',
  });
  console.log(JSON.stringify({ kyThongBao: period, dryRun, ...ket }, null, 2));
})().catch((e) => { console.error(e); process.exit(1); });
