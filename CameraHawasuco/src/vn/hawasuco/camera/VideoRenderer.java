package vn.hawasuco.camera;

import android.graphics.Bitmap;
import android.graphics.Canvas;
import android.graphics.Color;
import android.graphics.SurfaceTexture;
import android.opengl.EGL14;
import android.opengl.EGLConfig;
import android.opengl.EGLContext;
import android.opengl.EGLDisplay;
import android.opengl.EGLSurface;
import android.opengl.GLES11Ext;
import android.opengl.GLES20;
import android.opengl.GLUtils;
import android.opengl.Matrix;
import android.os.Handler;
import android.os.HandlerThread;
import android.view.Surface;

import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.nio.FloatBuffer;
import java.util.concurrent.CountDownLatch;
import java.util.concurrent.TimeUnit;

/**
 * Dựng hình cho quay video bằng OpenGL ES 2: nhận khung hình camera (SurfaceTexture), xoay đúng chiều,
 * phủ lớp watermark rồi vẽ vào Surface của MediaRecorder. Khi không quay vẫn nhận và bỏ khung hình
 * để camera không bị nghẽn. Mọi lệnh GL chạy trên một luồng riêng.
 */
final class VideoRenderer implements CameraController.VideoInput, SurfaceTexture.OnFrameAvailableListener {
    private static final int EGL_RECORDABLE_ANDROID = 0x3142;

    private static final String VS_CAMERA =
            "attribute vec4 aPos;\n"
                    + "attribute vec4 aTex;\n"
                    + "uniform mat4 uPosM;\n"
                    + "uniform mat4 uTexM;\n"
                    + "varying vec2 vTex;\n"
                    + "void main() {\n"
                    + "  gl_Position = uPosM * aPos;\n"
                    + "  vTex = (uTexM * aTex).xy;\n"
                    + "}\n";
    private static final String FS_CAMERA =
            "#extension GL_OES_EGL_image_external : require\n"
                    + "precision mediump float;\n"
                    + "varying vec2 vTex;\n"
                    + "uniform samplerExternalOES sTex;\n"
                    + "void main() {\n"
                    + "  gl_FragColor = texture2D(sTex, vTex);\n"
                    + "}\n";
    private static final String VS_OVERLAY =
            "attribute vec4 aPos;\n"
                    + "attribute vec4 aTex;\n"
                    + "varying vec2 vTex;\n"
                    + "void main() {\n"
                    + "  gl_Position = aPos;\n"
                    + "  vTex = aTex.xy;\n"
                    + "}\n";
    private static final String FS_OVERLAY =
            "precision mediump float;\n"
                    + "varying vec2 vTex;\n"
                    + "uniform sampler2D sTex;\n"
                    + "void main() {\n"
                    + "  gl_FragColor = texture2D(sTex, vTex);\n"
                    + "}\n";

    private static final FloatBuffer QUAD = floats(-1, -1, 1, -1, -1, 1, 1, 1);
    private static final FloatBuffer TEX_CAMERA = floats(0, 0, 1, 0, 0, 1, 1, 1);
    /** Ảnh Bitmap có dòng 0 ở trên cùng, nên lật dọc khi dán lên khung hình. */
    private static final FloatBuffer TEX_OVERLAY = floats(0, 1, 1, 1, 0, 0, 1, 0);

    private final HandlerThread thread;
    private final Handler gl;
    private final Watermark mark;

    private EGLDisplay display = EGL14.EGL_NO_DISPLAY;
    private EGLContext context = EGL14.EGL_NO_CONTEXT;
    private EGLConfig config;
    private EGLSurface idleSurface = EGL14.EGL_NO_SURFACE;
    private EGLSurface encoderSurface = EGL14.EGL_NO_SURFACE;
    private boolean ok;

    private int cameraTex, overlayTex;
    private int camProg, camPos, camTexAttr, camPosM, camTexM;
    private int ovProg, ovPos, ovTexAttr;
    private SurfaceTexture cameraTexture;
    private Surface cameraSurface;
    private final float[] texM = new float[16];
    private final float[] posM = new float[16];

    private int outW, outH;
    private boolean recording;
    private Bitmap overlay;
    private boolean overlayReady;
    private volatile StampData pendingStamp;
    private volatile Prefs pendingPrefs;

    VideoRenderer(Bitmap logo) {
        mark = new Watermark(logo);
        thread = new HandlerThread("video-gl");
        thread.start();
        gl = new Handler(thread.getLooper());
        runAndWait(new Runnable() {
            @Override
            public void run() {
                ok = initGl();
            }
        });
    }

    boolean isOk() {
        return ok;
    }

    // ----- Đầu vào từ camera

    @Override
    public Surface inputSurface(final int w, final int h) {
        if (!ok) return null;
        final Surface[] out = new Surface[1];
        runAndWait(new Runnable() {
            @Override
            public void run() {
                if (cameraTexture == null) {
                    cameraTexture = new SurfaceTexture(cameraTex);
                    cameraTexture.setOnFrameAvailableListener(VideoRenderer.this, gl);
                    cameraSurface = new Surface(cameraTexture);
                }
                cameraTexture.setDefaultBufferSize(w, h);
                out[0] = cameraSurface;
            }
        });
        return out[0];
    }

    @Override
    public void onFrameAvailable(SurfaceTexture st) {
        if (cameraTexture == null) return;
        try {
            cameraTexture.updateTexImage();
        } catch (RuntimeException e) {
            return;
        }
        if (!recording || encoderSurface == EGL14.EGL_NO_SURFACE) return;
        cameraTexture.getTransformMatrix(texM);
        drawFrame();
    }

    // ----- Quay

    /**
     * Bắt đầu vẽ vào Surface của bộ ghi. rotation: số độ xoay theo chiều kim đồng hồ để hình đứng thẳng
     * (theo cách cầm máy); front: camera trước (bỏ hiệu ứng gương).
     */
    boolean startRecording(final Surface target, final int w, final int h, final int rotation,
                           final boolean front, final StampData stamp, final Prefs prefs) {
        if (!ok) return false;
        final boolean[] res = new boolean[1];
        runAndWait(new Runnable() {
            @Override
            public void run() {
                encoderSurface = EGL14.eglCreateWindowSurface(display, config, target,
                        new int[]{EGL14.EGL_NONE}, 0);
                if (encoderSurface == null || encoderSurface == EGL14.EGL_NO_SURFACE) {
                    encoderSurface = EGL14.EGL_NO_SURFACE;
                    return;
                }
                outW = w;
                outH = h;
                Matrix.setIdentityM(posM, 0);
                Matrix.rotateM(posM, 0, -rotation, 0, 0, 1);
                if (front) Matrix.scaleM(posM, 0, -1, 1, 1);
                if (overlay == null || overlay.getWidth() != w || overlay.getHeight() != h) {
                    if (overlay != null) overlay.recycle();
                    overlay = Bitmap.createBitmap(w, h, Bitmap.Config.ARGB_8888);
                }
                overlayReady = false;
                pendingStamp = stamp;
                pendingPrefs = prefs;
                makeCurrent(encoderSurface);
                res[0] = true;
            }
        });
        return res[0];
    }

    /** Cho phép vẽ khung hình (gọi sau MediaRecorder.start()). */
    void setRecording(final boolean on) {
        gl.post(new Runnable() {
            @Override
            public void run() {
                recording = on && encoderSurface != EGL14.EGL_NO_SURFACE;
            }
        });
    }

    /** Cập nhật watermark (giờ, vị trí...) cho các khung hình tiếp theo. */
    void updateStamp(StampData stamp, Prefs prefs) {
        pendingPrefs = prefs;
        pendingStamp = stamp;
    }

    /** Ngừng vẽ và bỏ Surface của bộ ghi; chờ xong mới trả về (rồi mới dừng MediaRecorder). */
    void stopRecording() {
        runAndWait(new Runnable() {
            @Override
            public void run() {
                recording = false;
                if (encoderSurface != EGL14.EGL_NO_SURFACE) {
                    makeCurrent(idleSurface);
                    EGL14.eglDestroySurface(display, encoderSurface);
                    encoderSurface = EGL14.EGL_NO_SURFACE;
                }
            }
        });
    }

    void release() {
        gl.post(new Runnable() {
            @Override
            public void run() {
                recording = false;
                if (cameraSurface != null) cameraSurface.release();
                if (cameraTexture != null) cameraTexture.release();
                cameraSurface = null;
                cameraTexture = null;
                if (display != EGL14.EGL_NO_DISPLAY) {
                    EGL14.eglMakeCurrent(display, EGL14.EGL_NO_SURFACE, EGL14.EGL_NO_SURFACE, EGL14.EGL_NO_CONTEXT);
                    if (encoderSurface != EGL14.EGL_NO_SURFACE) EGL14.eglDestroySurface(display, encoderSurface);
                    if (idleSurface != EGL14.EGL_NO_SURFACE) EGL14.eglDestroySurface(display, idleSurface);
                    EGL14.eglDestroyContext(display, context);
                    EGL14.eglTerminate(display);
                }
                display = EGL14.EGL_NO_DISPLAY;
                if (overlay != null) overlay.recycle();
                overlay = null;
                thread.quitSafely();
            }
        });
    }

    // ----- Vẽ

    private void drawFrame() {
        StampData stamp = pendingStamp;
        Prefs prefs = pendingPrefs;
        if (stamp != null && prefs != null) {
            pendingStamp = null;
            overlay.eraseColor(Color.TRANSPARENT);
            mark.draw(new Canvas(overlay), outW, outH, stamp, prefs, false);
            GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, overlayTex);
            GLUtils.texImage2D(GLES20.GL_TEXTURE_2D, 0, overlay, 0);
            overlayReady = true;
        }

        GLES20.glViewport(0, 0, outW, outH);
        GLES20.glDisable(GLES20.GL_BLEND);
        GLES20.glUseProgram(camProg);
        GLES20.glActiveTexture(GLES20.GL_TEXTURE0);
        GLES20.glBindTexture(GLES11Ext.GL_TEXTURE_EXTERNAL_OES, cameraTex);
        GLES20.glUniformMatrix4fv(camPosM, 1, false, posM, 0);
        GLES20.glUniformMatrix4fv(camTexM, 1, false, texM, 0);
        bindQuad(camPos, camTexAttr, TEX_CAMERA);
        GLES20.glDrawArrays(GLES20.GL_TRIANGLE_STRIP, 0, 4);

        if (overlayReady) {
            GLES20.glEnable(GLES20.GL_BLEND);
            // Bitmap Android có alpha nhân sẵn
            GLES20.glBlendFunc(GLES20.GL_ONE, GLES20.GL_ONE_MINUS_SRC_ALPHA);
            GLES20.glUseProgram(ovProg);
            GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, overlayTex);
            bindQuad(ovPos, ovTexAttr, TEX_OVERLAY);
            GLES20.glDrawArrays(GLES20.GL_TRIANGLE_STRIP, 0, 4);
        }
        EGL14.eglSwapBuffers(display, encoderSurface);
    }

    private static void bindQuad(int posAttr, int texAttr, FloatBuffer tex) {
        QUAD.position(0);
        GLES20.glVertexAttribPointer(posAttr, 2, GLES20.GL_FLOAT, false, 0, QUAD);
        GLES20.glEnableVertexAttribArray(posAttr);
        tex.position(0);
        GLES20.glVertexAttribPointer(texAttr, 2, GLES20.GL_FLOAT, false, 0, tex);
        GLES20.glEnableVertexAttribArray(texAttr);
    }

    // ----- Khởi tạo EGL / GL

    private boolean initGl() {
        display = EGL14.eglGetDisplay(EGL14.EGL_DEFAULT_DISPLAY);
        if (display == EGL14.EGL_NO_DISPLAY) return false;
        int[] ver = new int[2];
        if (!EGL14.eglInitialize(display, ver, 0, ver, 1)) return false;
        config = chooseConfig(EGL14.EGL_WINDOW_BIT | EGL14.EGL_PBUFFER_BIT);
        if (config == null) config = chooseConfig(EGL14.EGL_WINDOW_BIT);
        if (config == null) return false;
        context = EGL14.eglCreateContext(display, config, EGL14.EGL_NO_CONTEXT,
                new int[]{EGL14.EGL_CONTEXT_CLIENT_VERSION, 2, EGL14.EGL_NONE}, 0);
        if (context == null || context == EGL14.EGL_NO_CONTEXT) return false;
        idleSurface = EGL14.eglCreatePbufferSurface(display, config,
                new int[]{EGL14.EGL_WIDTH, 1, EGL14.EGL_HEIGHT, 1, EGL14.EGL_NONE}, 0);
        if (idleSurface == null || idleSurface == EGL14.EGL_NO_SURFACE) return false;
        if (!makeCurrent(idleSurface)) return false;

        int[] tex = new int[2];
        GLES20.glGenTextures(2, tex, 0);
        cameraTex = tex[0];
        overlayTex = tex[1];
        GLES20.glBindTexture(GLES11Ext.GL_TEXTURE_EXTERNAL_OES, cameraTex);
        setFilters(GLES11Ext.GL_TEXTURE_EXTERNAL_OES);
        GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, overlayTex);
        setFilters(GLES20.GL_TEXTURE_2D);

        camProg = program(VS_CAMERA, FS_CAMERA);
        ovProg = program(VS_OVERLAY, FS_OVERLAY);
        if (camProg == 0 || ovProg == 0) return false;
        camPos = GLES20.glGetAttribLocation(camProg, "aPos");
        camTexAttr = GLES20.glGetAttribLocation(camProg, "aTex");
        camPosM = GLES20.glGetUniformLocation(camProg, "uPosM");
        camTexM = GLES20.glGetUniformLocation(camProg, "uTexM");
        ovPos = GLES20.glGetAttribLocation(ovProg, "aPos");
        ovTexAttr = GLES20.glGetAttribLocation(ovProg, "aTex");
        GLES20.glUseProgram(camProg);
        GLES20.glUniform1i(GLES20.glGetUniformLocation(camProg, "sTex"), 0);
        GLES20.glUseProgram(ovProg);
        GLES20.glUniform1i(GLES20.glGetUniformLocation(ovProg, "sTex"), 0);
        return true;
    }

    private EGLConfig chooseConfig(int surfaceType) {
        int[] attrs = {
                EGL14.EGL_RED_SIZE, 8, EGL14.EGL_GREEN_SIZE, 8, EGL14.EGL_BLUE_SIZE, 8, EGL14.EGL_ALPHA_SIZE, 8,
                EGL14.EGL_RENDERABLE_TYPE, EGL14.EGL_OPENGL_ES2_BIT,
                EGL14.EGL_SURFACE_TYPE, surfaceType,
                EGL_RECORDABLE_ANDROID, 1,
                EGL14.EGL_NONE};
        EGLConfig[] configs = new EGLConfig[1];
        int[] n = new int[1];
        if (!EGL14.eglChooseConfig(display, attrs, 0, configs, 0, 1, n, 0) || n[0] < 1) return null;
        return configs[0];
    }

    private boolean makeCurrent(EGLSurface s) {
        return EGL14.eglMakeCurrent(display, s, s, context);
    }

    private static void setFilters(int target) {
        GLES20.glTexParameteri(target, GLES20.GL_TEXTURE_MIN_FILTER, GLES20.GL_LINEAR);
        GLES20.glTexParameteri(target, GLES20.GL_TEXTURE_MAG_FILTER, GLES20.GL_LINEAR);
        GLES20.glTexParameteri(target, GLES20.GL_TEXTURE_WRAP_S, GLES20.GL_CLAMP_TO_EDGE);
        GLES20.glTexParameteri(target, GLES20.GL_TEXTURE_WRAP_T, GLES20.GL_CLAMP_TO_EDGE);
    }

    private static int program(String vs, String fs) {
        int v = shader(GLES20.GL_VERTEX_SHADER, vs), f = shader(GLES20.GL_FRAGMENT_SHADER, fs);
        if (v == 0 || f == 0) return 0;
        int p = GLES20.glCreateProgram();
        GLES20.glAttachShader(p, v);
        GLES20.glAttachShader(p, f);
        GLES20.glLinkProgram(p);
        int[] st = new int[1];
        GLES20.glGetProgramiv(p, GLES20.GL_LINK_STATUS, st, 0);
        if (st[0] != GLES20.GL_TRUE) {
            GLES20.glDeleteProgram(p);
            return 0;
        }
        return p;
    }

    private static int shader(int type, String src) {
        int s = GLES20.glCreateShader(type);
        GLES20.glShaderSource(s, src);
        GLES20.glCompileShader(s);
        int[] st = new int[1];
        GLES20.glGetShaderiv(s, GLES20.GL_COMPILE_STATUS, st, 0);
        if (st[0] == 0) {
            GLES20.glDeleteShader(s);
            return 0;
        }
        return s;
    }

    private static FloatBuffer floats(float... v) {
        FloatBuffer b = ByteBuffer.allocateDirect(v.length * 4).order(ByteOrder.nativeOrder()).asFloatBuffer();
        b.put(v).position(0);
        return b;
    }

    private void runAndWait(final Runnable r) {
        final CountDownLatch done = new CountDownLatch(1);
        gl.post(new Runnable() {
            @Override
            public void run() {
                try {
                    r.run();
                } finally {
                    done.countDown();
                }
            }
        });
        try {
            done.await(5, TimeUnit.SECONDS);
        } catch (InterruptedException ignored) {
            Thread.currentThread().interrupt();
        }
    }
}
