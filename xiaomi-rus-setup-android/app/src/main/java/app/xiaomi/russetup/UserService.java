package app.xiaomi.russetup;

import android.content.Context;
import android.os.RemoteException;
import androidx.annotation.Keep;
import java.io.BufferedReader;
import java.io.InputStreamReader;

public class UserService extends IUserService.Stub {
    public UserService() {}

    @Keep
    public UserService(Context context) {}

    @Override public void destroy() {
        System.exit(0);
    }

    @Override public String runTask(String task) throws RemoteException {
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
            case "locale":
                command = new String[]{"sh","-c","echo 'Язык системы:'; getprop persist.sys.locale; echo 'Язык Android:'; getprop persist.sys.language; echo 'Регион:'; getprop persist.sys.country; echo 'Часовой пояс:'; getprop persist.sys.timezone; date"};
                break;
            case "storage":
                command = new String[]{"sh","-c","df -h /data /storage/emulated/0 2>&1"};
                break;
            default:
                throw new IllegalArgumentException("Unknown diagnostic task");
        }
        try {
            Process process = Runtime.getRuntime().exec(command);
            StringBuilder output = new StringBuilder();
            try (BufferedReader reader = new BufferedReader(new InputStreamReader(process.getInputStream()))) {
                String line;
                while ((line = reader.readLine()) != null && output.length() < 24000) output.append(line).append('\n');
            }
            try (BufferedReader reader = new BufferedReader(new InputStreamReader(process.getErrorStream()))) {
                String line;
                while ((line = reader.readLine()) != null && output.length() < 26000) output.append(line).append('\n');
            }
            int exit = process.waitFor();
            return output.length() == 0 ? "Команда выполнена. Код: " + exit : output.toString();
        } catch (Exception e) {
            return "Не удалось выполнить диагностику: " + e.getMessage();
        }
    }
}
