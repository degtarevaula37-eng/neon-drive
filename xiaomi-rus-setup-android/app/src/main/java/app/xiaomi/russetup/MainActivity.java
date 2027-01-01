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
import android.content.ComponentName;
import android.content.ServiceConnection;
import android.content.pm.PackageManager;
import android.net.Uri;
import android.os.IBinder;
import android.os.RemoteException;
import rikka.shizuku.Shizuku;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import org.json.JSONObject;

public class MainActivity extends Activity {
    private static final int REQUEST_CODE = 4107;
    private WebView web;
    private final Handler main = new Handler(Looper.getMainLooper());
    private final ExecutorService worker = Executors.newSingleThreadExecutor();
    private volatile IUserService userService;
    private Shizuku.UserServiceArgs serviceArgs;

    private final ServiceConnection serviceConnection = new ServiceConnection() {
        @Override public void onServiceConnected(ComponentName name, IBinder binder) {
            userService = IUserService.Stub.asInterface(binder);
            notifyWeb("Подключено к Shizuku. Диагностика доступна.");
        }
        @Override public void onServiceDisconnected(ComponentName name) {
            userService = null;
            notifyWeb("Связь с Shizuku потеряна. Проверь, запущена ли служба.");
        }
    };

    private final Shizuku.OnRequestPermissionResultListener permissionListener =
        (requestCode, grantResult) -> {
            if (requestCode == REQUEST_CODE) {
                boolean granted = grantResult == PackageManager.PERMISSION_GRANTED;
                main.post(() -> {
                    if (web != null) web.evaluateJavascript("window.onShizukuPermission(" + granted + ")", null);
                });
                if (granted) bindUserService();
                else notifyWeb("Разрешение Shizuku не выдано.");
            }
        };

    private void notifyWeb(String message) {
        main.post(() -> {
            if (web != null) web.evaluateJavascript("window.onShizukuMessage(" + JSONObject.quote(message) + ")", null);
        });
    }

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
        serviceArgs = new Shizuku.UserServiceArgs(new ComponentName(getPackageName(), UserService.class.getName()))
            .tag("xiaomi-rus-setup").daemon(false);
        web.loadUrl("file:///android_asset/index.html");
        if (Shizuku.pingBinder() && hasShizukuPermission()) bindUserService();
    }

    private boolean hasShizukuPermission() {
        try {
            return Shizuku.pingBinder() && !Shizuku.isPreV11()
                && Shizuku.checkSelfPermission() == PackageManager.PERMISSION_GRANTED;
        } catch (Exception e) { return false; }
    }

    private void bindUserService() {
        if (!hasShizukuPermission()) {
            notifyWeb("Сначала запусти Shizuku и выдай разрешение приложению.");
            return;
        }
        try {
            Shizuku.bindUserService(serviceArgs, serviceConnection);
            notifyWeb("Подключаю диагностический модуль…");
        } catch (Exception e) {
            notifyWeb("Не удалось подключить модуль Shizuku: " + e.getMessage());
        }
    }

    @Override protected void onDestroy() {
        Shizuku.removeRequestPermissionResultListener(permissionListener);
        try {
            if (serviceArgs != null && userService != null) Shizuku.unbindUserService(serviceArgs, serviceConnection, true);
        } catch (Exception ignored) {}
        userService = null;
        worker.shutdownNow();
        if (web != null) web.removeJavascriptInterface("XiaomiNative");
        super.onDestroy();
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
                o.put("service", userService != null);
                return o.toString();
            } catch (Exception e) {
                return "{\"running\":false,\"granted\":false,\"service\":false}";
            }
        }

        @JavascriptInterface public void requestPermission() {
            main.post(() -> {
                try {
                    if (!Shizuku.pingBinder()) {
                        notifyWeb("Служба Shizuku не запущена. Запусти её в приложении Shizuku.");
                    } else if (Shizuku.checkSelfPermission() == PackageManager.PERMISSION_GRANTED) {
                        bindUserService();
                    } else {
                        Shizuku.requestPermission(REQUEST_CODE);
                    }
                } catch (Exception e) {
                    notifyWeb("Не удалось запросить разрешение Shizuku.");
                }
            });
        }

        @JavascriptInterface public void runTask(String task, String callbackId) {
            worker.execute(() -> {
                String result;
                try {
                    if (!hasShizukuPermission()) throw new SecurityException("Сначала запусти Shizuku и выдай разрешение приложению.");
                    IUserService service = userService;
                    if (service == null) throw new IllegalStateException("Модуль Shizuku подключается. Подожди пару секунд и повтори.");
                    result = service.runTask(task);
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
