#!/bin/bash
# Tạo TaiNhanh-Setup.exe trên Linux (cần: mono-mcs, nsis, binutils-mingw-w64-i686).
set -euo pipefail
cd "$(dirname "$0")"
rm -rf dung && mkdir -p dung/TienIch
(cd src && i686-w64-mingw32-windres --no-preprocess -O res app.rc ../dung/app.res 2>/dev/null || i686-w64-mingw32-windres --preprocessor=cat -O res app.rc ../dung/app.res)
mcs -langversion:5 -target:winexe -optimize+ -out:dung/TaiNhanh.exe -win32res:dung/app.res \
  -resource:src/app.ico,TaiNhanh.app.ico -r:System.Core,System.Drawing,System.Windows.Forms,System.Web.Extensions,System.Security src/*.cs
for t in chrome firefox; do
  mkdir dung/TienIch/$t
  cp tienich/chung/* tienich/$t/manifest.json dung/TienIch/$t/
  for f in dung/TienIch/$t/*; do echo "Delete \"\$INSTDIR\\TienIch\\$t\\$(basename "$f")\""; done >> dung/go-tienich.nsh
done
makensis -V2 -INPUTCHARSET UTF8 -DNGUON="$PWD/dung" -DDICH="$PWD/TaiNhanh-Setup.exe" caidat/caidat.nsi
ls -l TaiNhanh-Setup.exe
