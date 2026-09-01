package net.elfradio.d22settings;

import android.content.Context;
import android.content.SharedPreferences;
import android.provider.Settings;

final class ConfigStore {
    static final String PREFERENCES_NAME = "d22_foreground_guard";
    static final String CONFIG_KEY = "config";

    private ConfigStore() {}

    static GuardConfig read(Context context) {
        SharedPreferences preferences = context.getSharedPreferences(
                PREFERENCES_NAME, Context.MODE_PRIVATE);
        String raw = preferences.getString(CONFIG_KEY, null);
        if (raw == null) {
            raw = Settings.Global.getString(context.getContentResolver(),
                    GuardConfig.SETTINGS_KEY);
            GuardConfig migrated = GuardConfigCodec.decode(raw);
            preferences.edit()
                    .putString(CONFIG_KEY, GuardConfigCodec.encode(migrated))
                    .commit();
            return migrated;
        }
        return GuardConfigCodec.decode(raw);
    }

    static boolean write(Context context, GuardConfig config) {
        String encoded = GuardConfigCodec.encode(config);
        boolean committed = context.getSharedPreferences(PREFERENCES_NAME,
                Context.MODE_PRIVATE).edit().putString(CONFIG_KEY, encoded).commit();
        try {
            Settings.Global.putString(context.getContentResolver(),
                    GuardConfig.SETTINGS_KEY, encoded);
        } catch (SecurityException ignored) {
            // The app-owned preferences remain the source of truth.
        }
        return committed;
    }
}
