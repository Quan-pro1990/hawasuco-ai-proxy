'use strict';
const test = require('node:test');
const assert = require('node:assert/strict');
const { SqlCongNo, kiemTraTruyVan } = require('../lib/congno-sql');

const OK = 'SELECT ky, so_tien, han_tt FROM dbo.HoaDon WHERE MaKH = @MaKH AND so_tien > 0';

test('kiemTraTruyVan chỉ cho SELECT/WITH có tham số @MaKH', () => {
  assert.equal(kiemTraTruyVan(OK + ';'), OK);
  assert.equal(kiemTraTruyVan('WITH x AS (SELECT 1 AS a) SELECT ky, so_tien, han_tt FROM dbo.T WHERE k=@MaKH'),
    'WITH x AS (SELECT 1 AS a) SELECT ky, so_tien, han_tt FROM dbo.T WHERE k=@MaKH');
  assert.throws(() => kiemTraTruyVan('DELETE FROM dbo.HoaDon WHERE MaKH=@MaKH'), /SELECT hoặc WITH/);
  assert.throws(() => kiemTraTruyVan('SELECT 1 FROM t WHERE MaKH=@MaKH; DROP TABLE t'), /một câu lệnh/);
  assert.throws(() => kiemTraTruyVan("SELECT * FROM t WHERE MaKH=@MaKH AND 1=(SELECT 1); UPDATE t SET x=1"), /một câu lệnh/);
  assert.throws(() => kiemTraTruyVan('SELECT ky FROM t'), /@MaKH/);
  assert.throws(() => kiemTraTruyVan('SELECT ky, so_tien, han_tt INTO dbo.Copy FROM t WHERE MaKH=@MaKH'), /không được phép/);
  assert.equal(kiemTraTruyVan('SELECT ky, so_tien, han_tt FROM t WHERE MaKH=@MaKH UNION SELECT ky, so_tien, han_tt FROM u WHERE MaKH=@MaKH'),
    'SELECT ky, so_tien, han_tt FROM t WHERE MaKH=@MaKH UNION SELECT ky, so_tien, han_tt FROM u WHERE MaKH=@MaKH');
});

test('get() gắn tham số @MaKH và cộng tổng nợ theo các kỳ', async () => {
  const seen = {};
  const fakePool = {
    request() {
      return {
        input(name, type, value) { seen[name] = value; },
        query: async (sql) => {
          seen.sql = sql;
          return { recordset: [
            { ky: '10/2026', so_tien: 120000, han_tt: '15/11/2026' },
            { ky: '11/2026', so_tien: '30000', han_tt: null },
          ] };
        },
      };
    },
  };
  const src = new SqlCongNo({ query: OK });
  src.pool = fakePool;
  const r = await src.get(' KH00123 ');
  assert.equal(seen.MaKH, 'KH00123');
  assert.equal(seen.sql, OK);
  assert.equal(r.tong, 150000);
  assert.deepEqual(r.ky[1], { ky: '11/2026', soTien: 30000, hanTT: '' });
});

test('get() trả về tổng 0 khi không có kỳ nợ', async () => {
  const src = new SqlCongNo({ query: OK });
  src.pool = { request: () => ({ input() {}, query: async () => ({ recordset: [] }) }) };
  const r = await src.get('KH9');
  assert.equal(r.tong, 0);
  assert.deepEqual(r.ky, []);
});
