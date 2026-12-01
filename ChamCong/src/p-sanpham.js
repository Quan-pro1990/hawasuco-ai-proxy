/* Bảng chấm công → thẻ "Sản phẩm (ghi TLK)": bảng tổng hợp số lượng sản phẩm theo kỳ lương, theo mẫu
   "Bảng tổng hợp số lượng sản phẩm ghi TLK tiền nước" của Phòng Kinh doanh – Vật tư.
   - Kỳ trước: tổng phải ghi, đã trả lương, còn lại chưa trả lương (tự chuyển từ kỳ trước; chưa có số kỳ trước thì nhập tay)
   - Kỳ này: tổng phải ghi, đã ghi được, còn lại chưa trả lương (= phải ghi − đã ghi; tự chuyển sang kỳ sau)
   - Tổng số được trả lương = còn lại kỳ trước + đã ghi được kỳ này → × đơn giá (theo kỳ) vào Bảng lương → Lương sản phẩm.
   Lưu trong kho chấm công của kỳ: T.sp[nvId] = { 'HD.f', 'HD.g', 'HD.e', 'HD.gc' } – tài khoản phòng / đội nhập được, máy chủ ghép từng ô. */
(function () {
  'use strict';
  var App = window.App, TL = window.TL, h = App.h;
  var S = { ma: '', tatCa: false };
  function cn(s) { return App.boDau(String(s == null ? '' : s)).toLowerCase().replace(/\s+/g, ' ').trim(); }
  function coThe() { var db = App.db; return !!db && db.caiDat.luongSP !== false && (db.sanPham || []).length > 0; }
  function spChon(db) { var ds = db.sanPham || [], sp = ds.filter(function (x) { return x.ma === S.ma; })[0] || ds[0]; S.ma = sp ? sp.ma : ''; return sp; }
  /** Sản phẩm ghi chỉ số đồng hồ (TLK – thủy lượng kế) / hoá đơn tiền nước */
  function laTLK(sp) { return /(hoa don|ghi thu|ghi chi so|tlk|dong ho nuoc|thuy luong ke)/.test(cn(sp.ten)) || /^(hd|tlk)$/i.test(sp.ma); }
  /** Người làm sản phẩm này: sản phẩm chính trong hồ sơ, hoặc (sản phẩm đầu danh mục) chức vụ ghi thu / ghi chỉ số */
  function laNguoiSP(db, nv, chucVu, sp) {
    if (nv.maSP) return nv.maSP === sp.ma;
    return sp === db.sanPham[0] && /(ghi (thu|chi so|tlk|dong ho|nuoc|dien)|doc so|thu ngan|thu tien)/.test(cn(chucVu));
  }
  function soKy(y, m) { return { k1: m + '/' + y, k2: (m === 12 ? 1 : m + 1) + '/' + (m === 12 ? y + 1 : y) }; }
  function dm(iso) { return iso.slice(8, 10) + '/' + iso.slice(5, 7); }
  function so(v) { return v == null || v === '' ? '' : App.tien(v); }

  /** Các dòng của bảng (lọc theo phòng / đội, tìm kiếm) */
  function dsDong(db, y, m, sp, ctx) {
    var dvc = App.dvChamCong();
    return TL.dsNhanVienKy(db, y, m).map(function (nv) { return { nv: nv, dv: TL.donViTheoKy(db, nv, y, m) }; }).filter(function (o) {
      if (ctx.pb && o.dv.phongBan !== ctx.pb) return false;
      if (dvc && dvc.indexOf(o.dv.phongBan) < 0) return false;
      if (ctx.tim && !App.timKhop(o.nv.ma + ' ' + o.nv.hoTen, ctx.tim)) return false;
      o.s = TL.sanLuongSP(db, y, m, o.nv.id, sp.ma);
      return S.tatCa || o.s.co || laNguoiSP(db, o.nv, o.dv.chucVu, sp);
    });
  }
  function donGiaNV(db, nv, sp, dg) { return sp.ma === (nv.maSP || (db.sanPham[0] || {}).ma) && +nv.donGiaSP > 0 ? +nv.donGiaSP : dg; }
  function tong(rows, db, sp, dg) {
    var t = { c: 0, d: 0, e: 0, f: 0, g: 0, h: 0, i: 0, tien: 0 };
    rows.forEach(function (o) { ['c', 'd', 'e', 'f', 'g', 'h', 'i'].forEach(function (k) { t[k] += +o.s[k] || 0; }); t.tien += Math.round(o.s.i * donGiaNV(db, o.nv, sp, dg)); });
    return t;
  }
  function tenDonVi(db, rows, pb) {
    if (pb) return TL.tenPhongBan(db, pb);
    var ds = {}; rows.forEach(function (o) { ds[o.dv.phongBan] = 1; });
    var k = Object.keys(ds); return k.length === 1 ? TL.tenPhongBan(db, k[0]) : '';
  }
  function nhanCot(sp) {
    var t = laTLK(sp) ? 'TLK' : (sp.dvt || 'SP');
    return {
      t: t, tieuDe: laTLK(sp) ? 'BẢNG TỔNG HỢP SỐ LƯỢNG SẢN PHẨM GHI TLK TIỀN NƯỚC' : 'BẢNG TỔNG HỢP SỐ LƯỢNG SẢN PHẨM – ' + String(sp.ten).toUpperCase(),
      c: 'Tổng số ' + t + ' phải ghi', d: t + ' đã trả lương', e: t + ' còn lại chưa trả lương', f: 'Tổng ' + t + ' phải ghi', g: t + ' đã ghi được', h: 'Còn lại chưa trả lương',
      i: 'Tổng số ' + t + ' được trả lương'
    };
  }

  /* ================= Vẽ ================= */
  function ve(noi, ctx) {
    var db = App.db, y = App.ky.y, m = App.ky.m, key = TL.khoaKy(y, m), khoa = App.thangKhoa(), ngay = TL.ngayKy(db, y, m);
    var sp = spChon(db), dg = TL.donGiaSPKy(db, sp, key), xemTien = App.quyen('lg') >= 1, sua = !khoa && App.quyen('cc') >= 2;
    var rows = dsDong(db, y, m, sp, ctx), t = tong(rows, db, sp, dg), n = nhanCot(sp), kh = soKy(y, m);
    var d0 = ngay[0].iso, d1 = ngay[ngay.length - 1].iso, dv = tenDonVi(db, rows, ctx.pb), ct = db.congTy;
    var g1 = n.t + ' kỳ ' + kh.k1 + ' (còn lại, ghi tiếp từ ' + dm(d0) + ')', g2 = n.t + ' kỳ ' + kh.k2 + ' (ghi đến ' + dm(d1) + ')';
    var o = function (k, r, v, cls, ph) {
      return '<td class="' + (cls || 'so') + '">' + (sua ? '<input class="o-nhap ' + (k === 'gc' ? 'chu' : 'so') + ' khong-in" data-k="' + k + '" value="' + h(v) + '"' + (ph ? ' placeholder="' + h(ph) + '"' : '') +
        (k === 'gc' ? ' maxlength="120"' : ' inputmode="numeric"') + '><span class="chi-in">' + h(v || ph || '') + '</span>' : h(v || ph || '')) + '</td>';
    };
    var ten = laTLK(sp) ? 'TLK' : n.t;
    noi.innerHTML =
      (khoa ? '<div class="canh-bao khong-in" style="margin-bottom:12px;display:flex;gap:10px;align-items:center;flex-wrap:wrap"><span style="flex:1">Kỳ lương tháng ' + m + '/' + y + ' đã <b>chốt</b> nên không sửa được số lượng sản phẩm.</span><button class="nut" id="cc-mokhoa">' + App.icon('mo') + 'Mở khoá để sửa</button></div>' : '') +
      '<div class="the khong-in" style="padding:12px 14px"><div class="cc-cong">' + ctx.thanh +
      ((db.sanPham || []).length > 1 ? '<select id="sl-sp" title="Sản phẩm">' + db.sanPham.map(function (p) { return '<option value="' + h(p.ma) + '"' + (p.ma === sp.ma ? ' selected' : '') + '>' + h(p.ten) + '</option>'; }).join('') + '</select>' : '') +
      '<label class="chk"><input type="checkbox" id="sl-tatca"' + (S.tatCa ? ' checked' : '') + '> Hiện mọi nhân viên</label>' +
      '<span class="gian"></span>' +
      (sua ? '<button class="nut" id="sl-chep" title="Điền cột “' + h(n.f) + '” bằng số của kỳ trước (những dòng còn trống)">' + App.icon('dien') + 'Phải ghi = kỳ trước</button>' +
        '<button class="nut" id="sl-du" title="Những dòng đã có số phải ghi mà chưa nhập số đã ghi: đã ghi = phải ghi (ghi xong)">Đã ghi xong</button>' +
        '<label class="nut">' + App.icon('nhap') + 'Nhập từ Excel…<input type="file" id="sl-nhap" accept=".xlsx,.csv" class="an"></label>' : '') +
      '<button class="nut" id="sl-xuat">' + App.icon('tai') + 'Xuất Excel</button><button class="nut" id="sl-in">' + App.icon('in') + 'In</button></div>' +
      '<div class="mo nho" style="margin-top:8px">Kỳ công: <b>' + TL.hienNgay(d0) + ' – ' + TL.hienNgay(d1) + '</b>. ' +
      '<b>(7) Tổng số được trả lương = (3) còn lại kỳ trước chưa trả lương + (5) đã ghi được kỳ này</b>; phần chưa ghi xong (6) = (4) − (5) tự chuyển sang cột (3) của kỳ sau. ' +
      'Số (7) × <b>đơn giá ' + App.tien(dg) + ' đ/' + h(sp.dvt || 'đv') + '</b> đưa vào Bảng lương → Lương sản phẩm' + (App.duocXem('mucluong') ? ' (<a href="#mucluong" id="sl-dg">điều chỉnh đơn giá theo kỳ</a>)' : '') + '. ' +
      (sua ? 'Gõ số rồi Enter để xuống dòng; dán được cả cột số từ Excel (Ctrl+V). Cột (3) tự lấy từ kỳ trước – gõ số để nhập tay, xoá trống để trở về tự động.' : '') + '</div></div>' +
      // đầu trang in giống mẫu
      '<div class="chi-in sl-dau"><div><b>' + h(String(ct.ten || '').toUpperCase()) + '</b>' + (dv ? '<br><b>' + h(dv.toUpperCase()) + '</b>' : '') + '</div>' +
      '<div style="text-align:center"><b>CỘNG HOÀ XÃ HỘI CHỦ NGHĨA VIỆT NAM</b><br><b><u>Độc lập - Tự do - Hạnh phúc</u></b></div></div>' +
      '<div class="chi-in" style="text-align:center;margin:14px 0 8px"><div style="font-size:17px;font-weight:700">' + h(n.tieuDe) + '</div>' +
      (laTLK(sp) ? '<div style="font-weight:700">HOÁ ĐƠN KỲ ' + kh.k1.split('/')[0] + ' VÀ KỲ ' + kh.k2 + '</div>' : '<div style="font-weight:700">THÁNG ' + m + '/' + y + '</div>') +
      '<div><i>(Kỳ công từ ngày ' + TL.hienNgay(d0) + ' đến ngày ' + TL.hienNgay(d1) + ')</i></div></div>' +
      '<div class="cuon cao"><table class="bang sl-bang" id="sl-bang"><thead>' +
      '<tr><th rowspan="3">STT</th><th rowspan="3" style="min-width:170px">Họ và tên</th><th colspan="3">' + h(g1) + '</th><th colspan="3">' + h(g2) + '</th>' +
      '<th rowspan="2">' + h(n.i) + '</th><th rowspan="3" style="min-width:150px">Ghi chú</th>' + (xemTien ? '<th rowspan="3" class="khong-in">Thành tiền (đ)</th>' : '') + '</tr>' +
      '<tr><th>' + h(n.c) + '</th><th>' + h(n.d) + '</th><th>' + h(n.e) + '</th><th>' + h(n.f) + '</th><th>' + h(n.g) + '</th><th>' + h(n.h) + '</th></tr>' +
      '<tr class="sl-so"><th>(1)</th><th>(2)</th><th>(3)=(1)−(2)</th><th>(4)</th><th>(5)</th><th>(6)=(4)−(5)</th><th>(7)=(3)+(5)</th></tr></thead><tbody>' +
      (rows.length ? rows.map(function (x, k) {
        var s = x.s, tien = Math.round(s.i * donGiaNV(db, x.nv, sp, dg));
        return '<tr data-nv="' + x.nv.id + '"><td class="giua">' + TL.pad(k + 1) + '</td><td class="ten">' + h(x.nv.hoTen) + (ctx.pb || dv ? '' : '<div class="mo nho">' + h(TL.tenPhongBan(db, x.dv.phongBan)) + '</div>') + '</td>' +
          '<td class="so mo">' + so(s.c) + '</td><td class="so mo">' + so(s.d) + '</td>' +
          o('e', x, s.eTay ? so(s.e) : '', 'so' + (s.eTay ? ' sl-tay' : ''), s.eTay ? '' : (s.e ? App.tien(s.e) : '0')) +
          o('f', x, so(s.f)) + o('g', x, so(s.g)) +
          '<td class="so' + (s.h < 0 ? ' sl-am' : '') + '"' + (s.h < 0 ? ' title="Số đã ghi lớn hơn số phải ghi"' : '') + '>' + (s.h == null ? '' : App.tien(s.h)) + '</td>' +
          '<td class="so"><b>' + App.tien(s.i) + '</b></td>' + o('gc', x, s.gc, 'chu') +
          (xemTien ? '<td class="so khong-in">' + (tien ? App.tien(tien) : '') + '</td>' : '') + '</tr>';
      }).join('') : '<tr><td colspan="' + (xemTien ? 11 : 10) + '" class="trong">Không có nhân viên làm sản phẩm “' + h(sp.ten) + '” trong kỳ' + (ctx.pb ? ' ở đơn vị này' : '') +
        '. Bấm <b>Hiện mọi nhân viên</b> để nhập cho người khác, hoặc chọn <b>Sản phẩm chính</b> trong hồ sơ nhân viên.</td></tr>') +
      '</tbody><tfoot><tr class="tong"><td></td><td><b>Tổng cộng</b></td>' + ['c', 'd', 'e', 'f', 'g', 'h', 'i'].map(function (k) { return '<td class="so"><b>' + App.tien(t[k]) + '</b></td>'; }).join('') +
      '<td></td>' + (xemTien ? '<td class="so khong-in"><b>' + App.tien(t.tien) + '</b></td>' : '') + '</tr></tfoot></table></div>' +
      // chữ ký như mẫu
      '<div class="chi-in"><div style="display:grid;grid-template-columns:1fr 1fr;text-align:center;margin-top:14px"><div></div><div><i>' + h((ct.diaDanh ? ct.diaDanh + ', ' : '') + 'ngày ..... tháng ..... năm ' + new Date().getFullYear()) + '</i></div>' +
      '<div><b>' + h((dv || 'Bộ phận').toUpperCase()) + '</b><br><i style="font-size:12px">(Ký, ghi rõ họ tên)</i></div><div><b>LẬP BIỂU</b><br><i style="font-size:12px">(Ký, ghi rõ họ tên)</i></div></div></div>';

    ctx.gan(noi);
    var mk = App.$('#cc-mokhoa', noi); if (mk) mk.onclick = function () { App.moKhoa(); };
    var spSel = App.$('#sl-sp', noi); if (spSel) spSel.onchange = function () { S.ma = this.value; App.veLai(); };
    App.$('#sl-tatca', noi).onchange = function () { S.tatCa = this.checked; App.veLai(); };
    App.$('#sl-xuat', noi).onclick = function () { xuatExcel(ctx); };
    App.$('#sl-in', noi).onclick = function () { App.inTrang(); };
    if (!sua) return;
    App.$('#sl-chep', noi).onclick = function () {
      var dem = 0; rows.forEach(function (x) { if (x.s.f == null && x.s.c != null) { ghi(x.nv.id, sp.ma, 'f', x.s.c); dem++; } });
      xong(dem ? 'Đã điền số phải ghi kỳ trước cho ' + dem + ' người.' : 'Không có dòng nào cần điền (đã có số, hoặc kỳ trước chưa nhập).');
    };
    App.$('#sl-du', noi).onclick = function () {
      var dem = 0; rows.forEach(function (x) { if (x.s.f != null && x.s.g == null) { ghi(x.nv.id, sp.ma, 'g', x.s.f); dem++; } });
      xong(dem ? 'Đã ghi xong (đã ghi = phải ghi) cho ' + dem + ' người.' : 'Không có dòng nào có số phải ghi mà chưa nhập số đã ghi.');
    };
    App.$('#sl-nhap', noi).onchange = function () { var f = this.files[0]; this.value = ''; if (f) nhapExcel(f, sp); };
    var bang = App.$('#sl-bang', noi);
    bang.addEventListener('change', function (e) {
      var i = e.target; if (!i.dataset || !i.dataset.k) return;
      var tr = i.closest('tr[data-nv]'), v = docO(i.dataset.k, i.value);
      if (v === false) { App.bao('Số không hợp lệ: ' + i.value, 'loi'); return; }
      ghi(tr.dataset.nv, sp.ma, i.dataset.k, v);
      App.luu();
      // vẽ lại sau khi con trỏ đã sang ô kế tiếp (Tab / Enter / bấm chuột), rồi đặt lại con trỏ vào đúng ô đó
      setTimeout(function () {
        var ae = document.activeElement, tr2 = ae && ae.closest ? ae.closest('#sl-bang tr[data-nv]') : null;
        var giu = tr2 && ae.dataset.k ? { nv: tr2.dataset.nv, k: ae.dataset.k } : null;
        App.veLai();
        if (giu) { var moi = App.$('#sl-bang tr[data-nv="' + giu.nv + '"] input[data-k="' + giu.k + '"]'); if (moi) { moi.focus(); moi.select(); } }
      }, 0);
    });
    bang.addEventListener('keydown', function (e) {
      var i = e.target; if (!i.dataset || !i.dataset.k) return;
      var buoc = e.key === 'Enter' || e.key === 'ArrowDown' ? 1 : e.key === 'ArrowUp' ? -1 : 0;
      if (!buoc) return;
      e.preventDefault();
      var ds = App.$$('#sl-bang input[data-k="' + i.dataset.k + '"]'), k = ds.indexOf(i), toi = ds[k + buoc];
      if (toi) { toi.focus(); toi.select(); } else i.blur();
    });
    bang.addEventListener('paste', function (e) {
      var i = e.target; if (!i.dataset || !i.dataset.k) return;
      var txt = (e.clipboardData || window.clipboardData).getData('text') || '';
      var dong = txt.replace(/\r/g, '').replace(/\n$/, '').split('\n');
      if (dong.length < 2) return;
      e.preventDefault();
      var ds = App.$$('#sl-bang input[data-k="' + i.dataset.k + '"]'), k0 = ds.indexOf(i), dem = 0, sai = 0;
      dong.forEach(function (l, j) {
        var inp = ds[k0 + j]; if (!inp) return;
        var v = docO(i.dataset.k, l.split('\t')[0]); if (v === false) { sai++; return; }
        ghi(inp.closest('tr[data-nv]').dataset.nv, sp.ma, i.dataset.k, v); dem++;
      });
      xong('Đã dán ' + dem + ' ô' + (sai ? ', bỏ qua ' + sai + ' ô không phải số' : '') + '.');
    });
  }
  function xong(tb) { App.luu(); App.veLai(); if (tb) App.bao(tb); }
  /** Giá trị ô: số (≥ 0) hoặc null khi xoá trống; false nếu không hợp lệ */
  function docO(k, raw) {
    var s = String(raw == null ? '' : raw).trim();
    if (k === 'gc') return s ? s.slice(0, 120) : null;
    if (!s) return null;
    var v = App.docSo(s);
    return isFinite(v) && v >= 0 && v <= 10000000 && /\d/.test(s) ? Math.round(v) : false;
  }
  function ghi(nvId, ma, k, v) {
    var T = TL.thang(App.db, App.ky.y, App.ky.m, true);
    T.sp = T.sp || {};
    var o = T.sp[nvId] || (T.sp[nvId] = {});
    if (v == null) delete o[ma + '.' + k]; else o[ma + '.' + k] = v;
    if (!Object.keys(o).length) delete T.sp[nvId];
  }

  /* ================= Nhập từ Excel (bảng tổng hợp theo mẫu) ================= */
  function nhapExcel(file, sp) {
    App.XL.docFile(file).then(function (sheets) {
      var m = App.ky.m, sh = sheets.filter(function (s) { return new RegExp('^(thang|t)\\s*0?' + m + '$').test(cn(s.ten)); })[0] || sheets[0];
      var dong = sh.dong || [], hTen = -1, cot = {};
      for (var r = 0; r < Math.min(dong.length, 30) && hTen < 0; r++) {
        (dong[r] || []).forEach(function (v, c) { if (/^(ho va ten|ho ten|ten nhan vien)$/.test(cn(v))) { hTen = r; cot.ten = c; } });
      }
      if (hTen < 0) throw new Error('Không tìm thấy cột “Họ và tên” trong sheet ' + sh.ten + '.');
      // ghép tiêu đề 3 dòng (nhóm + tên cột) của từng cột
      var tieuDe = function (c) { var s = ''; for (var r2 = hTen; r2 <= hTen + 2 && r2 < dong.length; r2++) s += ' ' + cn((dong[r2] || [])[c]); return s; };
      var phaiGhi = [], conLai = [];
      for (var c = 0; c < 40; c++) {
        var t = tieuDe(c);
        if (/ma (nv|nhan vien)/.test(t)) cot.ma = c;
        if (/phai ghi/.test(t)) phaiGhi.push(c);
        if (/con lai/.test(t)) conLai.push(c);
        if (/da ghi duoc|da ghi/.test(t) && !/phai ghi/.test(t)) cot.g = c;
        if (/ghi chu/.test(t)) cot.gc = c;
      }
      cot.f = phaiGhi.length > 1 ? phaiGhi[1] : phaiGhi[0];
      if (conLai.length > 1) cot.e = conLai[0];
      if (cot.f == null && cot.g == null) throw new Error('Không thấy cột “phải ghi” / “đã ghi được” trong sheet ' + sh.ten + '.');
      var db = App.db, y = App.ky.y, ds = TL.dsNhanVienKy(db, y, m), dvc = App.dvChamCong();
      var theoTen = {}, theoMa = {};
      ds.forEach(function (nv) {
        if (dvc && dvc.indexOf(TL.donViTheoKy(db, nv, y, m).phongBan) < 0) return;
        (theoTen[cn(nv.hoTen)] = theoTen[cn(nv.hoTen)] || []).push(nv); theoMa[cn(nv.ma)] = nv;
      });
      var dem = 0, khong = [], trung = [];
      for (var r3 = hTen + 1; r3 < dong.length; r3++) {
        var d = dong[r3] || [], ten = String(d[cot.ten] == null ? '' : d[cot.ten]).trim();
        if (/^tong/.test(cn(ten)) || /^tong/.test(cn(d[0]))) break;   // dòng "Tổng cộng": hết danh sách
        if (!ten || /^\(?\d+\)?$/.test(ten)) continue;
        var nv = cot.ma != null && theoMa[cn(d[cot.ma])] || null;
        if (!nv) { var c2 = theoTen[cn(ten)] || []; if (c2.length > 1) { trung.push(ten); continue; } nv = c2[0]; }
        if (!nv) { khong.push(ten); continue; }
        var so2 = function (k) { if (cot[k] == null) return undefined; var v = d[cot[k]]; return v === '' || v == null ? null : docO(k, v); };
        var f = so2('f'), g = so2('g'), e = so2('e'), gc = cot.gc != null ? docO('gc', d[cot.gc]) : undefined;
        if (f !== undefined && f !== false) ghi(nv.id, sp.ma, 'f', f);
        if (g !== undefined && g !== false) ghi(nv.id, sp.ma, 'g', g);
        if (gc !== undefined) ghi(nv.id, sp.ma, 'gc', gc);
        if (e !== undefined && e !== false) {
          // còn lại kỳ trước: trùng số tự chuyển từ kỳ trước thì không cần nhập tay
          ghi(nv.id, sp.ma, 'e', null);
          var tuDong = TL.sanLuongSP(db, y, m, nv.id, sp.ma);
          if ((e || 0) !== tuDong.e) ghi(nv.id, sp.ma, 'e', e);
        }
        dem++;
      }
      App.luu(); App.veLai();
      App.bao('Đã nhập số lượng sản phẩm của ' + dem + ' người từ sheet “' + sh.ten + '”.' + (khong.length ? ' Không tìm thấy trong kỳ: ' + khong.join(', ') + '.' : '') +
        (trung.length ? ' Trùng tên (cần cột Mã NV): ' + trung.join(', ') + '.' : ''), khong.length || trung.length ? 'loi' : 'tot');
    }).catch(function (e) { App.bao(e.message, 'loi'); });
  }

  /* ================= Xuất Excel đúng bố cục mẫu ================= */
  function xuatExcel(ctx) {
    var db = App.db, y = App.ky.y, m = App.ky.m, sp = spChon(db), dg = TL.donGiaSPKy(db, sp, TL.khoaKy(y, m));
    var rows = dsDong(db, y, m, sp, ctx);
    if (!rows.length) { App.bao('Không có dòng để xuất.', 'loi'); return; }
    var nhom = {};
    if (ctx.pb) nhom[ctx.pb] = rows; else rows.forEach(function (x) { (nhom[x.dv.phongBan] = nhom[x.dv.phongBan] || []).push(x); });
    var shs = Object.keys(nhom).map(function (pb) { return sheet(db, y, m, sp, dg, nhom[pb], TL.tenPhongBan(db, pb) || ''); });
    App.xuatExcel(App.tenFile('San_luong_' + sp.ma + '_T' + TL.pad(m) + '_' + y), shs);
  }
  function sheet(db, y, m, sp, dg, rows, tenDV) {
    var k = App.KIEU, n = nhanCot(sp), kh = soKy(y, m), ngay = TL.ngayKy(db, y, m), d0 = ngay[0].iso, d1 = ngay[ngay.length - 1].iso, ct = db.congTy;
    var oo = function (v, s) { return { v: v, s: s }; }, dong = [], gop = [], cao = {};
    var th = { b: true, vien: true, ngang: 'center', doc: 'center', xuong: true }, ten = String(ct.ten || '').toUpperCase();
    var mm = /^(CÔNG TY (TNHH MTV|TNHH|CỔ PHẦN|CP))\s+(.+)$/.exec(ten);
    var r1 = [], r2 = [];
    r1[0] = oo(mm ? mm[1] : ten, { b: true, ngang: 'center' }); r1[4] = oo('CỘNG HOÀ XÃ HỘI CHỦ NGHĨA VIỆT NAM', { b: true, ngang: 'center' });
    r2[0] = oo(mm ? mm[3] : '', { b: true, ngang: 'center' }); r2[4] = oo('Độc lập - Tự do - Hạnh phúc', { b: true, ngang: 'center' });
    dong.push(r1, r2);
    dong.push([oo(tenDV ? tenDV.toUpperCase() : '', { b: true, ngang: 'center' })]);
    gop.push('A1:C1', 'A2:C2', 'A3:C3', 'E1:J1', 'E2:J2');
    dong.push([]);
    dong.push([oo(n.tieuDe, { b: true, sz: 14, ngang: 'center' })]); gop.push('A5:J5'); cao[4] = 22;
    dong.push([oo(laTLK(sp) ? 'HOÁ ĐƠN KỲ ' + kh.k1.split('/')[0] + ' VÀ KỲ ' + kh.k2 : 'THÁNG ' + m + '/' + y, { b: true, ngang: 'center' })]); gop.push('A6:J6');
    dong.push([oo('(Kỳ công từ ngày ' + TL.hienNgay(d0) + ' đến ngày ' + TL.hienNgay(d1) + ')', { i: true, ngang: 'center' })]); gop.push('A7:J7');
    dong.push([]);
    // tiêu đề bảng: dòng 9 – 12 như mẫu
    var g1 = n.t + ' kỳ ' + kh.k1 + '\n(còn lại, ghi tiếp từ ' + dm(d0) + ')', g2 = n.t + ' kỳ ' + kh.k2 + '\n(ghi đến ' + dm(d1) + ')';
    dong.push([oo('STT', th), oo('Họ và tên', th), oo(g1, th), oo('', th), oo('', th), oo(g2, th), oo('', th), oo('', th), oo(n.i, th), oo('Ghi chú', th)]);
    dong.push([oo('', th), oo('', th), oo(n.c, th), oo(n.d, th), oo(n.e, th), oo(n.f, th), oo(n.g, th), oo(n.h, th), oo('', th), oo('', th)]);
    dong.push([oo('', th), oo('', th), oo('', th), oo('', th), oo('', th), oo('', th), oo('', th), oo('', th), oo('', th), oo('', th)]);
    var thSo = Object.assign({}, th, { b: false, i: true });
    dong.push([oo('', th), oo('', th), oo('(1)', thSo), oo('(2)', thSo), oo('(3)=(1)-(2)', thSo), oo('(4)', thSo), oo('(5)', thSo), oo('(6)=(4)-(5)', thSo), oo('(7)=(3)+(5)', thSo), oo('', th)]);
    gop.push('A9:A12', 'B9:B12', 'C9:E9', 'F9:H9', 'I9:I11', 'J9:J12', 'C10:C11', 'D10:D11', 'E10:E11', 'F10:F11', 'G10:G11', 'H10:H11');
    cao[8] = 36; cao[9] = 22; cao[10] = 22;
    var sSo = k.so, sGiua = k.giua, sChu = k.chu;
    rows.forEach(function (x, i) {
      var s = x.s;
      dong.push([oo(TL.pad(i + 1), sGiua), oo(x.nv.hoTen, sChu), oo(s.c == null ? '' : s.c, sSo), oo(s.d == null ? '' : s.d, sSo), oo(s.e, sSo), oo(s.f == null ? '' : s.f, sSo),
        oo(s.g == null ? '' : s.g, sSo), oo(s.h == null ? '' : s.h, sSo), oo(s.i, sSo), oo(s.gc || '', sChu)]);
    });
    var t = tong(rows, db, sp, dg), rt = dong.length;
    dong.push([oo('Tổng cộng', k.tong), oo('', k.tong)].concat(['c', 'd', 'e', 'f', 'g', 'h', 'i'].map(function (q) { return oo(t[q], k.tongSo); })).concat([oo('', k.tong)]));
    gop.push('A' + (rt + 1) + ':B' + (rt + 1));
    dong.push([]);
    var rn = []; rn[6] = oo((ct.diaDanh ? ct.diaDanh + ', ' : '') + 'ngày ..... tháng ..... năm ' + new Date().getFullYear(), { i: true, ngang: 'center' });
    dong.push(rn); gop.push('G' + dong.length + ':J' + dong.length);
    var rk = []; rk[1] = oo((tenDV || 'Bộ phận').toUpperCase(), k.kyTen); rk[6] = oo('LẬP BIỂU', k.kyTen); dong.push(rk);
    gop.push('B' + dong.length + ':E' + dong.length, 'G' + dong.length + ':J' + dong.length);
    var rg = []; rg[1] = oo('(Ký, ghi rõ họ tên)', k.kyGhi); rg[6] = oo('(Ký, ghi rõ họ tên)', k.kyGhi); dong.push(rg);
    gop.push('B' + dong.length + ':E' + dong.length, 'G' + dong.length + ':J' + dong.length);
    return { ten: (tenDV || 'San luong').slice(0, 28), dong: dong, gop: gop, cao: cao, cot: [7.7, 31.7, 13.8, 12.1, 16.8, 11.4, 11, 12.3, 13, 25], ngang: true, co: { r: 12, c: 2 } };
  }

  App.SanLuong = { coThe: coThe, ve: ve, laTLK: laTLK };
})();
