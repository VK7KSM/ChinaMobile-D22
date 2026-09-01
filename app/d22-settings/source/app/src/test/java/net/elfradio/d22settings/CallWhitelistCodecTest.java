package net.elfradio.d22settings;

import org.junit.Test;

import java.util.Arrays;

import static org.junit.Assert.assertEquals;
import static org.junit.Assert.assertFalse;
import static org.junit.Assert.assertTrue;

public final class CallWhitelistCodecTest {
    @Test
    public void roundTripPreservesStructuredNumbersAndDeduplicatesExactValues() {
        CallWhitelistConfig decoded = CallWhitelistCodec.decode(
                CallWhitelistCodec.encode(new CallWhitelistConfig(true,
                        Arrays.asList("+61-0444555666", "+86-13800138000", "+61-0444555666"))));
        assertTrue(decoded.enabled);
        assertEquals(Arrays.asList("+61-0444555666", "+86-13800138000"), decoded.numbers);
    }

    @Test
    public void missingOrMalformedConfigurationDefaultsToDisabled() {
        assertFalse(CallWhitelistCodec.decode(null).enabled);
        assertFalse(CallWhitelistCodec.decode("bad").enabled);
        assertTrue(CallWhitelistCodec.decode("1|").enabled);
        assertTrue(CallWhitelistCodec.decode("1|").numbers.isEmpty());
    }

    @Test
    public void rejectsUnstructuredValuesButDoesNotLimitDigitCounts() {
        assertEquals(null, CallWhitelistCodec.normalizeNumber("61+412345678"));
        assertEquals(null, CallWhitelistCodec.normalizeNumber("call 0412345678"));
        assertEquals(null, CallWhitelistCodec.normalizeNumber("+61-"));
        assertEquals("+123456789012345678901-987654321098765432109",
                CallWhitelistCodec.normalizeNumber(
                        "+123456789012345678901-987654321098765432109"));
    }

    @Test
    public void formatsAndSplitsCountryAndPhoneFieldsWithoutGuessing() {
        assertEquals("+61-0444555666", CallWhitelistCodec.formatNumber("61", "0444555666"));
        assertEquals("+1-5550100", CallWhitelistCodec.formatNumber("1", "5550100"));
        assertEquals(null, CallWhitelistCodec.formatNumber("+61", "0444555666"));
        assertEquals(null, CallWhitelistCodec.formatNumber("61", "0444 555 666"));
        assertEquals(Arrays.asList("61", "0444555666"),
                Arrays.asList(CallWhitelistCodec.splitNumber("+61-0444555666")));
    }

    @Test
    public void migratesOnlyTheKnownLegacyAustralianStorageForm() {
        assertEquals("+61-468883323", CallWhitelistCodec.normalizeNumber("+61468883323"));
        assertEquals(null, CallWhitelistCodec.normalizeNumber("0468883323"));
        assertEquals(null, CallWhitelistCodec.normalizeNumber("61468883323"));
    }
}
