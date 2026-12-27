// Nút "Tải video" nổi trên trình phát, tự hiện khi trang có video tải được.
(() => {
  const api = globalThis.browser ?? globalThis.chrome;
  let ds = [], vo, goc, menu, an = false, dich = null;

  const co = b => b > 0 ? (b >= 1 << 30 ? (b / (1 << 30)).toFixed(1) + ' GB' : (b / (1 << 20)).toFixed(1) + ' MB') : '';
  const moTa = m => m.kieu === 'hls' ? 'Video (luồng HLS)' + (m.net ? ' – ' + m.net + 'p' : '') :
    (m.kieu === 'audio' ? 'Âm thanh' : 'Video') + ' ' + (/\.(\w{2,4})$/.exec(new URL(m.url).pathname)?.[1] ?? '').toUpperCase() + (co(m.kichThuoc) ? ' – ' + co(m.kichThuoc) : '');

  function dung() {
    vo = document.createElement('div');
    vo.style.cssText = 'all:initial;position:fixed;z-index:2147483647;display:none';
    goc = vo.attachShadow({ mode: 'closed' });
    const css = document.createElement('style');
    css.textContent = `*{box-sizing:border-box;font:600 13px "Segoe UI",sans-serif}
      .h{display:flex;background:#1e6ed2;border-radius:6px;box-shadow:0 2px 8px #0006;overflow:hidden}
      button{all:unset;color:#fff;padding:7px 12px;cursor:pointer;font:600 13px "Segoe UI",sans-serif}
      button:hover{background:#0003} button:focus-visible{outline:2px solid #fff;outline-offset:-3px}
      .m{margin-top:4px;background:#1b2430;border-radius:6px;box-shadow:0 2px 8px #0006;max-height:240px;overflow:auto}
      .m button{display:block;width:100%}`;
    const h = document.createElement('div'); h.className = 'h';
    const tai = document.createElement('button'); tai.textContent = '⬇ Tải video';
    const x = document.createElement('button'); x.textContent = '✕'; x.title = 'Ẩn nút trên trang này';
    menu = document.createElement('div'); menu.className = 'm'; menu.hidden = true;
    tai.onclick = e => { if (!e.isTrusted) return; if (ds.length === 1) gui(ds[0], tai); else { menu.hidden = !menu.hidden; } };
    x.onclick = e => { if (e.isTrusted) { an = true; vo.style.display = 'none'; } };
    h.append(tai, x); goc.append(css, h, menu);
    document.documentElement.append(vo);
  }

  async function gui(m, nut) {
    const cu = nut.textContent;
    let kq;
    try { kq = await api.runtime.sendMessage({ loai: 'taiMedia', url: m.url }); } catch (e) { kq = { ok: false, loi: e.message }; }
    nut.textContent = kq?.ok ? '✓ Đã chuyển sang TaiNhanh' : '⚠ ' + (kq?.loi ?? 'Lỗi');
    menu.hidden = true;
    setTimeout(() => { nut.textContent = cu; }, 3000);
  }

  function veMenu() {
    menu.replaceChildren(...ds.map(m => {
      const b = document.createElement('button');
      b.textContent = moTa(m); b.title = m.url;
      b.onclick = e => { if (e.isTrusted) gui(m, b); };
      return b;
    }));
  }

  function datCho() {
    if (an || !ds.length || !vo) return;
    // Trình phát lớn nhất đang thấy được.
    let to = 0; dich = null;
    for (const v of document.querySelectorAll('video')) {
      const r = v.getBoundingClientRect(), s = r.width * r.height;
      if (s > to && r.width > 200 && r.height > 110 && r.bottom > 0 && r.top < innerHeight) { to = s; dich = r; }
    }
    const cha = document.fullscreenElement && document.fullscreenElement.tagName !== 'VIDEO' ? document.fullscreenElement : document.documentElement;
    if (vo.parentNode !== cha) cha.append(vo);
    vo.style.display = dich ? 'block' : 'none';
    if (dich) { vo.style.top = Math.max(4, dich.top + 8) + 'px'; vo.style.right = Math.max(4, document.documentElement.clientWidth - dich.right + 8) + 'px'; }
  }

  let hen;
  function nhan(l) {
    ds = l.filter(m => m.kieu !== 'audio');
    if (!ds.length) return;
    if (!vo) { dung(); addEventListener('scroll', datCho, { passive: true, capture: true }); addEventListener('resize', datCho); hen = setInterval(datCho, 1000); }
    veMenu(); datCho();
  }
  api.runtime.onMessage.addListener(t => { if (t.loai === 'media') nhan(t.ds); });
  api.runtime.sendMessage({ loai: 'dsMedia' }).then(k => k?.ok && nhan(k.ds), () => {});
})();
