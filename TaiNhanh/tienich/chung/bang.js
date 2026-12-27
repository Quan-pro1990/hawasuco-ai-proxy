const api = globalThis.browser ?? globalThis.chrome;
const $ = id => document.getElementById(id);
const tt = (s, loi) => { $('tt').textContent = s; $('tt').className = loi ? 'loi' : ''; };
const hoi = async t => { const k = await api.runtime.sendMessage(t); if (!k?.ok) throw new Error(k?.loi || 'Không trả lời'); return k; };
const co = b => b > 0 ? ' – ' + (b / 1048576).toFixed(1) + ' MB' : '';
const lam = (nut, t) => nut.onclick = async () => { try { await hoi(t); close(); } catch (e) { tt(e.message, true); } };

(async () => {
  const [tab] = await api.tabs.query({ active: true, currentWindow: true });
  lam($('tatca'), { loai: 'taiTatCa', tabId: tab.id });
  lam($('mo'), { loai: 'mo' });
  const { ds } = await hoi({ loai: 'dsMedia', tabId: tab.id });
  if (!ds.length) $('ds').textContent = 'Chưa thấy. Hãy bấm phát video rồi mở lại bảng này.';
  for (const m of ds) {
    const b = document.createElement('button');
    b.textContent = m.kieu === 'hls' ? 'Video (luồng HLS)' + (m.net ? ` – ${m.net}p` : '') : decodeURIComponent(new URL(m.url).pathname.split('/').pop() || 'video') + co(m.kichThuoc);
    b.title = m.url;
    lam(b, { loai: 'taiMedia', url: m.url, tabId: tab.id });
    $('ds').append(b);
  }
  try {
    const { cauHinh } = await hoi({ loai: 'trangthai' });
    tt(cauHinh.bat ? 'Đang tự động bắt link tải.' : 'Tự động bắt link đang tắt (bật lại trong Cài đặt của TaiNhanh).');
  } catch { tt('Chưa kết nối được với phần mềm TaiNhanh. Hãy cài hoặc mở phần mềm trên máy.', true); }
})().catch(e => tt(e.message, true));
