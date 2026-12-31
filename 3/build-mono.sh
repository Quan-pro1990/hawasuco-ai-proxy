#!/bin/sh
# Bien dich thu tren Linux bang Mono (chi de kiem tra ma; ban phat hanh dung build.bat tren Windows).
cd "$(dirname "$0")"
C=../2/src
# Dùng thư viện tham chiếu .NET Framework 4.8 để exe chạy được trên Windows (không dùng hàm riêng của Mono)
A=/usr/lib/mono/4.8-api
mcs -langversion:5 -target:winexe -optimize+ -codepage:utf8 -nostdlib -noconfig -lib:$A -lib:$A/Facades -r:$A/mscorlib.dll -win32icon:src/app.ico -out:${1:-BaoCaoSXKD.exe} \
  -resource:src/logo.png,BaoCaoSXKD.logo.png -resource:src/app.ico,BaoCaoSXKD.app.ico -resource:src/vadulieu-2026-12.txt,BaoCaoSXKD.vadulieu-2026-12.txt -resource:src/thatthoat-dma-mau.xml,BaoCaoSXKD.thatthoat-dma-mau.xml -resource:src/so-phat-ra-mau.xml,BaoCaoSXKD.so-phat-ra-mau.xml \
  -r:System.dll -r:System.Core.dll -r:System.Data.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll \
  -r:System.Xml.dll -r:System.Xml.Linq.dll \
  -r:System.IO.Compression.dll -r:System.IO.Compression.FileSystem.dll \
  src/*.cs $C/Model.cs $C/BoTinh.cs $C/KhoDuLieu.cs $C/Cap1.cs $C/VungDma.cs $C/So.cs $C/CongThucText.cs $C/NhapExcel.cs $C/XlsxReader.cs $C/XlsxBuilder.cs
