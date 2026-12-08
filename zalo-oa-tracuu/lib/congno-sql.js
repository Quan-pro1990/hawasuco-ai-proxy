'use strict';
// Đọc công nợ trực tiếp từ CSDL phần mềm quản lý khách hàng (SQL Server), CHỈ ĐỌC.
//
// Câu truy vấn nằm trong file SQL do IT viết theo cấu trúc CSDL thật (CONGNO_SQL_FILE).
// Quy ước:
//   - Có đúng một tham số @MaKH (mã khách hàng).
//   - Trả về một dòng cho mỗi kỳ còn nợ, với các cột: ky (text), so_tien (số), han_tt (text, có thể rỗng).
//   - Chỉ được là một câu SELECT (hoặc WITH ... SELECT).
// Ví dụ (CHỈ MINH HỌA, tên bảng/cột phải theo CSDL thật):
//   SELECT  hd.KyHoaDon AS ky, hd.SoTienConNo AS so_tien, CONVERT(varchar(10), hd.HanThanhToan, 103) AS han_tt
//   FROM    dbo.HoaDon hd
//   JOIN    dbo.KhachHang kh ON kh.IDKH = hd.IDKH
//   WHERE   kh.MaKH = @MaKH AND hd.SoTienConNo > 0
//   ORDER BY hd.NamKy, hd.ThangKy;

const fs = require('fs');

function kiemTraTruyVan(sql) {
  const s = String(sql || '').trim();
  if (!/^(with|select)\b/i.test(s)) throw new Error('Câu truy vấn công nợ phải bắt đầu bằng SELECT hoặc WITH');
  // Không cho nhiều câu lệnh và không cho lệnh ghi.
  const bo = s.replace(/;\s*$/, '');
  if (bo.includes(';')) throw new Error('Câu truy vấn công nợ chỉ được có một câu lệnh');
  if (/\b(insert|update|delete|merge|drop|alter|create|truncate|exec|execute|grant|revoke|into)\b/i.test(bo)) {
    throw new Error('Câu truy vấn công nợ chứa lệnh không được phép');
  }
  if (!/@MaKH\b/.test(bo)) throw new Error('Câu truy vấn công nợ phải dùng tham số @MaKH');
  return bo;
}

class SqlCongNo {
  // cfg: { server, database, user, password, encrypt, trustServerCertificate, queryFile | query }
  constructor(cfg) {
    this.cfg = cfg;
    this.sql = kiemTraTruyVan(cfg.query || fs.readFileSync(cfg.queryFile, 'utf8'));
    this.pool = null;
  }

  async connect() {
    if (this.pool) return this.pool;
    const sql = require('mssql');
    this.pool = await new sql.ConnectionPool({
      server: this.cfg.server,
      database: this.cfg.database,
      user: this.cfg.user,
      password: this.cfg.password,
      options: {
        encrypt: this.cfg.encrypt !== false,
        trustServerCertificate: Boolean(this.cfg.trustServerCertificate),
      },
      requestTimeout: 15000,
      connectionTimeout: 15000,
      pool: { max: 2, min: 0, idleTimeoutMillis: 30000 },
    }).connect();
    return this.pool;
  }

  async get(maKH) {
    const sql = require('mssql');
    const pool = await this.connect();
    const req = pool.request();
    req.input('MaKH', sql.VarChar(50), String(maKH).trim());
    const r = await req.query(this.sql);
    const rows = r.recordset || [];
    const ky = rows.map((x) => ({
      ky: String(x.ky ?? ''),
      soTien: Number(x.so_tien ?? 0),
      hanTT: String(x.han_tt ?? ''),
    }));
    const tong = ky.reduce((s, k) => s + (Number.isFinite(k.soTien) ? k.soTien : 0), 0);
    return { maKH, tong, ky };
  }

  async close() {
    if (this.pool) { await this.pool.close(); this.pool = null; }
  }
}

module.exports = { SqlCongNo, kiemTraTruyVan };
