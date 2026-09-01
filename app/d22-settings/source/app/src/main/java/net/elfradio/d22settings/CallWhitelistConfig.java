package net.elfradio.d22settings;

import java.util.ArrayList;
import java.util.Collections;
import java.util.List;

final class CallWhitelistConfig {
    final boolean enabled;
    final List<String> numbers;

    CallWhitelistConfig(boolean enabled, List<String> numbers) {
        this.enabled = enabled;
        this.numbers = Collections.unmodifiableList(new ArrayList<>(numbers));
    }

    static CallWhitelistConfig defaults() {
        return new CallWhitelistConfig(false, Collections.emptyList());
    }

    CallWhitelistConfig withEnabled(boolean value) {
        return new CallWhitelistConfig(value, numbers);
    }

    CallWhitelistConfig withAddedNumber(String value) {
        ArrayList<String> updated = new ArrayList<>(numbers);
        updated.add(value);
        return new CallWhitelistConfig(enabled, updated);
    }

    CallWhitelistConfig withReplacedNumber(int index, String value) {
        ArrayList<String> updated = new ArrayList<>(numbers);
        updated.set(index, value);
        return new CallWhitelistConfig(enabled, updated);
    }

    CallWhitelistConfig withoutNumber(int index) {
        ArrayList<String> updated = new ArrayList<>(numbers);
        updated.remove(index);
        return new CallWhitelistConfig(enabled, updated);
    }
}
