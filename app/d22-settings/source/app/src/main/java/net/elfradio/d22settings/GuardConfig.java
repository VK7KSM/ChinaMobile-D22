package net.elfradio.d22settings;

final class GuardConfig {
    static final String SETTINGS_KEY = "d22_foreground_guard_config";
    static final String DEFAULT_COMPONENT = "com.loudtalks/com.zello.ui.MainActivity";

    final boolean foregroundEnabled;
    final String component;
    final int graceSeconds;
    final boolean zelloKeepalive;

    GuardConfig(boolean foregroundEnabled, String component, int graceSeconds,
            boolean zelloKeepalive) {
        this.foregroundEnabled = foregroundEnabled;
        this.component = isValidComponent(component) ? component : DEFAULT_COMPONENT;
        this.graceSeconds = normalizeGrace(graceSeconds);
        this.zelloKeepalive = zelloKeepalive;
    }

    static GuardConfig defaults() {
        return new GuardConfig(false, DEFAULT_COMPONENT, 10, true);
    }

    GuardConfig withComponent(String value) {
        return new GuardConfig(value != null, value == null ? component : value,
                graceSeconds, zelloKeepalive);
    }

    GuardConfig withKeepalive(boolean value) {
        return new GuardConfig(foregroundEnabled, component, graceSeconds, value);
    }

    GuardConfig withGrace(int value) {
        return new GuardConfig(foregroundEnabled, component, value, zelloKeepalive);
    }

    private static int normalizeGrace(int value) {
        return value == 5 || value == 10 || value == 30 ? value : 10;
    }

    private static boolean isValidComponent(String value) {
        return value != null
                && value.matches("[A-Za-z0-9._]+/[A-Za-z0-9._$]+")
                && value.indexOf('|') < 0;
    }
}
