// Máy chủ thử: mỗi đường dẫn giả lập một kiểu máy chủ ngoài đời.
const http = require('http'), crypto = require('crypto');
const du = Buffer.alloc(6 * 1024 * 1024 + 123);
for (let i = 0, x = 1; i < du.length; i++) { x = (x * 1103515245 + 12345) >>> 0; du[i] = x >>> 16; }
const du2 = Buffer.from(du).reverse();
const khoa = Buffer.from('0123456789abcdef');
const phanHls = i => du.subarray(i * 300000, (i + 1) * 300000);
const dem = {}; let mo = 0;
const h = {
  gui(q, s, b, o = {}) {
    const hd = { 'Content-Type': 'application/zip', 'Accept-Ranges': 'bytes', ETag: o.etag || '"a1"', ...o.hd };
    let m = /bytes=(\d+)-(\d*)/.exec(q.headers.range || ''), tu = 0, den = b.length - 1, ma = 200;
    if (m && q.headers['if-range'] && q.headers['if-range'] !== hd.ETag) m = null;
    if (m) { tu = +m[1]; if (m[2]) den = Math.min(den, +m[2]); if (tu >= b.length) { s.writeHead(416); return s.end(); } ma = 206; hd['Content-Range'] = `bytes ${tu}-${den}/${b.length}`; }
    hd['Content-Length'] = den - tu + 1; s.writeHead(ma, hd);
    let p = tu; const kh = o.khoi || 65536;
    const buoc = () => { if (s.destroyed) return; if (o.dut && p - tu >= o.dut && p <= den) return s.destroy(); if (p > den) return s.end();
      const n = Math.min(kh, den - p + 1); s.write(b.subarray(p, p + n)); p += n; o.tre ? setTimeout(buoc, o.tre) : setImmediate(buoc); };
    buoc();
  }
};
const may = khac => http.createServer((q, s) => {
  const u = new URL(q.url, 'http://x'), p = u.pathname; dem[p] = (dem[p] || 0) + 1;
  if (p === '/dem') { s.end(JSON.stringify(dem)); return; }
  if (p === '/cham.zip') return h.gui(q, s, du, { khoi: 16384, tre: 20 });
  if (p === '/thuong.zip') return h.gui(q, s, du, { tre: 2 });
  if (p === '/dut.zip') return h.gui(q, s, du, { dut: 400000 });
  if (p === '/doi.zip') return u.search || dem.doi ? h.gui(q, s, du2, { etag: '"b2"' }) : h.gui(q, s, du, { khoi: 16384, tre: 20 });
  if (p === '/doi-ngay') { dem.doi = 1; return s.end(); }
  if (p === '/khongrange.zip') { s.writeHead(200, { 'Content-Length': du.length }); return s.end(du); }
  if (p === '/khongbiet') { s.writeHead(200, { 'Content-Type': 'application/pdf', 'Content-Disposition': Buffer.from('attachment; filename="báo cáo.pdf"').toString('latin1') }); s.write(du.subarray(0, 1e6)); return s.end(du.subarray(1e6)); }
  if (p === '/2ketnoi.zip') { if (mo >= 2) { s.writeHead(503); return s.end(); } mo++; s.on('close', () => mo--); return h.gui(q, s, du, { tre: 3 }); }
  if (p === '/motlan.zip') { if (dem[p] > 1) { s.writeHead(403); return s.end(); } return h.gui(q, s, du, { tre: 1 }); }
  if (p === '/rong.txt') { if (q.headers.range) { s.writeHead(416); return s.end(); } s.writeHead(200, { 'Content-Length': 0 }); return s.end(); }
  if (p === '/dangnhap.zip') { s.writeHead(200, { 'Content-Type': 'text/html' }); return s.end('<h1>Login</h1>'); }
  if (p === '/404.zip') { s.writeHead(404); return s.end(); }
  if (p === '/hiemdoc') return h.gui(q, s, du.subarray(0, 1000), { hd: { 'Content-Disposition': "attachment; filename*=UTF-8''..%2F..%2Fcon.exe" } });
  if (p === '/cookie') { if (khac || q.headers.cookie !== 'phien=bimat') { s.writeHead(khac && !q.headers.cookie ? 200 : 403, {}); return s.end('sach'); } s.writeHead(302, { Location: `http://localhost:${+process.argv[2] + 1}/cookie` }); return s.end(); }
  if (p === '/hls/master.m3u8') { s.writeHead(200, { 'Content-Type': 'application/vnd.apple.mpegurl', 'Access-Control-Allow-Origin': '*' }); return s.end('#EXTM3U\n#EXT-X-STREAM-INF:BANDWIDTH=100,RESOLUTION=320x180\nthap.m3u8\n#EXT-X-STREAM-INF:BANDWIDTH=900,RESOLUTION=1280x720\ncao.m3u8\n'); }
  if (p === '/hls/cao.m3u8') { s.writeHead(200, { 'Content-Type': 'application/vnd.apple.mpegurl', 'Access-Control-Allow-Origin': '*' }); return s.end('#EXTM3U\n#EXT-X-MEDIA-SEQUENCE:7\n#EXT-X-KEY:METHOD=AES-128,URI="k.bin"\n' + [...Array(12).keys()].map(i => `#EXTINF:4,\ns${i}.ts`).join('\n') + '\n#EXT-X-ENDLIST\n'); }
  if (p === '/hls/drm.m3u8') return s.end('#EXTM3U\n#EXT-X-KEY:METHOD=SAMPLE-AES,URI="skd://x"\n#EXTINF:4,\na.ts\n#EXT-X-ENDLIST');
  if (p === '/hls/k.bin') return s.end(khoa);
  let m = /^\/hls\/s(\d+)\.ts$/.exec(p);
  if (m) { if (dem[p] === 1 && m[1] === '3') return s.destroy(); const iv = Buffer.alloc(16); iv.writeUInt32BE(7 + +m[1], 12); const c = crypto.createCipheriv('aes-128-cbc', khoa, iv); const b = Buffer.concat([c.update(phanHls(+m[1])), c.final()]); return setTimeout(() => s.end(b), 60); }
  if (p === '/phim.mp4') return h.gui(q, s, du, { hd: { 'Content-Type': 'video/mp4' } });
  if (p === '/trang') { s.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8' }); return s.end(`<title>Phim hay: tập 1</title><a id=a href="/thuong.zip">zip</a> <a id=b href="/ghichu.xyz" download>xyz</a> <a href="/phim.mp4">mp4</a><br><video id=v src="/phim.mp4" width=480 height=270 controls></video><script>document.cookie='phien=bimat'; setTimeout(()=>fetch('/hls/master.m3u8').then(()=>fetch('/hls/cao.m3u8')),300)</script>`); }
  if (p === '/ghichu.xyz') { s.writeHead(200, { 'Content-Type': 'application/octet-stream' }); return s.end('xyz'); }
  s.writeHead(404); s.end();
});
const cong = +process.argv[2]; may(false).listen(cong, '127.0.0.1'); may(true).listen(cong + 1);
require('fs').writeFileSync(process.argv[3], [du, du2, Buffer.concat([...Array(12).keys()].map(phanHls))].map(b => crypto.createHash('md5').update(b).digest('hex')).join(' '));
