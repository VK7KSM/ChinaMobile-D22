package net.elfradio.d22settings;

import org.junit.Test;

import static org.junit.Assert.assertEquals;
import static org.junit.Assert.assertFalse;
import static org.junit.Assert.assertTrue;

public final class GuardConfigCodecTest {
    @Test
    public void roundTripPreservesConfiguration() {
        GuardConfig source = new GuardConfig(false,
                "org.linphone.debug/org.linphone.activities.main.MainActivity",
                30, false);
        GuardConfig decoded = GuardConfigCodec.decode(GuardConfigCodec.encode(source));
        assertFalse(decoded.foregroundEnabled);
        assertEquals(source.component, decoded.component);
        assertEquals(30, decoded.graceSeconds);
        assertFalse(decoded.zelloKeepalive);
    }

    @Test
    public void malformedValueUsesSafeDefaults() {
        GuardConfig decoded = GuardConfigCodec.decode("not-a-config");
        assertFalse(decoded.foregroundEnabled);
        assertEquals(GuardConfig.DEFAULT_COMPONENT, decoded.component);
        assertEquals(10, decoded.graceSeconds);
        assertTrue(decoded.zelloKeepalive);
    }
}
