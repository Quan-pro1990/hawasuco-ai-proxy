// Thử trọn vòng: Chromium thật + tiện ích thật + TaiNhanh.exe thật (chạy bằng mono). Cần Xvfb (DISPLAY) và maychu.js đang chạy.
// node dau-cuoi.js <cổng> <thư mục tạm> <thư mục dung> <tệp md5>
const { chromium } = require('playwright'), fs = require('fs'), path = require('path'), cp = require('child_process'), crypto = require('crypto');
const [, , cong, tam, dung, tepMd5] = process.argv, goc = 'http://127.0.0.1:' + cong, md5s = fs.readFileSync(tepMd5, 'utf8').split(' ');
const ngu = ms => new Promise(r => setTimeout(r, ms));
const md5 = p => fs.existsSync(p) ? crypto.createHash('md5').update(fs.readFileSync(p)).digest('hex') : 'không có tệp';
const cho = async (f, ms = 15000) => { for (let t = 0; t < ms; t += 100) { const k = await f(); if (k) return k; await ngu(100); } return false; };
let hong = 0; const kt = (t, d, them = '') => { if (!d) hong++; console.log((d ? 'ĐẠT  ' : 'HỎNG ') + t + (d ? '' : '  -> ' + them)); };
(async () => {
  const kho = path.join(tam, 'kho', 'TaiNhanh'), tai = path.join(tam, 'tai'), hoSo = path.join(tam, 'hoso'), exe = path.join(dung, 'TaiNhanh.exe');
  fs.mkdirSync(kho, { recursive: true }); fs.mkdirSync(tai, { recursive: true }); fs.mkdirSync(path.join(hoSo, 'NativeMessagingHosts'), { recursive: true });
  const cd = o => fs.writeFileSync(path.join(kho, 'caidat.json'), JSON.stringify({ ThuMucGoc: tai, PhanLoaiThuMuc: true, SoKetNoi: 8, SoTaiDongThoi: 3, BatTrinhDuyet: true, DuoiBat: 'zip mp4', HoiTruoc: false, ThongBaoXong: false, TrangLoaiTru: '', ...o }));
  cd({});
  const mt = { ...process.env, XDG_DATA_HOME: path.join(tam, 'kho'), LANG: 'C.UTF-8' };
  const vo = path.join(tam, 'caunoi.sh'); fs.writeFileSync(vo, `#!/bin/bash\nexport XDG_DATA_HOME='${mt.XDG_DATA_HOME}' LANG=C.UTF-8\nexec mono '${exe}' "$@"\n`, { mode: 0o755 });
  const app = cp.spawn('mono', [exe], { env: mt, stdio: 'inherit' });
  if (!await cho(() => fs.existsSync(path.join(kho, 'kenh.txt')) && fs.existsSync(path.join(kho, 'caunoi-chrome.json')))) { kt('phần mềm khởi động', false); process.exit(1); }
  const m = JSON.parse(fs.readFileSync(path.join(kho, 'caunoi-chrome.json'))); m.path = vo;
  fs.writeFileSync(path.join(hoSo, 'NativeMessagingHosts', m.name + '.json'), JSON.stringify(m));
  const ext = path.join(dung, 'TienIch', 'chrome');
  const tr = await chromium.launchPersistentContext(hoSo, { channel: 'chromium', headless: false, viewport: { width: 900, height: 600 }, acceptDownloads: true, args: ['--no-sandbox', '--no-proxy-server', `--disable-extensions-except=${ext}`, `--load-extension=${ext}`] });
  try {
    const sw = tr.serviceWorkers()[0] ?? await tr.waitForEvent('serviceworker');
    sw.on('console', t => console.log('  [tiện ích]', t.text()));
    kt('mã tiện ích khớp với phần mềm', m.allowed_origins[0].includes(new URL(sw.url()).host), sw.url());
    // Playwright tự cướp lượt tải; trả về hành vi mặc định như người dùng thật.
    const ct = await tr.browser()?.newBrowserCDPSession?.().catch(() => null);
    const p = await tr.newPage(); const c = ct ?? await tr.newCDPSession(p);
    await c.send('Browser.setDownloadBehavior', { behavior: 'default' }).catch(e => console.log('  cdp', e.message));
    await p.goto(goc + '/trang'); await ngu(1500);
    const ds = () => sw.evaluate(async () => Object.values(await chrome.storage.session.get()).flatMap(x => x.ds));
    const md = await cho(async () => { const d = await ds(); return d.length >= 2 && d; }) || await ds();
    kt('tự dò ra video mp4 và HLS (bản tổng, ẩn bản con)', md.length === 2 && md.some(x => x.url.endsWith('/phim.mp4')) && md.some(x => x.url.endsWith('master.m3u8') && x.net === 720), JSON.stringify(md));
    await p.screenshot({ path: path.join(tam, 'nut.png') });

    await p.click('#a');
    kt('bấm link .zip: TaiNhanh tự bắt và tải đúng', await cho(() => md5(path.join(tai, 'Tep nen', 'thuong.zip')) === md5s[0]), md5(path.join(tai, 'Tep nen', 'thuong.zip')));
    const dl = () => sw.evaluate(async () => (await chrome.downloads.search({})).map(x => x.filename + ' ' + x.state));
    kt('trình duyệt không tải trùng', (await dl()).length === 0, JSON.stringify(await dl()));
    await p.click('#b');
    kt('đuôi không nằm trong danh sách: để trình duyệt tải', await cho(async () => (await dl()).length === 1), JSON.stringify(await dl()));

    // Bảng nhỏ của tiện ích: tải video HLS và mp4
    const b = await tr.newPage(); await p.bringToFront();
    const tab = await sw.evaluate(async () => (await chrome.tabs.query({ url: 'http://127.0.0.1/*' }))[0]?.id);
    await b.goto(new URL('bang.html', sw.url()).href);
    kt('bảng nhỏ báo đã kết nối', await cho(async () => (await b.textContent('#tt')).includes('Đang tự động')), await b.textContent('#tt'));
    for (const x of md) { const r = await b.evaluate(o => chrome.runtime.sendMessage(o), { loai: 'taiMedia', tabId: tab, url: x.url }); if (!r.ok) console.log('  ', r.loi); }
    const v = path.join(tai, 'Video');
    kt('tải video mp4, đặt tên theo tiêu đề trang', await cho(() => md5(path.join(v, 'Phim hay tập 1.mp4')) === md5s[0]), fs.existsSync(v) && fs.readdirSync(v).join());
    kt('tải video HLS mã hoá, ghép đúng', await cho(() => md5(path.join(v, 'Phim hay tập 1.ts')) === md5s[2]), fs.existsSync(v) && fs.readdirSync(v).join());
    const la = await b.evaluate(o => chrome.runtime.sendMessage(o), { loai: 'taiMedia', tabId: tab, url: 'http://127.0.0.1/la.mp4' });
    kt('từ chối link video lạ', !la.ok);
    await ngu(800); cp.execSync(`import -window root '${path.join(tam, 'chinh.png')}'`);
    const tc = await b.evaluate(o => chrome.runtime.sendMessage(o), { loai: 'taiTatCa', tabId: tab });
    kt('gửi mọi link trong trang', tc.ok, tc.loi); await ngu(2000);
    cp.execSync(`import -window root '${path.join(tam, 'nhieu.png')}'`);

    // Phần mềm tắt hẳn: trình duyệt phải tự tải, không mất tệp
    app.kill('SIGKILL'); fs.writeFileSync(path.join(kho, 'kenh.txt'), '1\nsai');
    fs.writeFileSync(vo, '#!/bin/bash\nexit 1\n');
    await sw.evaluate(() => { lucHoi = 0; });
    const n = (await dl()).length; await p.bringToFront(); await p.click('#a');
    kt('phần mềm hỏng: trả lượt tải về trình duyệt', await cho(async () => (await dl()).length === n + 1), JSON.stringify(await dl()));
  } finally { await tr.close(); app.kill('SIGKILL'); }
  console.log(hong ? hong + ' HỎNG' : 'TẤT CẢ ĐẠT'); process.exit(hong);
})().catch(e => { console.error(e); process.exit(1); });
