package app.xiaomi.russetup;

import android.content.Context;
import android.os.RemoteException;
import androidx.annotation.Keep;
import java.io.BufferedReader;
import java.io.InputStreamReader;

public class UserService extends IUserService.Stub {
    public UserService() {}
    @Keep public UserService(Context context) {}

    @Override public void destroy() { System.exit(0); }

    private String run(String shell) throws Exception {
        Process process = Runtime.getRuntime().exec(new String[]{"sh","-c",shell});
        StringBuilder out = new StringBuilder();
        try (BufferedReader reader = new BufferedReader(new InputStreamReader(process.getInputStream()))) {
            String line;
            while ((line = reader.readLine()) != null && out.length() < 24000) out.append(line).append('\n');
        }
        try (BufferedReader reader = new BufferedReader(new InputStreamReader(process.getErrorStream()))) {
            String line;
            while ((line = reader.readLine()) != null && out.length() < 26000) out.append(line).append('\n');
        }
        int code = process.waitFor();
        return out.length() == 0 ? "Команда выполнена. Код: " + code : out.toString();
    }

    private boolean validPackage(String pkg) {
        return pkg != null && pkg.matches("[A-Za-z0-9_]+(\\.[A-Za-z0-9_]+)+");
    }

    @Override public String runTask(String task) throws RemoteException {
        try {
            switch (task) {
                case "device": return run("getprop ro.product.model; getprop ro.product.device; getprop ro.build.version.incremental; getprop ro.build.version.release");
                case "google": return run("for p in com.google.android.gms com.android.vending com.google.android.gsf com.google.android.gsf.login; do echo \"$p\"; pm path \"$p\" 2>&1; done");
                case "apps": return run("pm list packages -3");
                case "allapps": return run("pm list packages -e");
                case "boot": return run("getprop ro.boot.flash.locked; getprop ro.boot.verifiedbootstate; getprop ro.boot.vbmeta.device_state");
                case "battery": return run("dumpsys battery");
                case "kernel": return run("uname -a; cat /proc/meminfo | head -n 5");
                case "locale": return run("echo 'Язык системы:'; getprop persist.sys.locale; echo 'Язык Android:'; getprop persist.sys.language; echo 'Регион:'; getprop persist.sys.country; echo 'Часовой пояс:'; getprop persist.sys.timezone; date");
                case "storage": return run("df -h /data /storage/emulated/0 2>&1");
                case "network": return run("ip route; echo; getprop gsm.operator.alpha; getprop wifi.interface");
                case "thermal": return run("dumpsys thermalservice 2>&1 | head -n 100");
                case "animations_fast": return run("settings put global window_animation_scale 0.5; settings put global transition_animation_scale 0.5; settings put global animator_duration_scale 0.5; echo 'Анимации установлены на 0.5x'");
                case "animations_normal": return run("settings put global window_animation_scale 1; settings put global transition_animation_scale 1; settings put global animator_duration_scale 1; echo 'Стандартные анимации восстановлены'");
                case "animations_off": return run("settings put global window_animation_scale 0; settings put global transition_animation_scale 0; settings put global animator_duration_scale 0; echo 'Анимации отключены'");
                default: break;
            }
            if (task.startsWith("inspect|") || task.startsWith("disable|") || task.startsWith("enable|")) {
                String[] parts = task.split("\\|", 2);
                if (parts.length != 2 || !validPackage(parts[1])) return "Некорректное имя пакета.";
                String pkg = parts[1];
                if ("inspect".equals(parts[0])) return run("dumpsys package " + pkg + " | head -n 160");
                if ("disable".equals(parts[0])) {
                    String check = run("pm list packages -3");
                    if (!check.contains("package:" + pkg + "\n")) return "Отказ: отключать разрешено только сторонние приложения из списка пользовательских пакетов. Системные пакеты заблокированы.";
                    return run("pm disable-user --user 0 " + pkg + " 2>&1");
                }
                if ("enable".equals(parts[0])) {
                    String path = run("pm path " + pkg);
                    if (path.contains("Unknown package") || path.trim().isEmpty()) return "Пакет не найден.";
                    return run("pm enable --user 0 " + pkg + " 2>&1");
                }
            }
            return "Неизвестная операция.";
        } catch (Exception e) {
            return "Не удалось выполнить операцию: " + e.getMessage();
        }
    }
}