package net.elfradio.d22settings;

import android.content.ComponentName;
import android.content.Intent;
import android.content.pm.ApplicationInfo;
import android.content.pm.PackageManager;
import android.os.Bundle;
import android.provider.Settings;
import android.text.TextUtils;
import android.view.KeyEvent;
import android.widget.Toast;

public final class MainActivity extends BaseListActivity {
    private static final int PICK_APP = 100;
    private static final int[] GRACE_VALUES = {5, 10, 30};
    private static final String D22_IME =
            "net.elfradio.d22keyboard/.D22InputMethodService";
    private static final String ENABLED_INPUT_METHODS = "enabled_input_methods";
    private static final String DEFAULT_INPUT_METHOD = "default_input_method";
    private static final String SHOW_IME_WITH_HARD_KEYBOARD = "show_ime_with_hard_keyboard";
    private GuardConfig config;

    @Override
    protected void onCreate(Bundle state) {
        config = ConfigStore.read(this);
        super.onCreate(state);
        ensureSoftKeyboard();
    }

    @Override protected String getScreenTitle() { return getString(R.string.title_settings); }
    @Override protected int getRowCount() { return 8; }

    @Override
    protected String getRowTitle(int position) {
        switch (position) {
            case 0: return getString(R.string.foreground_app);
            case 1: return getString(R.string.zello_keepalive);
            case 2: return getString(R.string.return_delay);
            case 3: return getString(R.string.call_whitelist);
            case 4: return getString(R.string.wifi_settings);
            case 5: return getString(R.string.bluetooth_settings);
            case 6: return getString(R.string.launcher_settings);
            default: return getString(R.string.android_settings);
        }
    }

    @Override
    protected String getRowValue(int position) {
        switch (position) {
            case 0: return config.foregroundEnabled ? componentLabel(config.component)
                    : getString(R.string.disabled);
            case 1: return getString(config.zelloKeepalive ? R.string.enabled : R.string.off);
            case 2: return getString(R.string.seconds_format, config.graceSeconds);
            case 3:
                CallWhitelistConfig whitelist = CallWhitelistStore.read(this);
                return whitelist.enabled
                        ? getString(R.string.enabled_count_format, whitelist.numbers.size())
                        : getString(R.string.off);
            default: return ">";
        }
    }

    @Override
    protected void onRowActivated(int position) {
        switch (position) {
            case 0:
                startActivityForResult(new Intent(this, AppPickerActivity.class), PICK_APP);
                break;
            case 1:
                save(config.withKeepalive(!config.zelloKeepalive));
                break;
            case 2:
                save(config.withGrace(nextGrace(config.graceSeconds, 1)));
                break;
            case 3:
                startActivity(new Intent(this, CallWhitelistActivity.class));
                break;
            case 4:
                if (!ensureSoftKeyboard()) {
                    Toast.makeText(this, R.string.input_method_unavailable,
                            Toast.LENGTH_LONG).show();
                }
                launch(new Intent(Settings.ACTION_WIFI_SETTINGS));
                break;
            case 5:
                launch(new Intent(Settings.ACTION_BLUETOOTH_SETTINGS));
                break;
            case 6:
                launch(new ComponentName("name.kunes.android.launcher.activity",
                        "name.kunes.android.launcher.activity.PreferencesApplicationActivity"));
                break;
            case 7:
                launch(new ComponentName("com.android.settings", "com.android.settings.Settings"));
                break;
            default:
                break;
        }
    }

    @Override
    public boolean dispatchKeyEvent(KeyEvent event) {
        int keyCode = event.getKeyCode();
        if (keyCode == KeyEvent.KEYCODE_DPAD_LEFT
                || keyCode == KeyEvent.KEYCODE_DPAD_RIGHT) {
            if (event.getAction() == KeyEvent.ACTION_UP) {
                int position = selectedPosition();
                int direction = keyCode == KeyEvent.KEYCODE_DPAD_RIGHT ? 1 : -1;
                if (position == 1) {
                    save(config.withKeepalive(!config.zelloKeepalive));
                } else if (position == 2) {
                    save(config.withGrace(nextGrace(config.graceSeconds, direction)));
                }
            }
            return true;
        }
        return super.dispatchKeyEvent(event);
    }

    @Override
    protected void onActivityResult(int requestCode, int resultCode, Intent data) {
        super.onActivityResult(requestCode, resultCode, data);
        if (requestCode != PICK_APP || resultCode != RESULT_OK || data == null) {
            return;
        }
        String flattened = data.getStringExtra(AppPickerActivity.EXTRA_COMPONENT);
        save(config.withComponent(flattened));
    }

    @Override
    protected void onResume() {
        super.onResume();
        config = ConfigStore.read(this);
        refreshRows();
    }

    private void save(GuardConfig value) {
        try {
            if (!ConfigStore.write(this, value)) {
                throw new SecurityException("Preferences commit failed");
            }
            config = value;
            refreshRows();
        } catch (SecurityException error) {
            Toast.makeText(this, R.string.save_failed, Toast.LENGTH_LONG).show();
        }
    }

    private int nextGrace(int current, int direction) {
        int index = 0;
        for (int i = 0; i < GRACE_VALUES.length; i++) {
            if (GRACE_VALUES[i] == current) index = i;
        }
        index = (index + direction + GRACE_VALUES.length) % GRACE_VALUES.length;
        return GRACE_VALUES[index];
    }

    private String componentLabel(String flattened) {
        ComponentName component = ComponentName.unflattenFromString(flattened);
        if (component == null) return flattened;
        try {
            PackageManager pm = getPackageManager();
            ApplicationInfo info = pm.getApplicationInfo(component.getPackageName(), 0);
            return pm.getApplicationLabel(info).toString();
        } catch (PackageManager.NameNotFoundException ignored) {
            return component.getPackageName();
        }
    }

    private void launch(ComponentName component) {
        launch(new Intent(Intent.ACTION_MAIN).setComponent(component));
    }

    private void launch(Intent intent) {
        intent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
        try {
            startActivity(intent);
        } catch (RuntimeException error) {
            String target = intent.getComponent() == null
                    ? intent.getAction() : intent.getComponent().getPackageName();
            Toast.makeText(this, target, Toast.LENGTH_SHORT).show();
        }
    }

    private boolean ensureSoftKeyboard() {
        ComponentName component = ComponentName.unflattenFromString(D22_IME);
        if (component == null) return false;
        try {
            getPackageManager().getServiceInfo(component, 0);
        } catch (PackageManager.NameNotFoundException error) {
            return false;
        }

        String enabled = Settings.Secure.getString(getContentResolver(), ENABLED_INPUT_METHODS);
        boolean success = true;
        if (!containsIme(enabled, D22_IME)) {
            String updated = TextUtils.isEmpty(enabled) ? D22_IME
                    : enabled + ":" + D22_IME;
            success &= Settings.Secure.putString(
                    getContentResolver(), ENABLED_INPUT_METHODS, updated);
        }
        String current = Settings.Secure.getString(getContentResolver(), DEFAULT_INPUT_METHOD);
        if (!D22_IME.equals(current)) {
            success &= Settings.Secure.putString(
                    getContentResolver(), DEFAULT_INPUT_METHOD, D22_IME);
        }
        success &= Settings.Secure.putInt(
                getContentResolver(), SHOW_IME_WITH_HARD_KEYBOARD, 1);
        return success;
    }

    private boolean containsIme(String enabled, String imeId) {
        if (TextUtils.isEmpty(enabled)) return false;
        for (String entry : enabled.split(":")) {
            int subtype = entry.indexOf(';');
            String id = subtype < 0 ? entry : entry.substring(0, subtype);
            if (imeId.equals(id)) return true;
        }
        return false;
    }
}
