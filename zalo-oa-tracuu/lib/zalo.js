'use strict';
// Zalo Official Account: xác thực webhook, quản lý access token, gửi tin nhắn CS.
// Tài liệu: developers.zalo.me (OA API v3.0, OAuth v4).

const crypto = require('crypto');
const fs = require('fs');
const path = require('path');

const API_CS = 'https://openapi.zalo.me/v3.0/oa/message/cs';
const API_TOKEN = 'https://oauth.zaloapp.com/v4/oa/access_token';
const TOKEN_ERRORS = new Set([-216, -124]); // token không hợp lệ / hết hạn

function sha256Hex(s) {
  return crypto.createHash('sha256').update(s, 'utf8').digest('hex');
}

// Header X-ZEvent-Signature = "mac=" + sha256(appId + rawBody + timestamp + secretKey)
function verifyWebhookSignature(rawBody, headerValue, { appId, secretKey }) {
  if (!appId || !secretKey) return false;
  let body;
  try { body = JSON.parse(rawBody); } catch { return false; }
  const got = String(headerValue || '').replace(/^mac=/i, '').trim().toLowerCase();
  const want = sha256Hex(String(appId) + rawBody + String(body.timestamp ?? '') + secretKey);
  if (got.length !== want.length) return false;
  return crypto.timingSafeEqual(Buffer.from(got), Buffer.from(want));
}

class TokenStore {
  constructor(file) {
    this.file = file;
    this.data = {};
    try { this.data = JSON.parse(fs.readFileSync(file, 'utf8')); } catch { /* chưa có */ }
  }
  get() { return this.data; }
  set(patch) {
    this.data = { ...this.data, ...patch };
    fs.mkdirSync(path.dirname(this.file), { recursive: true });
    // Refresh token của Zalo đổi mỗi lần làm mới, nên phải lưu lại ngay.
    fs.writeFileSync(this.file, JSON.stringify(this.data, null, 2), { mode: 0o600 });
  }
}

class ZaloOA {
  constructor({ appId, secretKey, oaId, refreshToken, tokenFile }) {
    this.appId = appId;
    this.secretKey = secretKey;
    this.oaId = String(oaId || '');
    this.bootRefreshToken = refreshToken;
    this.store = new TokenStore(tokenFile);
  }

  async refresh() {
    const rt = this.store.get().refresh_token || this.bootRefreshToken;
    if (!rt) throw new Error('Thiếu ZALO_REFRESH_TOKEN');
    const res = await fetch(API_TOKEN, {
      method: 'POST',
      headers: { 'Content-Type': 'application/x-www-form-urlencoded', secret_key: this.secretKey },
      body: new URLSearchParams({ app_id: this.appId, grant_type: 'refresh_token', refresh_token: rt }),
    });
    const j = await res.json().catch(() => ({}));
    if (!j.access_token) throw new Error('Làm mới token Zalo thất bại: ' + JSON.stringify(j));
    this.store.set({
      access_token: j.access_token,
      refresh_token: j.refresh_token || rt,
      expires_at: Date.now() + (Number(j.expires_in) || 3600) * 1000 - 60000,
    });
    return j.access_token;
  }

  async accessToken() {
    const { access_token, expires_at } = this.store.get();
    if (access_token && expires_at > Date.now()) return access_token;
    return this.refresh();
  }

  async post(userId, text, retry = true) {
    const token = await this.accessToken();
    const res = await fetch(API_CS, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', access_token: token },
      body: JSON.stringify({ recipient: { user_id: String(userId) }, message: { text } }),
    });
    const j = await res.json().catch(() => ({}));
    if (TOKEN_ERRORS.has(j.error) && retry) {
      await this.refresh();
      return this.post(userId, text, false);
    }
    if (j.error) throw new Error(`Zalo gửi tin lỗi ${j.error}: ${j.message || ''}`);
    return j;
  }

  // Gửi văn bản, tự chia nhỏ vì Zalo giới hạn độ dài tin.
  async sendText(userId, text, max = 1900) {
    const parts = [];
    let rest = String(text);
    while (rest.length > max) {
      let cut = rest.lastIndexOf('\n', max);
      if (cut < max / 2) cut = max;
      parts.push(rest.slice(0, cut));
      rest = rest.slice(cut);
    }
    parts.push(rest);
    for (const p of parts) await this.post(userId, p);
  }
}

module.exports = { ZaloOA, verifyWebhookSignature, sha256Hex };
