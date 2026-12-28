// Nền của tiện ích: chặn lượt tải của trình duyệt, dò video, chuyển link cho TaiNhanh.
const api = globalThis.browser ?? globalThis.chrome;
const CAU_NOI = 'vn.tainhanh.caunoi';
const nutTrinhDuyet = api.action ?? api.browserAction;

const gui = tin => api.runtime.sendNativeMessage(CAU_NOI, tin);
const hetGio = (p, ms) => Promise.race([p, new Promise((_, loi) => setTimeout(() => loi(new Error('Quá thời gian chờ')), ms))]);

// ---------- Cấu hình (lưu trong phần mềm) ----------
let cauHinh = null, lucHoi = 0;
async function layCauHinh() {
  if (!cauHinh || Date.now() - lucHoi > 5000) {
    const c = await hetGio(gui({ loai: 'hoi', userAgent: navigator.userAgent }), 5000);
    if (!c?.ok) throw new Error(c?.loi || 'TaiNhanh không trả lời');
    cauHinh = c; lucHoi = Date.now();
  }
  return cauHinh;
}

const duoiCua = s => /\.([a-z0-9]{1,10})$/i.exec(s || '')?.[1].toLowerCase() ?? '';
const tenTuUrl = u => { try { return decodeURIComponent(new URL(u).pathname.split('/').pop()); } catch { return ''; } };
const mayCua = u => { try { return new URL(u).hostname; } catch { return ''; } };
const biLoaiTru = (ds, ...urls) => urls.some(u => { const m = mayCua(u); return m && ds.some(d => m === d || m.endsWith('.' + d)); });

async function layCookie(url) {
  try { return (await api.cookies.getAll({ url })).map(c => `${c.name}=${c.value}`).join('; '); } catch { return ''; }
}

async function guiTai(o) {
  const kq = await hetGio(gui({ loai: 'tai', userAgent: navigator.userAgent, cookie: await layCookie(o.url), ...o }), 20000);
  if (!kq?.ok) throw new Error(kq?.loi || 'TaiNhanh không nhận link');
}

// ---------- Bắt lượt tải ----------
// Tệp sinh ra từ biểu mẫu POST không tải lại bằng link được: để trình duyệt tự tải.
const urlPost = new Map();
api.webRequest.onBeforeRequest.addListener(d => {
  if (d.method !== 'GET') { urlPost.set(d.url, Date.now()); if (urlPost.size > 200) urlPost.delete(urlPost.keys().next().value); }
  else urlPost.delete(d.url);
}, { urls: ['http://*/*', 'https://*/*'], types: ['main_frame', 'sub_frame'] });

async function nenBat(item) {
  const url = item.finalUrl || item.url;
  if (!/^https?:/i.test(url) || item.byExtensionId || item.incognito || urlPost.has(url)) return false;
  const c = await layCauHinh();
  if (!c.bat || biLoaiTru(c.loaiTru, url, item.referrer)) return false;
  const co = Math.max(item.fileSize ?? -1, item.totalBytes ?? -1);
  if (co > 0 && co < c.toiThieu) return false;
  const ten = (item.filename || '').split(/[\\/]/).pop();
  return c.duoi.includes(duoiCua(ten)) || c.duoi.includes(duoiCua(tenTuUrl(url)));
}

async function chuyen(item) {
  const url = item.finalUrl || item.url;
  await guiTai({ url, tenTep: (item.filename || '').split(/[\\/]/).pop(), kichThuoc: Math.max(item.fileSize ?? -1, item.totalBytes ?? -1), mime: item.mime || '', referrer: item.referrer || '' });
}

async function boTai(id) {
  try { await api.downloads.cancel(id); } catch { /* đã xong trước khi kịp huỷ */ }
  try { await api.downloads.erase({ id }); } catch { /* không còn trong danh sách */ }
}

if (api.downloads.onDeterminingFilename) {
  // Chrome/Edge: trình duyệt chờ ta quyết định; TaiNhanh không chạy được thì trả lại cho trình duyệt.
  api.downloads.onDeterminingFilename.addListener((item, traLai) => {
    (async () => {
      try { if (await nenBat(item)) { await chuyen(item); await boTai(item.id); return; } }
      catch (e) { console.warn('TaiNhanh:', e.message); }
      traLai();
    })();
    return true;
  });
} else {
  // Firefox: tạm dừng, chuyển được thì huỷ, không thì cho chạy tiếp.
  api.downloads.onCreated.addListener(async item => {
    let dung = false;
    try {
      if (!await nenBat(item)) return;
      try { await api.downloads.pause(item.id); dung = true; } catch { /* tệp nhỏ đã xong */ }
      await chuyen(item);
      try { await api.downloads.cancel(item.id); } catch { /* đã xong */ }
      try { await api.downloads.removeFile(item.id); } catch { /* chưa thành tệp */ }
      await boTai(item.id);
    } catch (e) {
      console.warn('TaiNhanh:', e.message);
      if (dung) api.downloads.resume(item.id).catch(() => {});
    }
  });
}

// ---------- Dò video/âm thanh ----------
const khoaTab = t => 'tab' + t;
let hang = Promise.resolve(); // ghi lần lượt để hai phản hồi cùng lúc không đè nhau
const xepHang = f => (hang = hang.then(f).catch(e => console.warn('TaiNhanh:', e.message)));
const docMedia = async t => (await api.storage.session.get(khoaTab(t)))[khoaTab(t)] ?? { ds: [], bo: [] };

function themMedia(tabId, m, bo = []) {
  return xepHang(async () => {
    const k = await docMedia(tabId);
    k.bo.push(...bo);
    k.ds = k.ds.filter(x => !k.bo.includes(x.url));
    if (m && !k.bo.includes(m.url) && !k.ds.some(x => x.url === m.url)) k.ds.push(m);
    if (k.ds.length > 50) k.ds.shift();
    await api.storage.session.set({ [khoaTab(tabId)]: k });
    const chu = { text: k.ds.length ? String(k.ds.length) : '', tabId };
    try { await nutTrinhDuyet.setBadgeText(chu); } catch { return; } // tab đã đóng
    api.tabs.sendMessage(tabId, { loai: 'media', ds: k.ds }).catch(() => {});
  });
}

async function xetHls(tabId, url) {
  const r = await fetch(url, { credentials: 'include' });
  const s = await r.text();
  if (!s.trimStart().startsWith('#EXTM3U')) return;
  if (s.includes('#EXT-X-STREAM-INF')) {
    // Danh sách tổng: chỉ hiện nó, ẩn các bản con theo độ nét.
    const con = s.split('\n').map(x => x.trim()).filter(x => x && !x.startsWith('#')).map(x => new URL(x, r.url).href);
    for (const m of s.matchAll(/#EXT-X-MEDIA:.*?URI="([^"]+)"/g)) con.push(new URL(m[1], r.url).href);
    const net = Math.max(0, ...[...s.matchAll(/RESOLUTION=\d+x(\d+)/g)].map(m => +m[1]));
    await themMedia(tabId, { url, kieu: 'hls', net }, con);
  } else if (s.includes('#EXT-X-ENDLIST')) await themMedia(tabId, { url, kieu: 'hls', net: 0 });
}

const daXet = new Set();
api.webRequest.onHeadersReceived.addListener(d => {
  if (d.tabId < 0 || d.statusCode >= 300) return;
  const h = ten => d.responseHeaders?.find(x => x.name.toLowerCase() === ten)?.value ?? '';
  const mime = h('content-type').split(';')[0].trim().toLowerCase();
  const duoi = duoiCua(new URL(d.url).pathname);
  if (duoi === 'm3u8' || mime.includes('mpegurl')) {
    const k = d.tabId + ' ' + d.url;
    if (daXet.has(k)) return;
    daXet.add(k); if (daXet.size > 500) daXet.clear();
    xetHls(d.tabId, d.url).catch(() => {});
    return;
  }
  // Mảnh nhỏ của luồng phát không phải tệp trọn vẹn.
  if (!/^(video|audio)\//.test(mime) || mime === 'video/mp2t' || ['ts', 'm4s'].includes(duoi)) return;
  const co = +(/\/(\d+)$/.exec(h('content-range'))?.[1] ?? h('content-length')) || -1;
  if (co > 0 && co < 200 * 1024) return;
  themMedia(d.tabId, { url: d.url, kieu: mime.split('/')[0], mime, kichThuoc: co });
}, { urls: ['http://*/*', 'https://*/*'], types: ['media', 'xmlhttprequest', 'object', 'other'] }, ['responseHeaders']);

const xoaMedia = t => { for (const k of daXet) if (k.startsWith(t + ' ')) daXet.delete(k); return xepHang(() => api.storage.session.remove(khoaTab(t))); };
api.tabs.onRemoved.addListener(xoaMedia);
api.webNavigation.onCommitted.addListener(d => { if (d.frameId === 0) xoaMedia(d.tabId); }); // sang trang khác; trình duyệt tự xoá số trên biểu tượng

function tenVideo(m, tieuDe) {
  const goc = tenTuUrl(m.url), d = m.kieu === 'hls' ? '' : duoiCua(goc);
  const ten = (tieuDe || '').replace(/[\\/:*?"<>|\x00-\x1f]+/g, ' ').replace(/\s+/g, ' ').trim().slice(0, 120);
  return ten ? ten + (d ? '.' + d : m.kieu === 'hls' ? '.m3u8' : '') : goc;
}
const taiMedia = (m, tab) => guiTai({ url: m.url, kieu: m.kieu, mime: m.mime || '', kichThuoc: m.kichThuoc ?? -1, tenTep: tenVideo(m, tab?.title), referrer: tab?.url || '' });

// ---------- Lấy mọi link trong trang ----------
async function taiTatCa(tab) {
  const [{ result }] = await api.scripting.executeScript({ target: { tabId: tab.id }, func: () =>
    [...new Set([...document.querySelectorAll('a[href]')].map(a => a.href).concat([...document.querySelectorAll('img[src],video[src],audio[src],source[src]')].map(x => x.src)))] });
  const ds = result.filter(u => /^https?:/i.test(u)).map(u => u.split('#')[0]).filter((u, i, a) => a.indexOf(u) === i && u !== tab.url.split('#')[0]).slice(0, 3000);
  if (!ds.length) throw new Error('Trang này không có link nào');
  const kho = new Map(), links = [];
  for (const url of ds) {
    const k = new URL(url).origin;
    // Cookie theo thư mục hiếm gặp: lấy một lần cho mỗi máy chủ để trang nghìn link không bị chậm.
    if (!kho.has(k)) kho.set(k, await layCookie(url));
    links.push({ url, cookie: kho.get(k) });
  }
  const kq = await gui({ loai: 'nhieu', links, referrer: tab.url, userAgent: navigator.userAgent });
  if (!kq?.ok) throw new Error(kq?.loi || 'TaiNhanh không trả lời');
}

function baoLoi(tabId, e) {
  console.warn('TaiNhanh:', e.message);
  nutTrinhDuyet.setBadgeText({ text: '!', tabId });
  nutTrinhDuyet.setTitle({ title: 'TaiNhanh: ' + e.message, tabId });
}

// ---------- Menu chuột phải ----------
api.runtime.onInstalled.addListener(() => {
  layCauHinh().catch(e => console.warn('TaiNhanh:', e.message)); // báo cho phần mềm biết đã gắn xong
  api.contextMenus.removeAll(() => {
    api.contextMenus.create({ id: 'link', title: 'Tải bằng TaiNhanh', contexts: ['link', 'image', 'video', 'audio'] });
    api.contextMenus.create({ id: 'tatca', title: 'Tải tất cả link trong trang bằng TaiNhanh', contexts: ['page'] });
  });
});
api.contextMenus.onClicked.addListener(async (t, tab) => {
  try {
    if (t.menuItemId === 'tatca') return await taiTatCa(tab);
    const url = [t.linkUrl, t.srcUrl].find(u => /^https?:/i.test(u || ''));
    if (!url) throw new Error('Mục này không có link tải trực tiếp');
    await guiTai({ url, referrer: t.frameUrl || t.pageUrl || '' });
  } catch (e) { baoLoi(tab.id, e); }
});

// ---------- Tin từ bảng nhỏ và nút trên video ----------
api.runtime.onMessage.addListener((tin, nguon, traLoi) => {
  if (nguon.id !== api.runtime.id) return;
  (async () => {
    // Bảng nhỏ nói rõ tab nào; nút trên trang thì là chính tab đó.
    const tuBang = nguon.url?.startsWith(api.runtime.getURL(''));
    const tab = tuBang && tin.tabId != null ? await api.tabs.get(tin.tabId) : nguon.tab;
    switch (tin.loai) {
      case 'trangthai': return { ok: true, cauHinh: await layCauHinh() };
      case 'dsMedia': return { ok: true, ds: (await docMedia(tab.id)).ds };
      case 'taiMedia': {
        // Chỉ nhận link đã dò được, nội dung trang không tự chế ra link khác.
        const m = (await docMedia(tab.id)).ds.find(x => x.url === tin.url);
        if (!m) throw new Error('Link video đã hết hạn, hãy phát lại video');
        await taiMedia(m, tab); return { ok: true };
      }
      case 'taiTatCa': await taiTatCa(tab); return { ok: true };
      case 'mo': return await gui({ loai: 'mo' });
    }
  })().then(traLoi, e => traLoi({ ok: false, loi: e.message }));
  return true;
});
