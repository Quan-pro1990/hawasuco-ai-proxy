package vn.hawasuco.camera;

import android.content.ContentResolver;
import android.content.ContentValues;
import android.content.Context;
import android.graphics.Bitmap;
import android.media.MediaCodecInfo;
import android.media.MediaCodecList;
import android.media.MediaMetadataRetriever;
import android.media.MediaRecorder;
import android.media.ThumbnailUtils;
import android.net.Uri;
import android.os.Build;
import android.os.Environment;
import android.os.Handler;
import android.os.Looper;
import android.os.ParcelFileDescriptor;
import android.provider.MediaStore;
import android.view.Surface;

import java.io.File;
import java.text.SimpleDateFormat;
import java.util.Date;
import java.util.Locale;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

/**
 * Quay video MP4 (H.264 + AAC) có watermark: MediaRecorder nhận hình từ VideoRenderer qua Surface.
 * Lưu vào Thư viện ảnh, thư mục DCIM/HAWASUCO. Các thao tác chạy trên một luồng riêng; kết quả báo về luồng chính.
 */
final class VideoRecorder {
    interface Callback {
        void onStarted();

        /** uri == null: lỗi (error là lời báo). */
        void onFinished(Uri uri, Bitmap thumb, String error);
    }

    private final Context ctx;
    private final VideoRenderer renderer;
    private final ExecutorService exec = Executors.newSingleThreadExecutor();
    private final Handler main = new Handler(Looper.getMainLooper());

    private MediaRecorder recorder;
    private ParcelFileDescriptor pfd;
    private Uri uri;
    private File legacyFile;
    private String name;
    private volatile long startTime;
    private volatile boolean active;

    VideoRecorder(Context ctx, VideoRenderer renderer) {
        this.ctx = ctx.getApplicationContext();
        this.renderer = renderer;
    }

    boolean isActive() {
        return active;
    }

    /**
     * rotation: độ xoay theo chiều kim đồng hồ theo cách cầm máy lúc bắt đầu (0 = dọc, 90/270 = ngang).
     * stamp: watermark ban đầu (có tọa độ để ghi vào tệp MP4).
     */
    void start(final int rotation, final boolean front, final boolean audio, final StampData stamp,
               final Prefs prefs, final Callback cb) {
        active = true;
        exec.execute(new Runnable() {
            @Override
            public void run() {
                String err = null;
                try {
                    begin(rotation, front, audio, stamp, prefs);
                } catch (Exception e) {
                    err = e.getMessage() != null ? e.getMessage() : e.toString();
                    renderer.stopRecording();
                    cleanup(true);
                }
                final String error = err;
                main.post(new Runnable() {
                    @Override
                    public void run() {
                        if (error == null) {
                            cb.onStarted();
                        } else {
                            active = false;
                            cb.onFinished(null, null, "Không quay được video: " + error);
                        }
                    }
                });
            }
        });
    }

    void stop(final Callback cb) {
        exec.execute(new Runnable() {
            @Override
            public void run() {
                if (recorder == null) return;
                renderer.stopRecording();
                boolean ok;
                try {
                    recorder.stop();
                    ok = true;
                } catch (RuntimeException e) {
                    ok = false; // quay quá ngắn, chưa có khung hình nào
                }
                Uri result = null;
                Bitmap thumb = null;
                String err = null;
                if (ok) {
                    try {
                        result = finish();
                        thumb = thumbnail(result);
                    } catch (Exception e) {
                        err = "Lỗi lưu video: " + e.getMessage();
                    }
                } else {
                    err = "Video quá ngắn, chưa lưu";
                }
                cleanup(!ok || result == null);
                final Uri u = result;
                final Bitmap t = thumb;
                final String e = err;
                main.post(new Runnable() {
                    @Override
                    public void run() {
                        active = false;
                        cb.onFinished(u, t, e);
                    }
                });
            }
        });
    }

    long elapsedMs() {
        return startTime == 0 ? 0 : System.currentTimeMillis() - startTime;
    }

    private void begin(int rotation, boolean front, boolean audio, StampData stamp, Prefs prefs) throws Exception {
        boolean landscape = rotation == 90 || rotation == 270;
        int[] size = pickSize(landscape);
        int w = size[0], h = size[1];
        name = "HAWASUCO_" + new SimpleDateFormat("yyyyMMdd_HHmmss", Locale.US).format(new Date(stamp.time)) + ".mp4";
        openOutput(stamp.time);
        try {
            configureAndStart(w, h, rotation, front, audio, stamp, prefs);
        } catch (Exception e) {
            if (!audio) throw e;
            // micro không dùng được trên máy này: quay không tiếng
            renderer.stopRecording();
            releaseRecorder();
            configureAndStart(w, h, rotation, front, false, stamp, prefs);
        }
    }

    private void configureAndStart(int w, int h, int rotation, boolean front, boolean audio, StampData stamp,
                                   Prefs prefs) throws Exception {
        recorder = new MediaRecorder();
        if (audio) recorder.setAudioSource(MediaRecorder.AudioSource.CAMCORDER);
        recorder.setVideoSource(MediaRecorder.VideoSource.SURFACE);
        recorder.setOutputFormat(MediaRecorder.OutputFormat.MPEG_4);
        if (pfd != null) recorder.setOutputFile(pfd.getFileDescriptor());
        else recorder.setOutputFile(legacyFile.getAbsolutePath());
        recorder.setVideoEncoder(MediaRecorder.VideoEncoder.H264);
        recorder.setVideoSize(w, h);
        recorder.setVideoFrameRate(30);
        recorder.setVideoEncodingBitRate(Math.max(2000000, Math.min(12000000, (int) (w * h * 30 * 0.2f))));
        if (audio) {
            recorder.setAudioEncoder(MediaRecorder.AudioEncoder.AAC);
            recorder.setAudioEncodingBitRate(128000);
            recorder.setAudioSamplingRate(44100);
            recorder.setAudioChannels(1);
        }
        if (stamp.hasLocation) recorder.setLocation((float) stamp.lat, (float) stamp.lon);
        recorder.prepare();
        Surface input = recorder.getSurface();
        if (!renderer.startRecording(input, w, h, rotation, front, stamp, prefs)) {
            throw new IllegalStateException("không dựng được hình");
        }
        recorder.start();
        startTime = System.currentTimeMillis();
        renderer.setRecording(true);
    }

    /** Tạo mục video trong Thư viện ảnh (Android 10+) hoặc tệp trong DCIM/HAWASUCO (Android 9 trở xuống). */
    private void openOutput(long time) throws Exception {
        if (Build.VERSION.SDK_INT >= 29) {
            ContentValues v = new ContentValues();
            v.put(MediaStore.Video.Media.DISPLAY_NAME, name);
            v.put(MediaStore.Video.Media.MIME_TYPE, "video/mp4");
            v.put(MediaStore.Video.Media.DATE_TAKEN, time);
            v.put("relative_path", Environment.DIRECTORY_DCIM + "/" + PhotoSaver.FOLDER);
            v.put("is_pending", 1);
            uri = ctx.getContentResolver().insert(MediaStore.Video.Media.EXTERNAL_CONTENT_URI, v);
            if (uri == null) throw new IllegalStateException("không ghi được vào Thư viện");
            pfd = ctx.getContentResolver().openFileDescriptor(uri, "rw");
            if (pfd == null) throw new IllegalStateException("không ghi được vào Thư viện");
        } else {
            File dir = new File(Environment.getExternalStoragePublicDirectory(Environment.DIRECTORY_DCIM),
                    PhotoSaver.FOLDER);
            if (!dir.isDirectory() && !dir.mkdirs()) throw new IllegalStateException("không tạo được thư mục " + dir);
            legacyFile = new File(dir, name);
        }
    }

    private Uri finish() throws Exception {
        ContentResolver cr = ctx.getContentResolver();
        if (Build.VERSION.SDK_INT >= 29) {
            if (pfd != null) {
                pfd.close();
                pfd = null;
            }
            ContentValues v = new ContentValues();
            v.put("is_pending", 0);
            cr.update(uri, v, null, null);
            return uri;
        }
        ContentValues v = new ContentValues();
        v.put(MediaStore.Video.Media.DISPLAY_NAME, name);
        v.put(MediaStore.Video.Media.MIME_TYPE, "video/mp4");
        v.put(MediaStore.Video.Media.DATE_TAKEN, startTime);
        v.put(MediaStore.Video.Media.DATA, legacyFile.getAbsolutePath());
        Uri u = cr.insert(MediaStore.Video.Media.EXTERNAL_CONTENT_URI, v);
        if (u == null) throw new IllegalStateException("không ghi được vào Thư viện");
        return u;
    }

    private void releaseRecorder() {
        if (recorder != null) {
            try {
                recorder.reset();
            } catch (RuntimeException ignored) {
            }
            recorder.release();
            recorder = null;
        }
    }

    /** Giải phóng bộ ghi; discard = xoá tệp / mục chưa xong. */
    private void cleanup(boolean discard) {
        releaseRecorder();
        if (pfd != null) {
            try {
                pfd.close();
            } catch (Exception ignored) {
            }
            pfd = null;
        }
        if (discard) {
            if (uri != null) {
                try {
                    ctx.getContentResolver().delete(uri, null, null);
                } catch (Exception ignored) {
                }
            }
            if (legacyFile != null) legacyFile.delete();
        }
        uri = null;
        legacyFile = null;
        startTime = 0;
    }

    private Bitmap thumbnail(Uri u) {
        MediaMetadataRetriever r = new MediaMetadataRetriever();
        try {
            r.setDataSource(ctx, u);
            Bitmap frame = r.getFrameAtTime(0);
            if (frame == null) return null;
            Bitmap t = ThumbnailUtils.extractThumbnail(frame, 200, 200);
            if (t != frame) frame.recycle();
            return t;
        } catch (RuntimeException e) {
            return null;
        } finally {
            try {
                r.release();
            } catch (Exception ignored) {
            }
        }
    }

    /** Khung 3:4 (giống khung ngắm) lớn nhất mà bộ mã hoá H.264 của máy làm được ở 30 hình/giây. */
    static int[] pickSize(boolean landscape) {
        int[][] sizes = {{1080, 1440}, {960, 1280}, {720, 960}, {480, 640}};
        MediaCodecInfo.VideoCapabilities caps = avcCaps();
        for (int[] s : sizes) {
            int w = landscape ? s[1] : s[0], h = landscape ? s[0] : s[1];
            if (caps == null) return new int[]{w, h};
            try {
                if (caps.areSizeAndRateSupported(w, h, 30)) return new int[]{w, h};
            } catch (RuntimeException ignored) {
            }
        }
        return landscape ? new int[]{640, 480} : new int[]{480, 640};
    }

    private static MediaCodecInfo.VideoCapabilities avcCaps() {
        MediaCodecInfo.VideoCapabilities soft = null;
        try {
            for (MediaCodecInfo info : new MediaCodecList(MediaCodecList.REGULAR_CODECS).getCodecInfos()) {
                if (!info.isEncoder()) continue;
                for (String type : info.getSupportedTypes()) {
                    if (!type.equalsIgnoreCase("video/avc")) continue;
                    MediaCodecInfo.VideoCapabilities c = info.getCapabilitiesForType(type).getVideoCapabilities();
                    if (c == null) continue;
                    String n = info.getName().toLowerCase(Locale.ROOT);
                    if (n.startsWith("omx.google.") || n.startsWith("c2.android.")) {
                        if (soft == null) soft = c;
                    } else {
                        return c; // ưu tiên bộ mã hoá phần cứng (MediaRecorder dùng nó)
                    }
                }
            }
        } catch (RuntimeException ignored) {
        }
        return soft;
    }
}
