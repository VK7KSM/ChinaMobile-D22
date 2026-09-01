package net.elfradio.d22keyboard;

import android.accessibilityservice.AccessibilityService;
import android.view.KeyEvent;
import android.view.accessibility.AccessibilityEvent;

public final class D22KeyFilterService extends AccessibilityService {
    @Override
    protected boolean onKeyEvent(KeyEvent event) {
        return KeyboardEventDispatcher.dispatch(event);
    }

    @Override
    public void onAccessibilityEvent(AccessibilityEvent event) {
    }

    @Override
    public void onInterrupt() {
    }
}
