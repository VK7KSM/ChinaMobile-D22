package net.elfradio.d22keyboard;

import android.accessibilityservice.AccessibilityService;
import android.view.KeyEvent;
import android.view.accessibility.AccessibilityEvent;

public final class D22KeyFilterService extends AccessibilityService {
    private SystemAppNavigationController appNavigation;

    @Override
    protected void onServiceConnected() {
        super.onServiceConnected();
        appNavigation = new SystemAppNavigationController(this);
    }

    @Override
    protected boolean onKeyEvent(KeyEvent event) {
        if (KeyboardEventDispatcher.dispatch(event)) {
            if (appNavigation != null) appNavigation.clearSelection();
            return true;
        }
        return appNavigation != null && appNavigation.handleKeyEvent(event);
    }

    @Override
    public void onAccessibilityEvent(AccessibilityEvent event) {
        if (appNavigation != null) appNavigation.onAccessibilityEvent(event);
    }

    @Override
    public void onInterrupt() {
        if (appNavigation != null) appNavigation.clearSelection();
    }

    @Override
    public void onDestroy() {
        if (appNavigation != null) appNavigation.destroy();
        appNavigation = null;
        super.onDestroy();
    }
}
