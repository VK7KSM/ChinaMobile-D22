package net.elfradio.d22settings;

final class GuardConfigCodec {
    private GuardConfigCodec() {}

    static GuardConfig decode(String raw) {
        if (raw == null || raw.trim().isEmpty() || "null".equals(raw)) {
            return GuardConfig.defaults();
        }
        String[] fields = raw.split("\\|", -1);
        if (fields.length != 4) {
            return GuardConfig.defaults();
        }
        try {
            return new GuardConfig("1".equals(fields[0]), fields[1],
                    Integer.parseInt(fields[2]), "1".equals(fields[3]));
        } catch (NumberFormatException ignored) {
            return GuardConfig.defaults();
        }
    }

    static String encode(GuardConfig config) {
        return (config.foregroundEnabled ? "1" : "0") + "|"
                + config.component + "|"
                + config.graceSeconds + "|"
                + (config.zelloKeepalive ? "1" : "0");
    }
}
