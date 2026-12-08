'use strict';
// Máy chủ webhook Zalo OA + tải hóa đơn.
//   POST /zalo/webhook        Zalo gửi sự kiện (follow, user_send_text)
//   GET  /hoadon/:token       tải PDF/XML qua liên kết đã ký (hết hạn sau LINK_TTL_HOURS)
//   GET  /health

const http = require('http');
const { loadConfig, thieu } = require('./lib/config');
const { ZaloOA, verifyWebhookSignature } = require('./lib/zalo');
const ebill = require('./lib/ebill');
const { makeToken, openToken } = require('./lib/link');
const { createTraCuu, Limiter, HUONG_DAN } = require('./lib/tracuu');
const { createLienKet } = require('./lib/lienket');
const { LinkStore } = require('./lib/store');

const MAX_BODY = 256 * 1024;

function readBody(req) {
  return new Promise((resolve, reject) => {
    const chunks = [];
    let size = 0;
    req.on('data', (c) => {
      size += c.length;
      if (size > MAX_BODY) { reject(new Error('body quá lớn')); req.destroy(); return; }
      chunks.push(c);
    });
    req.on('end', () => resolve(Buffer.concat(chunks).toString('utf8')));
    req.on('error', reject);
  });
}

function send(res, code, body, headers = {}) {
  res.writeHead(code, { 'Cache-Control': 'no-store', ...headers });
  res.end(body);
}

function createApp(cfg) {
  const zalo = new ZaloOA({ ...cfg.zalo });
  const linkFor = (d) => `${cfg.publicBaseUrl}/hoadon/${makeToken(d, cfg.linkSecret, cfg.linkTtlHours * 3600)}`;
  const tracuu = createTraCuu({ ebill, zalo, linkFor, limiter: new Limiter() });
  const store = new LinkStore(cfg.storeFile);
  const xuLy = createLienKet({ ebill, zalo, store, tracuu });

  async function xuLySuKien(evt) {
    if (String(evt.recipient?.id || '') !== String(cfg.zalo.oaId)) return; // không phải OA của mình
    const userId = evt.sender?.id || evt.follower?.id;
    if (!userId) return;
    try {
      if (evt.event_name === 'follow') {
        await zalo.sendText(userId, 'Cảm ơn bạn đã quan tâm! ' + HUONG_DAN + '\n\nNhận thông báo tiền nước: LIENKET <Mã KH> <SĐT>');
      } else if (evt.event_name === 'user_send_text') {
        await xuLy(userId, evt.message?.text || '');
      }
    } catch (err) {
      console.error('[tracuu]', evt.event_name, err.message);
      try { await zalo.sendText(userId, 'Hệ thống đang bận, bạn vui lòng thử lại sau.'); } catch { /* bỏ qua */ }
    }
  }

  async function taiFile(res, token) {
    let d;
    try { d = openToken(token, cfg.linkSecret); } catch (e) { return send(res, 403, e.message); }
    try {
      const buf = await ebill.taiHoaDon(d);
      // Tên file ngẫu nhiên, không lộ số hóa đơn hay mã khách hàng.
      const name = `${require('crypto').randomBytes(9).toString('hex')}.${d.loai === 'xml' ? 'xml' : 'pdf'}`;
      const type = d.loai === 'xml' ? 'application/xml' : 'application/pdf';
      send(res, 200, buf, { 'Content-Type': type, 'Content-Disposition': `attachment; filename="${name}"`, 'Content-Length': buf.length });
    } catch (err) {
      console.error('[taifile]', err.message);
      send(res, 502, 'Không tải được hóa đơn từ hệ thống. Vui lòng thử lại sau.');
    }
  }

  return async function handle(req, res) {
    const url = new URL(req.url, 'http://x');
    if (req.method === 'GET' && url.pathname === '/health') return send(res, 200, 'ok');

    if (req.method === 'GET' && url.pathname.startsWith('/hoadon/')) {
      return taiFile(res, decodeURIComponent(url.pathname.slice('/hoadon/'.length)));
    }

    if (req.method === 'POST' && url.pathname === '/zalo/webhook') {
      let raw;
      try { raw = await readBody(req); } catch { return send(res, 413, ''); }
      if (!verifyWebhookSignature(raw, req.headers['x-zevent-signature'], cfg.zalo)) {
        return send(res, 401, '');
      }
      // Trả 200 ngay, xử lý sau để Zalo không gửi lại.
      send(res, 200, 'ok');
      let evt;
      try { evt = JSON.parse(raw); } catch { return; }
      xuLySuKien(evt);
      return;
    }

    send(res, 404, 'not found');
  };
}

function start() {
  const cfg = loadConfig();
  const thieuBien = thieu(cfg);
  if (thieuBien.length) {
    console.error('Thiếu cấu hình: ' + thieuBien.join(', '));
    process.exit(1);
  }
  const app = createApp(cfg);
  http.createServer((req, res) => {
    app(req, res).catch((err) => { console.error(err); send(res, 500, 'error'); });
  }).listen(cfg.port, '127.0.0.1', () => {
    console.log(`Zalo OA tra cứu hóa đơn chạy ở 127.0.0.1:${cfg.port} (đặt sau HTTPS reverse proxy)`);
  });
}

if (require.main === module) start();

module.exports = { createApp };
