'use strict';
// Đọc WSDL của eBillTracking để xác nhận tên hàm, tham số và phần tử bản ghi.
//   node scripts/wsdl.js
const url = process.env.EBILL_URL || 'http://eos.capnuochaugiang.vn:9999/_eBillTracking.asmx';

(async () => {
  const res = await fetch(url.includes('?') ? url : url + '?WSDL', { signal: AbortSignal.timeout(20000) });
  const xml = await res.text();
  if (!res.ok) throw new Error('HTTP ' + res.status);
  console.log('== Hàm (operation) ==');
  for (const m of xml.matchAll(/<(?:wsdl:)?operation name="([^"]+)"/g)) console.log('  ' + m[1]);
  console.log('== Phần tử (element) và trường con ==');
  for (const m of xml.matchAll(/<(?:s:|xs:|xsd:)?element name="([^"]+)"[^>]*\/?>/g)) console.log('  ' + m[1]);
  console.log('== Trường của kiểu complex (dùng để đặt EBILL_TAG_KH / EBILL_TAG_HD) ==');
  for (const m of xml.matchAll(/<(?:s:|xs:|xsd:)?complexType name="([^"]+)"/g)) console.log('  ' + m[1]);
})().catch((e) => { console.error('Không đọc được WSDL:', e.message); process.exit(1); });
