#!/bin/bash
# Tạo TaiNhanh-Setup.exe trên Linux (cần: mono-mcs, nsis, unzip, curl, binutils-mingw-w64-i686).
set -euo pipefail
cd "$(dirname "$0")"
rm -rf dung && mkdir -p dung/TienIch
(cd src && i686-w64-mingw32-windres --no-preprocess -O res app.rc ../dung/app.res 2>/dev/null || i686-w64-mingw32-windres --preprocessor=cat -O res app.rc ../dung/app.res)
# Phải tham chiếu thư viện .NET Framework thật: thư viện của Mono đặt vài lớp (vd Queue) ở chỗ khác,
# biên dịch theo nó thì chạy trên Linux được nhưng lỗi trên Windows.
REF="${XDG_CACHE_HOME:-$HOME/.cache}/tainhanh-net46"
if [ ! -f "$REF/xong" ]; then
  mkdir -p "$REF"
  curl -fsSL -o "$REF/ref.zip" https://api.nuget.org/v3-flatcontainer/microsoft.netframework.referenceassemblies.net46/1.0.3/microsoft.netframework.referenceassemblies.net46.1.0.3.nupkg
  echo "dcbb79bb3868dbfbb64c643116faa63d888ee9eccba0c4e965e9992ed7c4e35d  $REF/ref.zip" | sha256sum -c --quiet
  unzip -qo "$REF/ref.zip" 'build/.NETFramework/v4.6/*.dll' -d "$REF" && touch "$REF/xong"
fi
N="$REF/build/.NETFramework/v4.6"
mcs -langversion:5 -nostdlib -noconfig -target:winexe -optimize+ -out:dung/TaiNhanh.exe -win32res:dung/app.res \
  -resource:src/app.ico,TaiNhanh.app.ico $(for r in mscorlib System System.Core System.Drawing System.Windows.Forms System.Web.Extensions System.Security; do echo "-r:$N/$r.dll"; done) src/*.cs
for t in chrome firefox; do
  mkdir dung/TienIch/$t
  cp tienich/chung/* tienich/$t/manifest.json dung/TienIch/$t/
  for f in dung/TienIch/$t/*; do echo "Delete \"\$INSTDIR\\TienIch\\$t\\$(basename "$f")\""; done >> dung/go-tienich.nsh
done
makensis -V2 -INPUTCHARSET UTF8 -DNGUON="$PWD/dung" -DDICH="$PWD/TaiNhanh-Setup.exe" caidat/caidat.nsi
# Gói nộp Chrome Web Store / Edge Add-ons: cửa hàng tự cấp mã nên phải bỏ "key".
python3 - <<'P'
import json, zipfile, os
d = 'dung/TienIch/chrome'
with zipfile.ZipFile('dung/tienich-cuahang.zip', 'w', zipfile.ZIP_DEFLATED) as z:
    for f in sorted(os.listdir(d)):
        if f == 'manifest.json':
            m = json.load(open(d + '/' + f, encoding='utf-8')); m.pop('key')
            z.writestr(f, json.dumps(m, ensure_ascii=False, indent=2))
        else: z.write(d + '/' + f, f)
P
ls -l TaiNhanh-Setup.exe dung/tienich-cuahang.zip
