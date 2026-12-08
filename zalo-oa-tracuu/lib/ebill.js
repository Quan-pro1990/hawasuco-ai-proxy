'use strict';
// Client SOAP cho _eBillTracking.asmx (hệ thống EOS CRM - tra cứu hóa đơn điện tử).
// Các hàm theo tài liệu: KVGetList, KHGetList, TTGetList, HDDTGet, INVGet.
// Tên tham số / tên phần tử bản ghi lấy theo tài liệu và có thể cấu hình qua biến môi trường;
// hãy đối chiếu bằng `npm run wsdl` trước khi chạy thật.

const { esc, inner, records } = require('./xml');

const NS = 'http://tempuri.org/';

function endpoint() {
  return process.env.EBILL_URL || 'http://eos.capnuochaugiang.vn:9999/_eBillTracking.asmx';
}

// Tên phần tử bản ghi trong XML trả về (cấu hình được).
const TAG = {
  khachHang: () => process.env.EBILL_TAG_KH || 'KhachHang',
  hoaDon: () => process.env.EBILL_TAG_HD || 'HDDTs',
};

async function soap(op, params = {}) {
  const body =
    '<?xml version="1.0" encoding="utf-8"?>' +
    '<soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/"><soap:Body>' +
    `<${op} xmlns="${NS}">` +
    Object.entries(params).map(([k, v]) => `<${k}>${esc(v)}</${k}>`).join('') +
    `</${op}></soap:Body></soap:Envelope>`;

  const res = await fetch(endpoint(), {
    method: 'POST',
    headers: { 'Content-Type': 'text/xml; charset=utf-8', SOAPAction: `"${NS}${op}"` },
    body,
    signal: AbortSignal.timeout(30000),
  });
  const xml = await res.text();
  if (!res.ok) throw new Error(`eBill ${op} HTTP ${res.status}`);
  return xml;
}

// Tìm khách hàng theo mã (hoặc tên) trong khu vực (mã khu vực có thể để trống).
async function khachHangTim({ maKH = '', tenKH = '', maKV = '' }) {
  const xml = await soap('KHGetList', { maKH, tenKH, maKV });
  return records(xml, TAG.khachHang());
}

// Danh sách hóa đơn của một khách hàng (IDKH).
async function hoaDonList(idkh) {
  const xml = await soap('TTGetList', { IDKH: idkh });
  return records(xml, TAG.hoaDon());
}

// Tải file hóa đơn: PDF qua HDDTGet, XML qua INVGet (kết quả là byte[] → base64 trong SOAP).
async function taiHoaDon({ nam, thang, idhd, loai }) {
  const op = loai === 'xml' ? 'INVGet' : 'HDDTGet';
  const xml = await soap(op, { NAM: nam, THANG: thang, IDHD: idhd });
  const b64 = (inner(xml, `${op}Result`) || '').trim();
  if (!b64) throw new Error(`eBill ${op}: không có dữ liệu`);
  return Buffer.from(b64, 'base64');
}

module.exports = { soap, khachHangTim, hoaDonList, taiHoaDon, TAG };
