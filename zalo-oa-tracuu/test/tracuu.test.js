'use strict';
const test = require('node:test');
const assert = require('node:assert/strict');
const crypto = require('crypto');

const { parseCommand, sdtKhop, Limiter, createTraCuu } = require('../lib/tracuu');
const { makeToken, openToken } = require('../lib/link');
const { verifyWebhookSignature } = require('../lib/zalo');
const { records, pick, esc } = require('../lib/xml');

const SECRET = 'x'.repeat(40);

test('parseCommand nhận nhiều cách viết, từ chối cú pháp sai', () => {
  assert.deepEqual(parseCommand('TRACUU KH00123 0912345678'), { maKH: 'KH00123', sdt: '0912345678' });
  assert.deepEqual(parseCommand('  tra cuu kh1 0912 345 678 '), { maKH: 'kh1', sdt: '0912345678' });
  assert.deepEqual(parseCommand('tc KH1 0912345678'), { maKH: 'KH1', sdt: '0912345678' });
  assert.equal(parseCommand('tra cuu KH1'), null);
  assert.equal(parseCommand('chào shop'), null);
});

test('sdtKhop so khớp 9 số cuối', () => {
  assert.equal(sdtKhop('0912345678', '+84912345678'), true);
  assert.equal(sdtKhop('0912345678', '0912345679'), false);
  assert.equal(sdtKhop('', '0912345678'), false);
});

test('Limiter chặn sau số lần tối đa', () => {
  const l = new Limiter(2, 1000);
  assert.equal(l.allow('u', 0), true);
  assert.equal(l.allow('u', 1), true);
  assert.equal(l.allow('u', 2), false);
  assert.equal(l.allow('u', 1500), true);
});

test('token tải hóa đơn: ký đúng, bị sửa thì từ chối, hết hạn thì từ chối', () => {
  const now = 1_000_000_000_000;
  const t = makeToken({ nam: 2026, thang: 9, idhd: 'A1', loai: 'pdf' }, SECRET, 60, now);
  assert.equal(openToken(t, SECRET, now).idhd, 'A1');
  assert.throws(() => openToken(t, 'y'.repeat(40), now), /chữ ký/);
  const [p, m] = t.split('.');
  const forged = Buffer.from(JSON.stringify({ nam: 2026, thang: 9, idhd: 'ZZ', loai: 'pdf', exp: 9e9 })).toString('base64url');
  assert.throws(() => openToken(`${forged}.${m}`, SECRET, now), /chữ ký/);
  assert.ok(p);
  assert.throws(() => openToken(t, SECRET, now + 61_000), /hết hạn/);
});

test('verifyWebhookSignature đúng công thức mac = sha256(appId + body + timestamp + secret)', () => {
  const cfg = { appId: '123', secretKey: 'sk' };
  const body = JSON.stringify({ event_name: 'user_send_text', timestamp: '1700000000000' });
  const mac = crypto.createHash('sha256').update('123' + body + '1700000000000' + 'sk').digest('hex');
  assert.equal(verifyWebhookSignature(body, 'mac=' + mac, cfg), true);
  assert.equal(verifyWebhookSignature(body, 'mac=' + '0'.repeat(64), cfg), false);
  assert.equal(verifyWebhookSignature(body, undefined, cfg), false);
  assert.equal(verifyWebhookSignature(body, 'mac=' + mac, { appId: '', secretKey: '' }), false);
});

test('records/pick đọc bản ghi SOAP và tên trường không phân biệt hoa thường', () => {
  const xml = '<r><HDDTs><NAM>2026</NAM><thang>9</thang><IDHD>A &amp; B</IDHD></HDDTs><HDDTs><NAM>2025</NAM></HDDTs></r>';
  const rs = records(xml, 'HDDTs');
  assert.equal(rs.length, 2);
  assert.equal(pick(rs[0], ['THANG']), '9');
  assert.equal(pick(rs[0], ['IDHD']), 'A & B');
  assert.equal(pick(rs[1], ['THANG', 'MISSING']), '');
  assert.equal(esc('<a&"b">'), '&lt;a&amp;&quot;b&quot;&gt;');
});

test('luồng tra cứu: sai số điện thoại thì không lộ dữ liệu, đúng thì gửi danh sách liên kết', async () => {
  const sent = [];
  const zalo = { sendText: async (u, t) => sent.push(t) };
  const ebill = {
    khachHangTim: async () => [{ MaKH: 'KH1', DienThoai: '0912345678', IDKH: '77' }],
    hoaDonList: async () => [{ NAM: '2026', THANG: '9', IDHD: '501', SoHD: 'HD-1', TongTien: '120000' }],
  };
  const linkFor = (d) => `https://ex.vn/hoadon/${d.idhd}-${d.loai}`;
  const xuLy = createTraCuu({ ebill, zalo, linkFor, limiter: new Limiter() });

  await xuLy('u1', 'TRACUU KH1 0900000000');
  assert.match(sent.at(-1), /Không tìm thấy/);
  assert.doesNotMatch(sent.at(-1), /HD-1|0912345678/);

  await xuLy('u1', 'TRACUU KH1 0912345678');
  assert.match(sent.at(-1), /HD-1/);
  assert.match(sent.at(-1), /https:\/\/ex\.vn\/hoadon\/501-pdf/);
  assert.match(sent.at(-1), /https:\/\/ex\.vn\/hoadon\/501-xml/);
});
