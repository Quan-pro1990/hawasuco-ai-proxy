'use strict';
// Tiện ích XML tối thiểu (không phụ thuộc thư viện ngoài) cho SOAP của eBillTracking.asmx.

function esc(s) {
  return String(s ?? '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;').replace(/'/g, '&apos;');
}

function decode(s) {
  return String(s ?? '').replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&quot;/g, '"')
    .replace(/&apos;/g, "'").replace(/&amp;/g, '&');
}

// Nội dung của phần tử đầu tiên có tên `tag` (bỏ qua namespace prefix), hoặc null.
function inner(xml, tag) {
  const re = new RegExp(`<(?:\\w+:)?${tag}(?:\\s[^>]*)?>([\\s\\S]*?)</(?:\\w+:)?${tag}>`);
  const m = re.exec(xml);
  return m ? m[1] : null;
}

// Mỗi phần tử <recTag> thành một object { tênCon: text }.
function records(xml, recTag) {
  const out = [];
  const re = new RegExp(`<(?:\\w+:)?${recTag}(?:\\s[^>]*)?>([\\s\\S]*?)</(?:\\w+:)?${recTag}>`, 'g');
  let m;
  while ((m = re.exec(xml))) {
    const obj = {};
    const fre = /<(?:\w+:)?(\w+)(?:\s[^>]*)?>([^<]*)<\/(?:\w+:)?\1>/g;
    let f;
    while ((f = fre.exec(m[1]))) obj[f[1]] = decode(f[2]);
    out.push(obj);
  }
  return out;
}

// Lấy trường theo nhiều tên ứng viên, không phân biệt hoa/thường.
function pick(obj, names) {
  const keys = Object.keys(obj || {});
  for (const n of names) {
    const k = keys.find((x) => x.toLowerCase() === n.toLowerCase());
    if (k && obj[k] !== '') return obj[k];
  }
  return '';
}

module.exports = { esc, decode, inner, records, pick };
