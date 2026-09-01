package net.elfradio.d22settings;

import android.content.Context;
import android.provider.Settings;

final class CallWhitelistStore {
    static final String SETTINGS_KEY = "d22_call_whitelist_config";

    private CallWhitelistStore() {}

    static CallWhitelistConfig read(Context context) {
        return CallWhitelistCodec.decode(Settings.Global.getString(
                context.getContentResolver(), SETTINGS_KEY));
    }

    static boolean write(Context context, CallWhitelistConfig config) {
        return Settings.Global.putString(context.getContentResolver(), SETTINGS_KEY,
                CallWhitelistCodec.encode(config));
    }
}
