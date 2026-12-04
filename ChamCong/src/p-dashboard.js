/* Dashboard toàn màn hình (giống dashboard của phần mềm Thất thoát nước): nút "Dashboard" trên thanh tiêu đề mở lớp phủ
   toàn màn hình – thẻ toàn công ty (số lớn) và lưới thẻ từng phòng / đội theo kỳ đang chọn. Nút "Toàn màn hình" dùng
   Fullscreen API (treo màn hình lớn, ti vi phòng họp); ‹ › đổi kỳ; Esc hoặc ✕ để đóng; tự làm mới mỗi phút.
   Tài khoản không có quyền xem tiền lương: chỉ hiện lao động, ngày công, làm thêm giờ, chấm công. */
(function () {
  'use strict';
  var App = window.App, TL = window.TL, h = App.h;
  var dang = null;   // lớp phủ đang mở

  function tr(v) { return App.so(Math.round((+v || 0) / 1e5) / 10) + ' tr'; }
  function lechPT(moi, cu) { return cu ? Math.round((moi - cu) / cu * 1000) / 10 : null; }
  function chuLech(p) { return p == null ? '' : (p > 0 ? '▲ +' : p < 0 ? '▼ ' : '') + App.so(p) + '%'; }
  function lopLech(p) { return p == null || Math.abs(p) < 0.05 ? '' : p > 0 ? 'tang' : 'giam'; }
  function kyTruoc(y, m) { return m === 1 ? { y: y - 1, m: 12 } : { y: y, m: m - 1 }; }

  /** Số liệu của kỳ: toàn công ty + từng phòng / đội */
  function soLieu(y, m) {
    var db = App.db, bl = TL.tinhBangLuong(db, y, m), kt = kyTruoc(y, m), blT = TL.tinhBangLuong(db, kt.y, kt.m);
    var hn = App.homNay(), ngayK = TL.ngayKy(db, y, m), le = TL.bangNgayLe(db), cc = bl.congChuan || 0, toiDaOT = +db.caiDat.otToiDaThang || 40;
    var dv = {}, thuTu = [];
    function lay(ma) {
      if (!dv[ma]) { dv[ma] = { ma: ma, ten: TL.tenPhongBan(db, ma) || 'Chưa phân phòng, đội', nguoi: 0, nu: 0, thuViec: 0, congHL: 0, ot: 0, tn: 0, tl: 0, tnTruoc: 0,
        vuotOT: 0, oTrong: 0, oCan: 0, hdHet: 0, hdSap: 0, nghiNay: 0, lamNay: 0 }; thuTu.push(ma); }
      return dv[ma];
    }
    App.dsDonVi().forEach(function (p) { lay(p.ma); });
    var nvKy = {}; TL.dsNhanVienKy(db, y, m).forEach(function (nv) { nvKy[nv.id] = nv; });
    bl.rows.forEach(function (r) {
      var d = lay(r.phongBan || ''), nv = nvKy[r.nvId] || {};
      d.nguoi++; if (/n[ữu]/i.test(nv.gioiTinh || '')) d.nu++; if (r.thuViec || nv.trangThai === 'thu_viec') d.thuViec++;
      d.congHL += r.cong.congHL || 0; d.ot += r.cong.otTong || 0; d.tn += r.tongThuNhap || 0; d.tl += r.thucLinh || 0;
      if (toiDaOT && (r.cong.otTong || 0) > toiDaOT) d.vuotOT++;
    });
    blT.rows.forEach(function (r) { if (dv[r.phongBan || '']) dv[r.phongBan || ''].tnTruoc += r.tongThuNhap || 0; });
    // chấm công: ô còn trống đến hôm nay, hôm nay đi làm / nghỉ
    var kh = TL.bangKyHieu(db), d0 = new Date(), hy = d0.getFullYear(), hm = d0.getMonth() + 1, hd = d0.getDate(), trongKy = hn >= ngayK[0].iso && hn <= ngayK[ngayK.length - 1].iso;
    Object.keys(nvKy).forEach(function (id) {
      var nv = nvKy[id], d = lay(TL.donViTheoKy(db, nv, y, m).phongBan || '');
      if (nv.hinhThuc === 'gio') return;
      ngayK.forEach(function (x) {
        if (x.iso > hn || !TL.nvLamNgay(nv, x.y, x.m, x.d) || TL.loaiNgay(db, x.y, x.m, x.d, le, nv) === 'nghi') return;
        d.oCan++; if (!TL.oNgay(db, 'cc', nv.id, x.y, x.m, x.d)) d.oTrong++;
      });
      if (trongKy && TL.nvLamNgay(nv, hy, hm, hd)) {
        var k = kh[String(TL.oNgay(db, 'cc', nv.id, hy, hm, hd) || '').toUpperCase()];
        if (k) { if (k.nhom === 'lam' || k.sp) d.lamNay++; else d.nghiNay++; }
      }
    });
    // hợp đồng hết hạn / sắp hết hạn (30 ngày) theo đơn vị hiện tại
    (App.duLieuKyLai ? App.duLieuKyLai() : []).forEach(function (r) {
      if (r.nhom !== 'het' && r.nhom !== 's30') return;
      var d = dv[r.nv.phongBan || '']; if (!d) return;
      if (r.nhom === 'het') d.hdHet++; else d.hdSap++;
    });
    var ds = thuTu.map(function (k) { return dv[k]; }).filter(function (d) { return d.nguoi || d.tnTruoc; });
    var moi = 0, nghi = 0, dau = TL.batDauKy(db, y, m), cuoi = TL.ketThucKy(db, y, m);
    db.nhanVien.forEach(function (nv) { if (nv.ngayVao && nv.ngayVao >= dau && nv.ngayVao <= cuoi) moi++; if (nv.ngayNghi && nv.ngayNghi >= dau && nv.ngayNghi <= cuoi) nghi++; });
    var tong = { nguoi: 0, nu: 0, thuViec: 0, congHL: 0, ot: 0, oTrong: 0, oCan: 0, hdHet: 0, hdSap: 0, nghiNay: 0, lamNay: 0, vuotOT: 0 };
    ds.forEach(function (d) { Object.keys(tong).forEach(function (k) { tong[k] += d[k]; }); });
    return { bl: bl, t: bl.tong, tTruoc: blT.tong, ds: ds, tong: tong, cc: cc, ngayK: ngayK, trongKy: trongKy, moi: moi, nghi: nghi, toiDaOT: toiDaOT,
      choDuyet: (db.donNghi || []).filter(function (d) { return d.trangThai === 'cho'; }).length };
  }

  function veNoiDung(ov) {
    var db = App.db, y = App.ky.y, m = App.ky.m, s = soLieu(y, m), t = s.t, tien = App.quyen('lg') >= 1, khoa = App.thangKhoa();
    var d0 = s.ngayK[0].iso, d1 = s.ngayK[s.ngayK.length - 1].iso, gio = new Date();
    ov.querySelector('.dash-ky').textContent = (db.congTy.ten || '') + ' · Kỳ lương tháng ' + m + '/' + y + ' (' + TL.hienNgay(d0).slice(0, 5) + ' – ' + TL.hienNgay(d1) + ')' +
      (khoa ? ' · đã chốt' : '') + ' · cập nhật ' + TL.pad(gio.getHours()) + ':' + TL.pad(gio.getMinutes());
    var bq = s.tong.nguoi ? Math.round(s.tong.congHL / s.tong.nguoi * 10) / 10 : 0, pTN = lechPT(t.tongThuNhap, s.tTruoc.tongThuNhap);
    var tienDo = s.tong.oCan ? Math.round((s.tong.oCan - s.tong.oTrong) / s.tong.oCan * 1000) / 10 : 100;
    var h0 = '<div class="dash-toan">' +
      (tien ? '<div><small>Tổng thu nhập toàn công ty</small><b>' + tr(t.tongThuNhap) + '</b>' + (pTN != null ? '<em class="' + lopLech(pTN) + '">' + chuLech(pTN) + ' so tháng trước</em>' : '') + '</div>' +
        '<div><small>Lãnh kỳ II</small><b>' + tr(t.thucLinh) + '</b><em>Tạm ứng kỳ I ' + tr(t.tamUng) + '</em></div>' : '') +
      '<div><small>Lao động trong kỳ</small><b>' + App.tien(s.tong.nguoi) + '</b><em>' + (s.moi ? '+' + s.moi + ' mới vào' : '') + (s.moi && s.nghi ? ' · ' : '') + (s.nghi ? s.nghi + ' nghỉ việc' : '') + (!s.moi && !s.nghi ? 'không biến động' : '') + '</em></div>' +
      '<div><small>Ngày công hưởng lương</small><b>' + App.so(s.tong.congHL) + '</b><em>bình quân ' + App.so(bq) + ' / ' + App.so(s.cc) + ' công</em></div>' +
      '<div class="dash-chips">' +
      '<span>Nữ ' + s.tong.nu + '</span>' + (s.tong.thuViec ? '<span>Thử việc ' + s.tong.thuViec + '</span>' : '') +
      '<span>Làm thêm ' + App.so(Math.round(s.tong.ot * 10) / 10) + ' giờ</span>' +
      (tien ? '<span>Bảo hiểm NLĐ + DN ' + tr(t.tongBH + t.dn.tong) + '</span><span>Thuế TNCN ' + tr(t.thue) + '</span><span>Chi phí lương DN ' + tr(t.chiPhiDN) + '</span>' : '') +
      '<span>Chấm công ' + App.so(tienDo) + '%</span>' + '</div></div>';
    // hôm nay, cần chú ý
    var chu = [];
    if (s.trongKy) chu.push('<span class="ok">Hôm nay đi làm ' + s.tong.lamNay + '</span>', '<span>Nghỉ ' + s.tong.nghiNay + '</span>');
    if (s.tong.oTrong) chu.push('<span class="canh">' + s.tong.oTrong + ' ô chưa chấm công</span>');
    if (s.choDuyet) chu.push('<span class="canh">' + s.choDuyet + ' đơn nghỉ chờ duyệt</span>');
    if (s.tong.hdHet) chu.push('<span class="nguy">' + s.tong.hdHet + ' hợp đồng đã hết hạn chưa ký lại</span>');
    if (s.tong.hdSap) chu.push('<span class="canh">' + s.tong.hdSap + ' hợp đồng hết hạn trong 30 ngày</span>');
    if (s.tong.vuotOT) chu.push('<span class="nguy">' + s.tong.vuotOT + ' người làm thêm quá ' + s.toiDaOT + ' giờ/tháng</span>');
    if (chu.length) h0 += '<div class="dash-chu-y">' + chu.join('') + '</div>';
    // lưới thẻ từng phòng / đội
    var max = 0;
    s.ds.forEach(function (d) { max = Math.max(max, tien ? Math.max(d.tn, d.tnTruoc) : d.nguoi); });
    if (!max) max = 1;
    h0 += '<div class="dash-luoi">';
    if (!s.ds.length) h0 += '<div class="mo">Chưa có số liệu trong kỳ này.</div>';
    s.ds.forEach(function (d) {
      var nguy = d.hdHet || d.vuotOT, canh = d.oTrong || d.hdSap, p = lechPT(d.tn, d.tnTruoc), bq2 = d.nguoi ? Math.round(d.congHL / d.nguoi * 10) / 10 : 0;
      var rong = Math.max(0, Math.min(100, (tien ? d.tn : d.nguoi) / max * 100)), moc = tien && d.tnTruoc ? Math.max(0, Math.min(100, d.tnTruoc / max * 100)) : null;
      var tdo = d.oCan ? Math.round((d.oCan - d.oTrong) / d.oCan * 100) : 100;
      h0 += '<div class="dash-the ' + (nguy ? 'vuot' : canh ? 'canh' : !d.nguoi ? 'thieu' : 'dat') + '" data-pb="' + h(d.ma) + '" title="Bấm để mở tổng quan đơn vị">' +
        '<div class="dash-ten"><b>' + h(d.ten) + '</b>' + (tien ? '<span>' + d.nguoi + ' người</span>' : '') + '</div>' +
        '<div class="dash-so">' + (tien ? tr(d.tn) : d.nguoi + '<small> người</small>') + '</div>' +
        '<div class="dash-thanh"><i style="width:' + rong.toFixed(1) + '%"></i>' + (moc != null ? '<em style="left:' + moc.toFixed(1) + '%" title="Tháng trước ' + tr(d.tnTruoc) + '"></em>' : '') + '</div>' +
        '<div class="dash-phu">' + (tien && p != null ? '<span class="' + lopLech(p) + '">' + chuLech(p) + ' so tháng trước</span>' : '') +
        (tien ? '<span>Lãnh kỳ II ' + tr(d.tl) + '</span>' : '') + '</div>' +
        '<div class="dash-phu"><span>Công BQ ' + App.so(bq2) + '/' + App.so(s.cc) + '</span>' + (d.ot ? '<span>Làm thêm ' + App.so(Math.round(d.ot * 10) / 10) + ' giờ</span>' : '') +
        (d.nu ? '<span>Nữ ' + d.nu + '</span>' : '') + (d.thuViec ? '<span>Thử việc ' + d.thuViec + '</span>' : '') + (s.trongKy ? '<span>Hôm nay nghỉ ' + d.nghiNay + '</span>' : '') + '</div>' +
        '<div class="dash-phu">' + '<span class="' + (d.oTrong ? 'canh' : 'ok') + '">Chấm công ' + tdo + '%' + (d.oTrong ? ' (còn ' + d.oTrong + ' ô)' : '') + '</span>' +
        (d.hdHet ? '<span class="nguy">' + d.hdHet + ' HĐ hết hạn</span>' : '') + (d.hdSap ? '<span class="canh">' + d.hdSap + ' HĐ sắp hết hạn</span>' : '') +
        (d.vuotOT ? '<span class="nguy">' + d.vuotOT + ' người quá ' + s.toiDaOT + ' giờ làm thêm</span>' : '') + '</div></div>';
    });
    h0 += '</div><p class="dash-chu">' + (tien ? 'Số lớn = tổng thu nhập của đơn vị trong kỳ; thanh xanh so với đơn vị cao nhất, vạch đen = tháng trước. '
      : 'Số lớn = số lao động trong kỳ. ') + 'Thẻ đỏ = có hợp đồng hết hạn chưa ký lại hoặc làm thêm quá ' + s.toiDaOT + ' giờ/tháng; thẻ cam = còn ô chưa chấm công hoặc hợp đồng sắp hết hạn. ' +
      'Bấm vào thẻ để mở tổng quan đơn vị.</p>';
    ov.querySelector('.dash-noidung').innerHTML = h0;
  }

  /** Mở lớp phủ toàn màn hình */
  App.moDashboard = function () {
    if (dang) return;
    var ov = document.createElement('div');
    ov.className = 'dashboard';
    ov.setAttribute('role', 'dialog'); ov.setAttribute('aria-label', 'Dashboard nhân sự – chấm công – tiền lương');
    ov.innerHTML = '<div class="dash-dau"><div><b>Nhân sự – Chấm công – Tiền lương</b><span class="dash-ky"></span></div>' +
      '<div class="dash-nut"><button type="button" data-d="truoc" title="Kỳ trước" aria-label="Kỳ trước">‹</button><button type="button" data-d="sau" title="Kỳ sau" aria-label="Kỳ sau">›</button>' +
      '<button type="button" data-d="toanman">Toàn màn hình</button><button type="button" data-d="dong" aria-label="Đóng">✕</button></div></div>' +
      '<div class="dash-noidung"><div class="mo">Đang tải…</div></div>';
    document.body.appendChild(ov);
    document.body.classList.add('co-dashboard');
    dang = ov;
    var hen = setInterval(function () { if (ov.isConnected && !document.hidden) ve(); }, 60000);
    function ve() { try { veNoiDung(ov); } catch (e) { ov.querySelector('.dash-noidung').innerHTML = '<div class="canh-bao">Không lập được dashboard: ' + h(e.message) + '</div>'; } }
    function nutTM() { var b = ov.querySelector('[data-d="toanman"]'); if (b) b.textContent = document.fullscreenElement ? 'Thoát toàn màn hình' : 'Toàn màn hình'; }
    function dong() {
      clearInterval(hen); dang = null;
      document.removeEventListener('keydown', phim, true); document.removeEventListener('fullscreenchange', nutTM);
      document.body.classList.remove('co-dashboard');
      if (document.fullscreenElement && document.exitFullscreen) document.exitFullscreen().catch(function () { });
      ov.remove();
    }
    function doiKy(n) { var m = App.ky.m + n, y = App.ky.y; if (m < 1) { m = 12; y--; } if (m > 12) { m = 1; y++; } App.datKy(y, m); ve(); }
    function phim(e) {
      if (e.key === 'Escape' && !document.fullscreenElement) { e.stopPropagation(); dong(); }
      else if (e.key === 'ArrowLeft' || e.key === 'ArrowRight') { e.preventDefault(); e.stopPropagation(); doiKy(e.key === 'ArrowLeft' ? -1 : 1); }
    }
    document.addEventListener('keydown', phim, true);
    document.addEventListener('fullscreenchange', nutTM);
    ov.addEventListener('click', function (e) {
      var b = e.target.closest('[data-d]'), d = b && b.getAttribute('data-d');
      if (d === 'dong') dong();
      else if (d === 'truoc') doiKy(-1);
      else if (d === 'sau') doiKy(1);
      else if (d === 'toanman') {
        var el = document.documentElement;
        if (document.fullscreenElement) document.exitFullscreen().catch(function () { });
        else if (el.requestFullscreen) el.requestFullscreen().catch(function () { App.bao('Trình duyệt không cho phép toàn màn hình (bấm F11).', 'loi'); });
        else App.bao('Trình duyệt này không hỗ trợ toàn màn hình – bấm F11.', 'loi');
      } else {
        var the = e.target.closest('.dash-the[data-pb]');
        if (the && App.duocXem('tongquandoi') && App.moTongQuanDoi) { dong(); App.moTongQuanDoi(the.dataset.pb); }
      }
    });
    ve();
  };
})();
