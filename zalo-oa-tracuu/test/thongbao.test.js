'use strict';
const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('fs');
const os = require('os');
const path = require('path');

const { parseLienKet, laHuy, createLienKet } = require('../lib/lienket');
const { LinkStore } = require('../lib/store');
const { FileCongNo } = require('../lib/congno');
const { ZnsSender, chuanHoaSdt } = require('../lib/zns');
const { chayThongBao, fmtTien } = require('../lib/thongbao');

function tmp(name) {
  const d = fs.mkdtempSync(path.join(os.tmpdir(), 'zl-'));
  return path.join(d, name);
}

function fakeZalo() {
  const sent = [];
  return { sent, sendText: async (u, t) => sent.push({ u, t }) };
}

const ebill = {
  khachHangTim: async ({ maKH }) =>
    maKH === 'KH1' ? [{ MaKH: 'KH1', DienThoai: '0912345678', IDKH: '77' }] : [],
  hoaDonList: async () => [],
};

test('parseLienKet và HUYLIENKET', () => {
  assert.deepEqual(parseLienKet('LIENKET KH1 0912 345 678'), { maKH: 'KH1', sdt: '0912345678' });
  assert.deepEqual(parseLienKet('lien ket KH1 0912345678'), { maKH: 'KH1', sdt: '0912345678' });
  assert.equal(parseLienKet('LIENKET KH1'), null);
  assert.equal(laHuy('HUYLIENKET'), true);
  assert.equal(laHuy('huy lien ket'), true);
  assert.equal(laHuy('huy'), false);
});

test('liên kết đúng mã + SĐT thì lưu; sai thì không lưu và không lộ thông tin', async () => {
  const store = new LinkStore(tmp('lk.json'));
  const zalo = fakeZalo();
  const h = createLienKet({ ebill, zalo, store, tracuu: async () => {} });

  await h('u1', 'LIENKET KH1 0900000000');
  assert.equal(store.get('u1'), null);
  assert.match(zalo.sent.at(-1).t, /Không tìm thấy/);

  await h('u1', 'LIENKET KH1 0912345678');
  assert.equal(store.get('u1').maKH, 'KH1');
  assert.equal(store.activeLinks().length, 1);
  assert.match(zalo.sent.at(-1).t, /Đã liên kết/);

  await h('u1', 'HUYLIENKET');
  assert.equal(store.activeLinks().length, 0);
  assert.match(zalo.sent.at(-1).t, /Đã hủy/);
});

test('tin khác được chuyển cho luồng tra cứu', async () => {
  const seen = [];
  const h = createLienKet({ ebill, zalo: fakeZalo(), store: new LinkStore(tmp('x.json')), tracuu: async (u, t) => seen.push(t) });
  await h('u2', 'TRACUU KH1 0912345678');
  assert.deepEqual(seen, ['TRACUU KH1 0912345678']);
});

test('chuẩn hóa SĐT về 84 và định dạng tiền', () => {
  assert.equal(chuanHoaSdt('0912 345 678'), '84912345678');
  assert.equal(chuanHoaSdt('+84912345678'), '84912345678');
  assert.match(fmtTien(150000), /150.000/);
});

test('job: chỉ gửi cho khách đang liên kết có nợ, không gửi trùng trong cùng kỳ', async () => {
  const store = new LinkStore(tmp('job.json'));
  store.link('u1', { maKH: 'KH1', sdt: '0912345678' });
  store.link('u2', { maKH: 'KH2', sdt: '0987654321' }); // không nợ
  store.link('u3', { maKH: 'KH3', sdt: '0911111111' });
  store.unlink('u3'); // đã hủy

  const congFile = tmp('cn.json');
  fs.writeFileSync(congFile, JSON.stringify({
    KH1: { tong: 150000, ky: [{ ky: '11/2026', soTien: 150000, hanTT: '15/12/2026' }] },
    KH2: { tong: 0, ky: [] },
  }));
  const congno = new FileCongNo(congFile);

  const calls = [];
  const zns = { send: async (sdt, data, id) => calls.push({ sdt, data, id }) };

  const dry = await chayThongBao({ store, congno, zns, period: '2026-12', dryRun: true });
  assert.equal(dry.gui, 1);
  assert.equal(calls.length, 0);

  const r1 = await chayThongBao({ store, congno, zns, period: '2026-12' });
  assert.equal(r1.gui, 1);
  assert.equal(calls.length, 1);
  assert.equal(calls[0].data.ma_kh, 'KH1');
  assert.equal(calls[0].data.ky, '11/2026');
  assert.equal(calls[0].data.han_tt, '15/12/2026');

  const r2 = await chayThongBao({ store, congno, zns, period: '2026-12' });
  assert.equal(r2.gui, 0);
  assert.equal(r2.daGui, 1);
  assert.equal(calls.length, 1);

  // Kỳ mới thì gửi lại.
  const r3 = await chayThongBao({ store, congno, zns, period: '2027-01' });
  assert.equal(r3.gui, 1);
});

test('job: lỗi ZNS của một khách không dừng cả đợt và không đánh dấu đã gửi', async () => {
  const store = new LinkStore(tmp('err.json'));
  store.link('u1', { maKH: 'KH1', sdt: '0912345678' });
  store.link('u4', { maKH: 'KH4', sdt: '0922222222' });
  const congno = { get: async (ma) => ({ tong: 1000, ky: [] }) };
  let n = 0;
  const zns = { send: async () => { n++; if (n === 1) throw new Error('boom'); } };
  const r = await chayThongBao({ store, congno, zns, period: '2026-12', log: () => {} });
  assert.equal(r.loi, 1);
  assert.equal(r.gui, 1);
  assert.equal(store.wasSent('2026-12', 'KH1'), false);
  assert.equal(store.wasSent('2026-12', 'KH4'), true);
});

test('ZnsSender yêu cầu có template và gửi đúng số đã chuẩn hóa', async () => {
  const zalo = { accessToken: async () => 'T' };
  await assert.rejects(new ZnsSender({ zalo, templateId: '' }).send('0912345678', {}, 'x'), /ZNS_TEMPLATE_ID/);

  const realFetch = global.fetch;
  let body;
  global.fetch = async (url, opt) => { body = JSON.parse(opt.body); return { json: async () => ({ error: 0 }) }; };
  try {
    await new ZnsSender({ zalo, templateId: 'TPL1', url: 'http://fake' }).send('0912345678', { ma_kh: 'KH1' }, 't1');
  } finally { global.fetch = realFetch; }
  assert.equal(body.phone, '84912345678');
  assert.equal(body.template_id, 'TPL1');
  assert.equal(body.template_data.ma_kh, 'KH1');
});
