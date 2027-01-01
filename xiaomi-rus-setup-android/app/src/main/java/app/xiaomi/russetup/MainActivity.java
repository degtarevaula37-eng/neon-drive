package app.xiaomi.russetup;

import android.app.Activity;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.webkit.WebResourceRequest;
import android.webkit.JavascriptInterface;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.net.Uri;
import rikka.shizuku.Shizuku;
import java.io.BufferedReader;
import java.io.InputStreamReader;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import org.json.JSONObject;

public class MainActivity extends Activity {
    private static final int REQUEST_CODE = 4107;
    private WebView web;
    private final Handler main = new Handler(Looper.getMainLooper());
    private final ExecutorService worker = Executors.newSingleThreadExecutor();

    private final Shizuku.OnRequestPermissionResultListener permissionListener =
        (requestCode, grantResult) -> {
            if (requestCode == REQUEST_CODE) {
                final boolean granted = grantResult == PackageManager.PERMISSION_GRANTED;
                main.post(() -> {
                    if (web != null) web.evaluateJavascript("window.onShizukuPermission(" + granted + ")", null);
                });
            }
        };

    @Override public void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        web = new WebView(this);
        web.getSettings().setJavaScriptEnabled(true);
        web.getSettings().setDomStorageEnabled(true);
        web.addJavascriptInterface(new NativeBridge(), "XiaomiNative");
        web.setWebViewClient(new WebViewClient() {
            @Override public boolean shouldOverrideUrlLoading(WebView view, WebResourceRequest request) {
                Uri uri = request.getUrl();
                if ("file".equals(uri.getScheme())) return false;
                if ("https".equals(uri.getScheme()) || "http".equals(uri.getScheme())) {
                    startActivity(new Intent(Intent.ACTION_VIEW, uri));
                    return true;
                }
                return true;
            }
        });
        setContentView(web);
        Shizuku.addRequestPermissionResultListener(permissionListener);
        web.loadUrl("file:///android_asset/index.html");
    }

    @Override protected void onDestroy() {
        Shizuku.removeRequestPermissionResultListener(permissionListener);
        worker.shutdownNow();
        if (web != null) web.removeJavascriptInterface("XiaomiNative");
        super.onDestroy();
    }

    private boolean hasShizukuPermission() {
        return Shizuku.pingBinder() && !Shizuku.isPreV11()
            && Shizuku.checkSelfPermission() == PackageManager.PERMISSION_GRANTED;
    }

    private class NativeBridge {
        @JavascriptInterface public String status() {
            try {
                boolean running = Shizuku.pingBinder();
                boolean granted = running && !Shizuku.isPreV11()
                    && Shizuku.checkSelfPermission() == PackageManager.PERMISSION_GRANTED;
                int uid = running ? Shizuku.getUid() : -1;
                JSONObject o = new JSONObject();
                o.put("running", running);
                o.put("granted", granted);
                o.put("uid", uid);
                return o.toString();
            } catch (Exception e) {
                return "{\"running\":false,\"granted\":false,\"error\":\"Shizuku недоступен\"}";
            }
        }

        @JavascriptInterface public void requestPermission() {
            main.post(() -> {
                try {
                    if (!Shizuku.pingBinder()) {
                        if (web != null) web.evaluateJavascript("window.onShizukuMessage('Служба Shizuku не запущена. Запусти её в приложении Shizuku.')", null);
                    } else if (Shizuku.checkSelfPermission() == PackageManager.PERMISSION_GRANTED) {
                        if (web != null) web.evaluateJavascript("window.onShizukuPermission(true)", null);
                    } else {
                        Shizuku.requestPermission(REQUEST_CODE);
                    }
                } catch (Exception e) {
                    if (web != null) web.evaluateJavascript("window.onShizukuMessage('Не удалось запросить разрешение Shizuku.')", null);
                }
            });
        }

        @JavascriptInterface public void runTask(String task, String callbackId) {
            worker.execute(() -> {
                String result;
                try {
                    if (!hasShizukuPermission()) throw new SecurityException("Сначала запусти Shizuku и выдай разрешение приложению.");
                    String[] command;
                    switch (task) {
                        case "device":
                            command = new String[]{"sh","-c","getprop ro.product.model; getprop ro.product.device; getprop ro.build.version.incremental; getprop ro.build.version.release"};
                            break;
                        case "google":
                            command = new String[]{"sh","-c","for p in com.google.android.gms com.android.vending com.google.android.gsf com.google.android.gsf.login; do echo \"$p\"; pm path \"$p\" 2>&1; done"};
                            break;
                        case "apps":
                            command = new String[]{"sh","-c","pm list packages -3"};
                            break;
                        case "boot":
                            command = new String[]{"sh","-c","getprop ro.boot.flash.locked; getprop ro.boot.verifiedbootstate; getprop ro.boot.vbmeta.device_state"};
                            break;
                        case "battery":
                            command = new String[]{"sh","-c","dumpsys battery"};
                            break;
                        case "kernel":
                            command = new String[]{"uname","-a"};
                            break;
                        default:
                            throw new IllegalArgumentException("Неизвестная диагностическая операция.");
                    }
                    Process p = Shizuku.newProcess(command, null, null);
                    StringBuilder out = new StringBuilder();
                    try (BufferedReader reader = new BufferedReader(new InputStreamReader(p.getInputStream()))) {
                        String line;
                        while ((line = reader.readLine()) != null && out.length() < 24000) out.append(line).append('\n');
                    }
                    try (BufferedReader reader = new BufferedReader(new InputStreamReader(p.getErrorStream()))) {
                        String line;
                        while ((line = reader.readLine()) != null && out.length() < 26000) out.append(line).append('\n');
                    }
                    int exit = p.waitFor();
                    result = out.length() == 0 ? "Команда выполнена. Код: " + exit : out.toString();
                } catch (Exception e) {
                    result = "Ошибка: " + e.getMessage();
                }
                final String safe = JSONObject.quote(result);
                main.post(() -> {
                    if (web != null) web.evaluateJavascript("window.onShizukuResult(" + JSONObject.quote(callbackId) + "," + safe + ")", null);
                });
            });
        }
    }

    @Override public void onBackPressed() {
        if (web != null && web.canGoBack()) web.goBack(); else super.onBackPressed();
    }
}
