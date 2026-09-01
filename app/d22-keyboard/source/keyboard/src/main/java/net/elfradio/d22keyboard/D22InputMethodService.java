package net.elfradio.d22keyboard;

import android.graphics.Color;
import android.graphics.PorterDuff;
import android.graphics.Typeface;
import android.graphics.drawable.Drawable;
import android.graphics.drawable.GradientDrawable;
import android.inputmethodservice.InputMethodService;
import android.text.InputType;
import android.util.TypedValue;
import android.view.Gravity;
import android.view.KeyEvent;
import android.view.View;
import android.view.inputmethod.EditorInfo;
import android.view.inputmethod.InputConnection;
import android.widget.LinearLayout;
import android.widget.FrameLayout;
import android.widget.ImageView;
import android.widget.TextView;

import java.util.ArrayList;
import java.util.List;

public final class D22InputMethodService extends InputMethodService {
    private static final int SELECTED_COLOR = Color.rgb(0, 137, 123);
    private static final int SELECTED_FUNCTION_COLOR = Color.rgb(0, 105, 92);
    private static final int CHARACTER_COLOR = Color.rgb(250, 250, 250);
    private static final int FUNCTION_COLOR = Color.rgb(215, 228, 232);
    private static final int CHARACTER_TEXT_COLOR = Color.rgb(25, 35, 40);
    private static final int FUNCTION_TEXT_COLOR = Color.rgb(36, 64, 73);
    private static final int BORDER_COLOR = Color.rgb(176, 190, 197);
    private static final int KEY_HEIGHT_DP = 40;

    private final KeyboardModel model = new KeyboardModel();
    private final List<List<KeyView>> keyViews = new ArrayList<>();
    private LinearLayout keyboard;

    private static final class KeyView {
        final FrameLayout root;
        final TextView label;
        final ImageView icon;

        KeyView(FrameLayout root, TextView label, ImageView icon) {
            this.root = root;
            this.label = label;
            this.icon = icon;
        }
    }

    @Override
    public View onCreateInputView() {
        keyboard = new LinearLayout(this);
        keyboard.setOrientation(LinearLayout.VERTICAL);
        keyboard.setBackgroundColor(Color.rgb(18, 22, 25));
        rebuildKeyboard();
        return keyboard;
    }

    @Override
    public void onStartInputView(EditorInfo info, boolean restarting) {
        super.onStartInputView(info, restarting);
        int inputClass = info == null ? InputType.TYPE_CLASS_TEXT
                : info.inputType & InputType.TYPE_MASK_CLASS;
        boolean numeric = inputClass == InputType.TYPE_CLASS_NUMBER
                || inputClass == InputType.TYPE_CLASS_PHONE
                || inputClass == InputType.TYPE_CLASS_DATETIME;
        model.reset(numeric);
        if (keyboard != null) rebuildKeyboard();
        KeyboardEventDispatcher.attach(this);
    }

    @Override
    public void onFinishInputView(boolean finishingInput) {
        KeyboardEventDispatcher.detach(this);
        super.onFinishInputView(finishingInput);
    }

    @Override
    public void onDestroy() {
        KeyboardEventDispatcher.detach(this);
        super.onDestroy();
    }

    @Override
    public boolean onEvaluateFullscreenMode() {
        return false;
    }

    @Override
    public boolean onKeyDown(int keyCode, KeyEvent event) {
        if (handleHardwareKey(event)) return true;
        return super.onKeyDown(keyCode, event);
    }

    @Override
    public boolean onKeyUp(int keyCode, KeyEvent event) {
        if (handleHardwareKey(event)) return true;
        return super.onKeyUp(keyCode, event);
    }

    boolean handleHardwareKey(KeyEvent event) {
        if (!isInputViewShown() || event == null) return false;
        int keyCode = event.getKeyCode();
        if (event.getAction() == KeyEvent.ACTION_UP) return isKeyboardKey(keyCode);
        if (event.getAction() != KeyEvent.ACTION_DOWN) return false;
        switch (keyCode) {
            case KeyEvent.KEYCODE_DPAD_LEFT:
                model.move(-1, 0);
                refreshSelection();
                return true;
            case KeyEvent.KEYCODE_DPAD_RIGHT:
                model.move(1, 0);
                refreshSelection();
                return true;
            case KeyEvent.KEYCODE_DPAD_UP:
                model.move(0, -1);
                refreshSelection();
                return true;
            case KeyEvent.KEYCODE_DPAD_DOWN:
                model.move(0, 1);
                refreshSelection();
                return true;
            case KeyEvent.KEYCODE_DPAD_CENTER:
            case KeyEvent.KEYCODE_ENTER:
            case KeyEvent.KEYCODE_CAMERA:
                if (event.getRepeatCount() == 0) activateSelectedKey();
                return true;
            default:
                return false;
        }
    }

    private boolean isKeyboardKey(int keyCode) {
        return keyCode == KeyEvent.KEYCODE_DPAD_LEFT
                || keyCode == KeyEvent.KEYCODE_DPAD_RIGHT
                || keyCode == KeyEvent.KEYCODE_DPAD_UP
                || keyCode == KeyEvent.KEYCODE_DPAD_DOWN
                || keyCode == KeyEvent.KEYCODE_DPAD_CENTER
                || keyCode == KeyEvent.KEYCODE_ENTER
                || keyCode == KeyEvent.KEYCODE_CAMERA;
    }

    private void rebuildKeyboard() {
        keyboard.removeAllViews();
        keyViews.clear();
        for (int row = 0; row < model.rowCount(); row++) {
            LinearLayout rowView = new LinearLayout(this);
            rowView.setOrientation(LinearLayout.HORIZONTAL);
            rowView.setWeightSum(model.rowWidth(row));
            List<KeyView> views = new ArrayList<>();
            for (int column = 0; column < model.columnCount(row); column++) {
                KeyView keyView = createKeyView(row, column);
                rowView.addView(keyView.root, new LinearLayout.LayoutParams(
                        0, LinearLayout.LayoutParams.MATCH_PARENT,
                        model.keyAt(row, column).widthUnits));
                views.add(keyView);
            }
            keyboard.addView(rowView, new LinearLayout.LayoutParams(
                    LinearLayout.LayoutParams.MATCH_PARENT, dp(KEY_HEIGHT_DP)));
            keyViews.add(views);
        }
        refreshSelection();
    }

    private KeyView createKeyView(final int row, final int column) {
        FrameLayout root = new FrameLayout(this);
        root.setFocusable(false);
        root.setOnClickListener(ignored -> {
            int vertical = row - model.selectedRow();
            model.move(0, vertical);
            model.move(column - model.selectedColumn(), 0);
            activateSelectedKey();
        });

        TextView label = new TextView(this);
        label.setGravity(Gravity.CENTER);
        label.setIncludeFontPadding(false);
        label.setSingleLine(true);
        label.setPadding(0, 0, 0, 0);
        root.addView(label, new FrameLayout.LayoutParams(
                FrameLayout.LayoutParams.MATCH_PARENT, FrameLayout.LayoutParams.MATCH_PARENT));

        ImageView icon = new ImageView(this);
        icon.setScaleType(ImageView.ScaleType.CENTER_INSIDE);
        FrameLayout.LayoutParams iconParams = new FrameLayout.LayoutParams(
                dp(32), dp(32), Gravity.CENTER);
        root.addView(icon, iconParams);
        return new KeyView(root, label, icon);
    }

    private void refreshSelection() {
        for (int row = 0; row < keyViews.size(); row++) {
            for (int column = 0; column < keyViews.get(row).size(); column++) {
                KeyView view = keyViews.get(row).get(column);
                String label = model.displayLabel(row, column);
                KeyboardModel.Key key = model.keyAt(row, column);
                boolean selected = row == model.selectedRow() && column == model.selectedColumn();
                applyKeyContent(view, key, label, selected);
                view.root.setBackground(keyBackground(key.action, selected));
            }
        }
    }

    private void applyKeyContent(KeyView view, KeyboardModel.Key key, String label,
            boolean selected) {
        boolean function = isFunctionKey(key.action);
        int contentColor = selected ? Color.WHITE
                : function ? FUNCTION_TEXT_COLOR : CHARACTER_TEXT_COLOR;
        int iconResource = 0;
        if (key.action == KeyboardModel.Action.SHIFT) {
            iconResource = R.drawable.ic_keyboard_capslock;
        } else if (key.action == KeyboardModel.Action.DELETE) {
            iconResource = R.drawable.ic_delete;
        }

        if (iconResource != 0) {
            Drawable icon = getDrawable(iconResource).mutate();
            icon.setColorFilter(contentColor, PorterDuff.Mode.SRC_IN);
            view.icon.setImageDrawable(icon);
            view.icon.setVisibility(View.VISIBLE);
            view.label.setVisibility(View.GONE);
        } else {
            view.icon.setImageDrawable(null);
            view.icon.setVisibility(View.GONE);
            view.label.setVisibility(View.VISIBLE);
            view.label.setText(label);
        }
        view.label.setTextColor(contentColor);
        view.label.setTextSize(TypedValue.COMPLEX_UNIT_SP, labelSize(key, label));
        view.label.setTypeface(Typeface.DEFAULT, function ? Typeface.BOLD : Typeface.NORMAL);
    }

    private void activateSelectedKey() {
        KeyboardModel.Result result = model.activate();
        InputConnection connection = getCurrentInputConnection();
        if (connection == null) return;
        switch (result.action) {
            case TEXT:
                connection.commitText(result.text, 1);
                break;
            case SPACE:
                connection.commitText(" ", 1);
                break;
            case DELETE:
                connection.deleteSurroundingText(1, 0);
                break;
            case ENTER:
                performEnter(connection);
                break;
            case SHIFT:
                refreshSelection();
                break;
            case MODE:
                rebuildKeyboard();
                break;
            default:
                break;
        }
    }

    private void performEnter(InputConnection connection) {
        EditorInfo info = getCurrentInputEditorInfo();
        int action = info == null ? EditorInfo.IME_ACTION_NONE : info.imeOptions & EditorInfo.IME_MASK_ACTION;
        if (action != EditorInfo.IME_ACTION_NONE && action != EditorInfo.IME_ACTION_UNSPECIFIED) {
            connection.performEditorAction(action);
        } else {
            connection.sendKeyEvent(new KeyEvent(KeyEvent.ACTION_DOWN, KeyEvent.KEYCODE_ENTER));
            connection.sendKeyEvent(new KeyEvent(KeyEvent.ACTION_UP, KeyEvent.KEYCODE_ENTER));
        }
    }

    private GradientDrawable keyBackground(KeyboardModel.Action action, boolean selected) {
        boolean function = isFunctionKey(action);
        GradientDrawable drawable = new GradientDrawable();
        drawable.setColor(selected
                ? function ? SELECTED_FUNCTION_COLOR : SELECTED_COLOR
                : function ? FUNCTION_COLOR : CHARACTER_COLOR);
        drawable.setStroke(dp(selected ? 2 : 1), selected ? Color.WHITE : BORDER_COLOR);
        drawable.setCornerRadius(dp(2));
        return drawable;
    }

    private boolean isFunctionKey(KeyboardModel.Action action) {
        return action != KeyboardModel.Action.TEXT;
    }

    private float labelSize(KeyboardModel.Key key, String label) {
        if (key.action == KeyboardModel.Action.TEXT) return 23f;
        return label.length() > 3 ? 12f : 15f;
    }

    private int dp(int value) {
        return Math.round(value * getResources().getDisplayMetrics().density);
    }
}
