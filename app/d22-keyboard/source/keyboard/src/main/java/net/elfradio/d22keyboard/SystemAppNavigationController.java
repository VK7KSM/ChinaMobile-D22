package net.elfradio.d22keyboard;

import android.accessibilityservice.AccessibilityService;
import android.graphics.Color;
import android.graphics.PixelFormat;
import android.graphics.Rect;
import android.graphics.drawable.GradientDrawable;
import android.view.Gravity;
import android.view.KeyEvent;
import android.view.View;
import android.view.WindowManager;
import android.view.accessibility.AccessibilityEvent;
import android.view.accessibility.AccessibilityNodeInfo;

import java.util.ArrayList;
import java.util.List;
import java.util.Locale;

final class SystemAppNavigationController {
    private static final String KEYBOARD_PACKAGE = "net.elfradio.d22keyboard";
    private static final String DIALER_PACKAGE = "com.android.dialer";
    private static final String MESSAGING_PACKAGE = "com.android.mms";

    private final AccessibilityService service;
    private final WindowManager windowManager;
    private final Rect selectedBounds = new Rect();

    private String activeWindowClass = "";
    private String selectedPackage = "";
    private String selectedClass = "";
    private String selectedViewId = "";
    private View selectionFrame;
    private boolean navigationStarted;

    SystemAppNavigationController(AccessibilityService service) {
        this.service = service;
        windowManager = (WindowManager) service.getSystemService(AccessibilityService.WINDOW_SERVICE);
    }

    boolean handleKeyEvent(KeyEvent event) {
        if (event == null || !isNavigationKey(event.getKeyCode())) return false;

        AccessibilityNodeInfo root = service.getRootInActiveWindow();
        if (!supportsSystemAppNavigation(root)) {
            if (root != null) root.recycle();
            clearSelection();
            return false;
        }

        try {
            if (event.getAction() == KeyEvent.ACTION_UP) return true;
            if (event.getAction() != KeyEvent.ACTION_DOWN) return false;

            switch (event.getKeyCode()) {
                case KeyEvent.KEYCODE_DPAD_LEFT:
                    return moveSelection(root, View.FOCUS_LEFT);
                case KeyEvent.KEYCODE_DPAD_RIGHT:
                    return moveSelection(root, View.FOCUS_RIGHT);
                case KeyEvent.KEYCODE_DPAD_UP:
                    return moveSelection(root, View.FOCUS_UP);
                case KeyEvent.KEYCODE_DPAD_DOWN:
                    return moveSelection(root, View.FOCUS_DOWN);
                case KeyEvent.KEYCODE_DPAD_CENTER:
                case KeyEvent.KEYCODE_ENTER:
                case KeyEvent.KEYCODE_CAMERA:
                    return navigationStarted && clickSelectedNode(root);
                default:
                    return false;
            }
        } finally {
            root.recycle();
        }
    }

    void onAccessibilityEvent(AccessibilityEvent event) {
        if (event == null || event.getEventType() != AccessibilityEvent.TYPE_WINDOW_STATE_CHANGED) {
            return;
        }
        CharSequence packageName = event.getPackageName();
        if (packageName != null && KEYBOARD_PACKAGE.contentEquals(packageName)) return;
        CharSequence className = event.getClassName();
        activeWindowClass = className == null ? "" : className.toString();
        clearSelection();
    }

    void clearSelection() {
        navigationStarted = false;
        selectedBounds.setEmpty();
        selectedPackage = "";
        selectedClass = "";
        selectedViewId = "";
        removeSelectionFrame();
    }

    void destroy() {
        clearSelection();
    }

    private boolean supportsSystemAppNavigation(AccessibilityNodeInfo root) {
        if (root == null || root.getPackageName() == null) return false;
        String packageName = root.getPackageName().toString();
        if (!DIALER_PACKAGE.equals(packageName) && !MESSAGING_PACKAGE.equals(packageName)) {
            return false;
        }
        String windowClass = activeWindowClass.toLowerCase(Locale.US);
        return !windowClass.contains("incall") && !windowClass.contains("incomingcall");
    }

    private boolean moveSelection(AccessibilityNodeInfo root, int direction) {
        AccessibilityNodeInfo current = findSelectedNode(root);
        if (current == null) current = usefulInputFocus(root);
        AccessibilityNodeInfo next = null;
        try {
            next = findSpatialTarget(root, current, direction);
            if (next == null) return true;

            next.performAction(AccessibilityNodeInfo.ACTION_FOCUS);
            showSelection(root.getPackageName().toString(), next);
            navigationStarted = true;
            return true;
        } finally {
            if (next != null) next.recycle();
            if (current != null) current.recycle();
        }
    }

    private AccessibilityNodeInfo usefulInputFocus(AccessibilityNodeInfo root) {
        AccessibilityNodeInfo focused = root.findFocus(AccessibilityNodeInfo.FOCUS_INPUT);
        if (isUsefulTarget(focused)) return focused;
        if (focused != null) focused.recycle();
        return null;
    }

    private AccessibilityNodeInfo findSelectedNode(AccessibilityNodeInfo root) {
        if (!navigationStarted || selectedBounds.isEmpty() || root.getPackageName() == null
                || !selectedPackage.equals(root.getPackageName().toString())) {
            return null;
        }
        List<AccessibilityNodeInfo> candidates = new ArrayList<>();
        collectTargets(root, candidates);
        AccessibilityNodeInfo result = null;
        for (AccessibilityNodeInfo candidate : candidates) {
            Rect bounds = new Rect();
            candidate.getBoundsInScreen(bounds);
            if (bounds.equals(selectedBounds)
                    && selectedClass.equals(value(candidate.getClassName()))
                    && selectedViewId.equals(value(candidate.getViewIdResourceName()))) {
                result = AccessibilityNodeInfo.obtain(candidate);
                break;
            }
        }
        for (AccessibilityNodeInfo candidate : candidates) candidate.recycle();
        return result;
    }

    private AccessibilityNodeInfo findSpatialTarget(AccessibilityNodeInfo root,
            AccessibilityNodeInfo current, int direction) {
        List<AccessibilityNodeInfo> candidates = new ArrayList<>();
        collectTargets(root, candidates);
        if (candidates.isEmpty()) return null;

        Rect source = new Rect();
        if (current != null) {
            current.getBoundsInScreen(source);
        } else {
            root.getBoundsInScreen(source);
        }

        AccessibilityNodeInfo best = null;
        long bestScore = Long.MAX_VALUE;
        for (AccessibilityNodeInfo candidate : candidates) {
            if (current != null && candidate.equals(current)) continue;
            Rect target = new Rect();
            candidate.getBoundsInScreen(target);
            long score = directionalScore(source, target, direction);
            if (score < bestScore) {
                bestScore = score;
                best = candidate;
            }
        }
        if (best == null) best = wrappedTarget(candidates, direction);

        AccessibilityNodeInfo result = best == null ? null : AccessibilityNodeInfo.obtain(best);
        for (AccessibilityNodeInfo candidate : candidates) candidate.recycle();
        return result;
    }

    private void collectTargets(AccessibilityNodeInfo node,
            List<AccessibilityNodeInfo> candidates) {
        if (node == null) return;
        if (isUsefulTarget(node)) candidates.add(AccessibilityNodeInfo.obtain(node));
        for (int index = 0; index < node.getChildCount(); index++) {
            AccessibilityNodeInfo child = node.getChild(index);
            if (child == null) continue;
            collectTargets(child, candidates);
            child.recycle();
        }
    }

    private boolean isUsefulTarget(AccessibilityNodeInfo node) {
        if (node == null || !node.isVisibleToUser() || !node.isEnabled()) return false;
        if (!node.isFocusable()) return false;
        return node.isClickable() || node.isLongClickable() || node.isScrollable()
                || node.isEditable();
    }

    private long directionalScore(Rect source, Rect target, int direction) {
        int sourceX = source.centerX();
        int sourceY = source.centerY();
        int targetX = target.centerX();
        int targetY = target.centerY();
        int primary;
        int cross;
        switch (direction) {
            case View.FOCUS_LEFT:
                primary = sourceX - targetX;
                cross = Math.abs(sourceY - targetY);
                break;
            case View.FOCUS_RIGHT:
                primary = targetX - sourceX;
                cross = Math.abs(sourceY - targetY);
                break;
            case View.FOCUS_UP:
                primary = sourceY - targetY;
                cross = Math.abs(sourceX - targetX);
                break;
            case View.FOCUS_DOWN:
                primary = targetY - sourceY;
                cross = Math.abs(sourceX - targetX);
                break;
            default:
                return Long.MAX_VALUE;
        }
        if (primary <= 0) return Long.MAX_VALUE;
        return (long) primary * primary * 13L + (long) cross * cross;
    }

    private AccessibilityNodeInfo wrappedTarget(List<AccessibilityNodeInfo> candidates,
            int direction) {
        AccessibilityNodeInfo best = null;
        int bestPrimary = direction == View.FOCUS_LEFT || direction == View.FOCUS_UP
                ? Integer.MIN_VALUE : Integer.MAX_VALUE;
        for (AccessibilityNodeInfo candidate : candidates) {
            Rect bounds = new Rect();
            candidate.getBoundsInScreen(bounds);
            int primary = direction == View.FOCUS_LEFT || direction == View.FOCUS_RIGHT
                    ? bounds.centerX() : bounds.centerY();
            boolean better = direction == View.FOCUS_LEFT || direction == View.FOCUS_UP
                    ? primary > bestPrimary : primary < bestPrimary;
            if (better) {
                bestPrimary = primary;
                best = candidate;
            }
        }
        return best;
    }

    private boolean clickSelectedNode(AccessibilityNodeInfo root) {
        AccessibilityNodeInfo selected = findSelectedNode(root);
        if (selected == null) selected = usefulInputFocus(root);
        while (selected != null) {
            if (selected.isClickable() && selected.isEnabled()) {
                boolean clicked = selected.performAction(AccessibilityNodeInfo.ACTION_CLICK);
                selected.recycle();
                return clicked;
            }
            AccessibilityNodeInfo parent = selected.getParent();
            selected.recycle();
            selected = parent;
        }
        return false;
    }

    private void showSelection(String packageName, AccessibilityNodeInfo node) {
        node.getBoundsInScreen(selectedBounds);
        selectedPackage = packageName;
        selectedClass = value(node.getClassName());
        selectedViewId = value(node.getViewIdResourceName());

        if (selectionFrame == null) {
            selectionFrame = new View(service);
            GradientDrawable background = new GradientDrawable();
            background.setColor(Color.argb(32, 0, 188, 212));
            background.setStroke(dp(3), Color.rgb(0, 188, 212));
            background.setCornerRadius(dp(2));
            selectionFrame.setBackground(background);
        }

        WindowManager.LayoutParams params = new WindowManager.LayoutParams(
                Math.max(1, selectedBounds.width()), Math.max(1, selectedBounds.height()),
                WindowManager.LayoutParams.TYPE_ACCESSIBILITY_OVERLAY,
                WindowManager.LayoutParams.FLAG_NOT_FOCUSABLE
                        | WindowManager.LayoutParams.FLAG_NOT_TOUCHABLE
                        | WindowManager.LayoutParams.FLAG_LAYOUT_IN_SCREEN
                        | WindowManager.LayoutParams.FLAG_LAYOUT_NO_LIMITS,
                PixelFormat.TRANSLUCENT);
        params.gravity = Gravity.TOP | Gravity.LEFT;
        params.x = selectedBounds.left;
        params.y = selectedBounds.top;
        params.setTitle("D22 system app selection");

        try {
            if (selectionFrame.getParent() == null) {
                windowManager.addView(selectionFrame, params);
            } else {
                windowManager.updateViewLayout(selectionFrame, params);
            }
        } catch (RuntimeException ignored) {
            removeSelectionFrame();
        }
    }

    private void removeSelectionFrame() {
        if (selectionFrame == null || selectionFrame.getParent() == null) return;
        try {
            windowManager.removeViewImmediate(selectionFrame);
        } catch (RuntimeException ignored) {
        }
    }

    private int dp(int value) {
        return Math.round(value * service.getResources().getDisplayMetrics().density);
    }

    private String value(CharSequence value) {
        return value == null ? "" : value.toString();
    }

    private boolean isNavigationKey(int keyCode) {
        return keyCode == KeyEvent.KEYCODE_DPAD_LEFT
                || keyCode == KeyEvent.KEYCODE_DPAD_RIGHT
                || keyCode == KeyEvent.KEYCODE_DPAD_UP
                || keyCode == KeyEvent.KEYCODE_DPAD_DOWN
                || keyCode == KeyEvent.KEYCODE_DPAD_CENTER
                || keyCode == KeyEvent.KEYCODE_ENTER
                || keyCode == KeyEvent.KEYCODE_CAMERA;
    }
}
