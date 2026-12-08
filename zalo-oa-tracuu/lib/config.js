'use strict';
const path = require('path');

function loadConfig(env = process.env) {
  return {
    port: Number(env.PORT || 3000),
    publicBaseUrl: String(env.PUBLIC_BASE_URL || '').replace(/\/$/, ''),
    linkSecret: env.LINK_SECRET || '',
    linkTtlHours: Number(env.LINK_TTL_HOURS || 24),
    storeFile: env.STORE_FILE || path.join(__dirname, '..', 'data', 'lienket.json'),
    zalo: {
      appId: env.ZALO_APP_ID || '',
      secretKey: env.ZALO_SECRET_KEY || '',
      oaId: env.ZALO_OA_ID || '',
      refreshToken: env.ZALO_REFRESH_TOKEN || '',
      tokenFile: env.ZALO_TOKEN_FILE || path.join(__dirname, '..', 'data', 'zalo_tokens.json'),
    },
  };
}

// Danh sách biến bắt buộc còn thiếu.
function thieu(cfg) {
  const out = [];
  if (!cfg.zalo.appId) out.push('ZALO_APP_ID');
  if (!cfg.zalo.secretKey) out.push('ZALO_SECRET_KEY');
  if (!cfg.zalo.oaId) out.push('ZALO_OA_ID');
  if (!cfg.zalo.refreshToken && !require('fs').existsSync(cfg.zalo.tokenFile)) out.push('ZALO_REFRESH_TOKEN');
  if (!cfg.publicBaseUrl.startsWith('https://')) out.push('PUBLIC_BASE_URL (https)');
  if (cfg.linkSecret.length < 32) out.push('LINK_SECRET (tối thiểu 32 ký tự)');
  return out;
}

module.exports = { loadConfig, thieu };
