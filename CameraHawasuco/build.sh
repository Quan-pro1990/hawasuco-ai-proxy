#!/usr/bin/env bash
# Build tệp cài Android HawasucoCamera-<phiên bản>.apk, không cần Android Studio / Gradle.
# Cần (Ubuntu/Debian): sudo apt install openjdk-17-jdk android-sdk-platform-23 aapt dalvik-exchange zipalign apksigner
#
#   ./build.sh           build và ký -> HawasucoCamera-<versionName>.apk (versionName trong AndroidManifest.xml)
#   ./build.sh --check   chỉ biên dịch để kiểm tra lỗi, không ký, không tạo tệp APK
#
# Mỗi lần sửa phải tăng android:versionCode và android:versionName: script không ghi đè tệp APK
# của phiên bản đã có, nên các bản cũ luôn được giữ lại.
#
# Khoá ký ứng dụng: ky-ung-dung.jks (KHÔNG đưa lên GitHub). Bản cập nhật phải ký cùng khoá này
# thì điện thoại mới cài đè lên bản cũ được; mất khoá thì phải gỡ app cũ rồi cài lại.
# Thiếu khoá thì script dừng; chỉ tạo khoá mới khi chạy NEW_KEY=1 ./build.sh.
# Mật khẩu khoá lấy từ biến môi trường KEYSTORE_PASS (mặc định: hawasuco).
set -euo pipefail
cd "$(dirname "$0")"

SDK=${ANDROID_SDK:-/usr/lib/android-sdk}
PLATFORM=$SDK/platforms/android-23/android.jar
KEYSTORE=${KEYSTORE:-ky-ung-dung.jks}
PASS=${KEYSTORE_PASS:-hawasuco}
OUT=build
VERSION=$(sed -n 's/.*android:versionName="\([^"]*\)".*/\1/p' AndroidManifest.xml | head -1)
APK=HawasucoCamera-$VERSION.apk
CHECK=0
[ "${1:-}" = "--check" ] && CHECK=1

if [ "$CHECK" = 0 ] && [ -f "$APK" ]; then
    echo "Đã có $APK. Tăng android:versionCode / android:versionName trong AndroidManifest.xml rồi build lại." >&2
    exit 1
fi

rm -rf "$OUT"
mkdir -p "$OUT/gen" "$OUT/classes"

echo "[1/5] Đóng gói tài nguyên (phiên bản $VERSION)"
aapt package -f -m -J "$OUT/gen" -M AndroidManifest.xml -S res -I "$PLATFORM" -F "$OUT/res.apk"

echo "[2/5] Biên dịch Java"
javac -nowarn -Xlint:-options -encoding UTF-8 -source 8 -target 8 -bootclasspath "$PLATFORM" \
    -d "$OUT/classes" $(find src "$OUT/gen" -name '*.java')

echo "[3/5] Chuyển sang dex"
dalvik-exchange --dex --min-sdk-version=23 --output="$OUT/classes.dex" "$OUT/classes"

echo "[4/5] Ghép APK"
cp "$OUT/res.apk" "$OUT/unsigned.apk"
(cd "$OUT" && aapt add -k unsigned.apk classes.dex >/dev/null)
zipalign -f -p 4 "$OUT/unsigned.apk" "$OUT/aligned.apk"

if [ "$CHECK" = 1 ]; then
    echo "Biên dịch xong, không có lỗi (chưa ký, không tạo APK)."
    exit 0
fi

echo "[5/5] Ký APK"
if [ ! -f "$KEYSTORE" ]; then
    if [ "${NEW_KEY:-0}" != 1 ]; then
        echo "Không thấy khoá ký $KEYSTORE. Chép khoá cũ vào thư mục này rồi build lại." >&2
        echo "(Ký bằng khoá mới thì điện thoại phải gỡ app cũ mới cài được: chạy NEW_KEY=1 ./build.sh)" >&2
        exit 1
    fi
    echo "  Tạo khoá ký MỚI: $KEYSTORE"
    keytool -genkeypair -keystore "$KEYSTORE" -alias hawasuco -keyalg RSA -keysize 2048 -validity 10000 \
        -storepass "$PASS" -keypass "$PASS" -dname "CN=HAWASUCO Camera, O=HAWASUCO, C=VN"
fi
apksigner sign --ks "$KEYSTORE" --ks-key-alias hawasuco --ks-pass "pass:$PASS" --key-pass "pass:$PASS" \
    --out "$APK" "$OUT/aligned.apk"
apksigner verify "$APK"
rm -f "$APK.idsig"
echo "Xong: $(pwd)/$APK"
