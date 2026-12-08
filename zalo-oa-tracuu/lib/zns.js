'use strict';
// Gửi thông báo ZNS (Zalo Notification Service) theo số điện thoại.
// CHƯA kiểm chứng với tài liệu hiện hành: endpoint, tên trường và mã lỗi thành công lấy từ kiến thức chung,
// có thể cấu hình bằng ZNS_URL. Kiểm tra trên developers.zalo.me trước khi bật thật.

const ZNS_URL_DEFAULT = 'https://business.openapi.zalo.me/message/template';

// Chuẩn hóa về dạng 84xxxxxxxxx.
function chuanHoaSdt(sdt) {
  let d = String(sdt || '').replace(/\D/g, '');
  if (d.startsWith('0')) d = '84' + d.slice(1);
  return d;
}

class ZnsSender {
  constructor({ zalo, templateId, url = process.env.ZNS_URL || ZNS_URL_DEFAULT }) {
    this.zalo = zalo;
    this.templateId = templateId;
    this.url = url;
  }

  // data: { ma_kh, ky, so_tien, han_tt, link } — tên khóa phải khớp biến trong template đã duyệt.
  async send(sdt, data, trackingId) {
    if (!this.templateId) throw new Error('Thiếu ZNS_TEMPLATE_ID');
    const token = await this.zalo.accessToken();
    const res = await fetch(this.url, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', access_token: token },
      body: JSON.stringify({
        phone: chuanHoaSdt(sdt),
        template_id: this.templateId,
        template_data: data,
        tracking_id: trackingId,
      }),
    });
    const j = await res.json().catch(() => ({}));
    if (j.error !== 0) throw new Error(`ZNS lỗi ${j.error}: ${j.message || ''}`);
    return j;
  }
}

module.exports = { ZnsSender, chuanHoaSdt };
