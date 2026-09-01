package net.elfradio.d22keyboard;

import android.view.KeyEvent;

import java.lang.ref.WeakReference;

final class KeyboardEventDispatcher {
    private static WeakReference<D22InputMethodService> activeService = new WeakReference<>(null);

    private KeyboardEventDispatcher() {
    }

    static synchronized void attach(D22InputMethodService service) {
        activeService = new WeakReference<>(service);
    }

    static synchronized void detach(D22InputMethodService service) {
        if (activeService.get() == service) activeService.clear();
    }

    static synchronized boolean dispatch(KeyEvent event) {
        D22InputMethodService service = activeService.get();
        return service != null && service.handleHardwareKey(event);
    }
}
