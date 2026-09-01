package net.elfradio.d22settings;

import java.util.ArrayList;
import java.util.LinkedHashSet;
import java.util.List;
import java.util.Set;

final class CallWhitelistCodec {
    private CallWhitelistCodec() {}

    static CallWhitelistConfig decode(String raw) {
        if (raw == null || raw.trim().isEmpty() || "null".equals(raw)) {
            return CallWhitelistConfig.defaults();
        }
        String[] fields = raw.split("\\|", -1);
        if (fields.length != 2 || !("0".equals(fields[0]) || "1".equals(fields[0]))) {
            return CallWhitelistConfig.defaults();
        }
        Set<String> unique = new LinkedHashSet<>();
        if (!fields[1].isEmpty()) {
            for (String number : fields[1].split(",")) {
                String normalized = normalizeNumber(number);
                if (normalized != null) unique.add(normalized);
            }
        }
        return new CallWhitelistConfig("1".equals(fields[0]), new ArrayList<>(unique));
    }

    static String encode(CallWhitelistConfig config) {
        StringBuilder encoded = new StringBuilder(config.enabled ? "1|" : "0|");
        for (String number : config.numbers) {
            String normalized = normalizeNumber(number);
            if (normalized == null) continue;
            if (encoded.charAt(encoded.length() - 1) != '|') encoded.append(',');
            encoded.append(normalized);
        }
        return encoded.toString();
    }

    static String normalizeNumber(String raw) {
        if (raw == null) return null;
        String value = raw.trim();
        if (value.matches("\\+[0-9]+-[0-9]+")) return value;

        // v7/v8 only stored normalized Australian numbers in +61... form.
        if (value.matches("\\+61[0-9]+") && value.length() > 3) {
            return "+61-" + value.substring(3);
        }
        return null;
    }

    static String formatNumber(String countryCode, String phoneNumber) {
        if (countryCode == null || phoneNumber == null
                || !countryCode.matches("[0-9]+") || !phoneNumber.matches("[0-9]+")) {
            return null;
        }
        return "+" + countryCode + "-" + phoneNumber;
    }

    static String[] splitNumber(String raw) {
        String normalized = normalizeNumber(raw);
        if (normalized == null) return new String[] {"", ""};
        int separator = normalized.indexOf('-');
        return new String[] {
                normalized.substring(1, separator),
                normalized.substring(separator + 1)
        };
    }

    static boolean containsOther(List<String> numbers, String value, int ignoredIndex) {
        String normalized = normalizeNumber(value);
        for (int i = 0; i < numbers.size(); i++) {
            if (i != ignoredIndex && numbers.get(i).equals(normalized)) return true;
        }
        return false;
    }
}
