'use strict';
// Liên kết tải hóa đơn có chữ ký HMAC và hạn sử dụng; không cần lưu trạng thái trên máy chủ.

const crypto = require('crypto');

const b64u = (buf) => Buffer.from(buf).toString('base64url');

function sign(payloadB64, secret) {
  return crypto.createHmac('sha256', secret).update(payloadB64).digest('base64url');
}

function makeToken(data, secret, ttlSec, now = Date.now()) {
  const payload = b64u(JSON.stringify({ ...data, exp: Math.floor(now / 1000) + ttlSec }));
  return `${payload}.${sign(payload, secret)}`;
}

function openToken(token, secret, now = Date.now()) {
  const [payload, mac] = String(token || '').split('.');
  if (!payload || !mac) throw new Error('token sai định dạng');
  const want = sign(payload, secret);
  const a = Buffer.from(mac), b = Buffer.from(want);
  if (a.length !== b.length || !crypto.timingSafeEqual(a, b)) throw new Error('chữ ký không hợp lệ');
  const data = JSON.parse(Buffer.from(payload, 'base64url').toString('utf8'));
  if (data.exp * 1000 < now) throw new Error('liên kết đã hết hạn');
  return data;
}

module.exports = { makeToken, openToken };
