package net.elfradio.d22settings;

import android.app.Activity;
import android.graphics.Color;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.os.Bundle;
import android.text.TextUtils;
import android.text.InputType;
import android.util.TypedValue;
import android.view.Gravity;
import android.view.KeyEvent;
import android.view.View;
import android.view.ViewGroup;
import android.widget.EditText;
import android.widget.LinearLayout;
import android.widget.TextView;
import android.widget.Toast;

public final class CallWhitelistNumberActivity extends Activity {
    static final String EXTRA_INDEX = "index";
    private static final int COLUMN_COUNT = 5;
    private static final String[] KEYS = {
            "1", "2", "3", "4", "5",
            "6", "7", "8", "9", "0",
            "SAVE", "DELETE"
    };

    private final StringBuilder countryCode = new StringBuilder();
    private final StringBuilder phoneNumber = new StringBuilder();
    private final TextView[] keyViews = new TextView[KEYS.length];
    private EditText countryView;
    private EditText phoneView;
    private int index;
    private int selectedKey;
    private boolean editingCountry = true;
    private boolean fieldNavigation = true;

    @Override
    protected void onCreate(Bundle state) {
        super.onCreate(state);
        index = getIntent().getIntExtra(EXTRA_INDEX, -1);
        CallWhitelistConfig config = CallWhitelistStore.read(this);
        if (index >= 0 && index < config.numbers.size()) {
            String[] fields = CallWhitelistCodec.splitNumber(config.numbers.get(index));
            countryCode.append(fields[0]);
            phoneNumber.append(fields[1]);
            editingCountry = countryCode.length() == 0;
        }

        LinearLayout root = new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        root.setBackgroundColor(Color.rgb(238, 243, 245));

        TextView title = new TextView(this);
        title.setText(index < 0 ? R.string.title_add_number : R.string.title_edit_number);
        title.setTextColor(Color.WHITE);
        title.setTextSize(20);
        title.setGravity(Gravity.CENTER_VERTICAL);
        title.setPadding(dp(10), 0, dp(8), 0);
        title.setBackgroundColor(Color.rgb(23, 74, 91));
        fitSingleLine(title, 20, getResources().getDisplayMetrics().widthPixels - dp(20));
        root.addView(title, new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, dp(40)));

        TextView example = new TextView(this);
        example.setText(R.string.number_example);
        example.setTextColor(Color.rgb(70, 82, 88));
        example.setTextSize(14);
        example.setGravity(Gravity.CENTER);
        example.setSingleLine(true);
        fitSingleLine(example, 14, getResources().getDisplayMetrics().widthPixels - dp(12));
        root.addView(example, new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, dp(24)));

        LinearLayout fields = new LinearLayout(this);
        fields.setOrientation(LinearLayout.HORIZONTAL);
        fields.setGravity(Gravity.TOP);
        fields.setPadding(dp(6), dp(10), dp(6), dp(2));

        TextView plus = fixedSymbol("+");
        fields.addView(plus, new LinearLayout.LayoutParams(dp(18), dp(42)));

        countryView = numberField();
        fields.addView(fieldColumn(R.string.country_code_label, countryView),
                new LinearLayout.LayoutParams(dp(62), dp(72)));

        TextView separator = fixedSymbol("-");
        fields.addView(separator, new LinearLayout.LayoutParams(dp(16), dp(42)));

        phoneView = numberField();
        fields.addView(fieldColumn(R.string.phone_number_label, phoneView),
                new LinearLayout.LayoutParams(0, dp(72), 1));
        root.addView(fields, new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, dp(84)));

        View spacer = new View(this);
        root.addView(spacer, new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, 0, 1));

        LinearLayout keypad = new LinearLayout(this);
        keypad.setOrientation(LinearLayout.VERTICAL);
        keypad.setPadding(dp(2), dp(2), dp(2), dp(2));
        keypad.addView(keyRow(0, 5), weightedRow());
        keypad.addView(keyRow(5, 10), weightedRow());
        keypad.addView(keyRow(10, 12), weightedRow());
        root.addView(keypad, new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, dp(126)));

        setContentView(root);
        render();
    }

    @Override
    public boolean dispatchKeyEvent(KeyEvent event) {
        int code = event.getKeyCode();
        if (code != KeyEvent.KEYCODE_DPAD_LEFT && code != KeyEvent.KEYCODE_DPAD_RIGHT
                && code != KeyEvent.KEYCODE_DPAD_UP && code != KeyEvent.KEYCODE_DPAD_DOWN
                && code != KeyEvent.KEYCODE_CAMERA && code != KeyEvent.KEYCODE_DPAD_CENTER
                && code != KeyEvent.KEYCODE_ENTER) {
            return super.dispatchKeyEvent(event);
        }
        if (event.getAction() != KeyEvent.ACTION_UP) return true;

        if (fieldNavigation) {
            if (code == KeyEvent.KEYCODE_DPAD_LEFT) {
                editingCountry = true;
            } else if (code == KeyEvent.KEYCODE_DPAD_RIGHT) {
                editingCountry = false;
            } else if (code == KeyEvent.KEYCODE_DPAD_UP) {
                fieldNavigation = false;
                selectedKey = editingCountry ? 10 : 11;
            } else {
                fieldNavigation = false;
                selectedKey = 0;
            }
        } else {
            moveOrActivateKey(code);
        }
        render();
        return true;
    }

    private void moveOrActivateKey(int code) {
        if (code == KeyEvent.KEYCODE_CAMERA || code == KeyEvent.KEYCODE_DPAD_CENTER
                || code == KeyEvent.KEYCODE_ENTER) {
            activateKey(KEYS[selectedKey]);
            return;
        }
        int row = keyRowFor(selectedKey);
        int column = row < 2 ? selectedKey % COLUMN_COUNT : selectedKey - 10;
        if (code == KeyEvent.KEYCODE_DPAD_LEFT) {
            int columns = row < 2 ? COLUMN_COUNT : 2;
            column = (column + columns - 1) % columns;
            selectedKey = row < 2 ? row * COLUMN_COUNT + column : 10 + column;
        } else if (code == KeyEvent.KEYCODE_DPAD_RIGHT) {
            int columns = row < 2 ? COLUMN_COUNT : 2;
            column = (column + 1) % columns;
            selectedKey = row < 2 ? row * COLUMN_COUNT + column : 10 + column;
        } else if (code == KeyEvent.KEYCODE_DPAD_UP) {
            if (row == 0) {
                fieldNavigation = true;
            } else if (row == 1) {
                selectedKey -= COLUMN_COUNT;
            } else {
                selectedKey = column == 0 ? 6 : 8;
            }
        } else if (code == KeyEvent.KEYCODE_DPAD_DOWN) {
            if (row == 0) {
                selectedKey += COLUMN_COUNT;
            } else if (row == 1) {
                selectedKey = column < 3 ? 10 : 11;
            } else {
                fieldNavigation = true;
            }
        }
    }

    private int keyRowFor(int position) {
        if (position < 5) return 0;
        if (position < 10) return 1;
        return 2;
    }

    private String keyLabel(String key) {
        if ("SAVE".equals(key)) return getString(R.string.save_number);
        if ("DELETE".equals(key)) return getString(R.string.keypad_delete);
        return key;
    }

    private void activateKey(String key) {
        if ("SAVE".equals(key)) {
            save();
        } else if ("DELETE".equals(key)) {
            StringBuilder active = activeNumber();
            if (active.length() > 0) active.deleteCharAt(active.length() - 1);
        } else {
            activeNumber().append(key);
        }
    }

    private void render() {
        renderField(countryView, countryCode, editingCountry);
        renderField(phoneView, phoneNumber, !editingCountry);
        for (int position = 0; position < keyViews.length; position++) {
            boolean selected = !fieldNavigation && position == selectedKey;
            keyViews[position].setTextColor(selected ? Color.WHITE : Color.rgb(25, 35, 40));
            keyViews[position].setBackground(keyBackground(selected));
        }
    }

    private void save() {
        String normalized = CallWhitelistCodec.formatNumber(
                countryCode.toString(), phoneNumber.toString());
        if (normalized == null) {
            Toast.makeText(this, countryCode.length() == 0 || phoneNumber.length() == 0
                    ? R.string.number_empty : R.string.number_invalid, Toast.LENGTH_SHORT).show();
            return;
        }
        CallWhitelistConfig config = CallWhitelistStore.read(this);
        if (CallWhitelistCodec.containsOther(config.numbers, normalized, index)) {
            Toast.makeText(this, R.string.number_exists, Toast.LENGTH_SHORT).show();
            return;
        }
        CallWhitelistConfig updated = index < 0
                ? config.withAddedNumber(normalized)
                : config.withReplacedNumber(index, normalized);
        try {
            if (!CallWhitelistStore.write(this, updated)) throw new SecurityException();
            setResult(RESULT_OK);
            finish();
        } catch (SecurityException error) {
            Toast.makeText(this, R.string.save_failed, Toast.LENGTH_LONG).show();
        }
    }

    private TextView fixedSymbol(String value) {
        TextView view = new TextView(this);
        view.setText(value);
        view.setTextColor(Color.rgb(25, 35, 40));
        view.setTextSize(23);
        view.setTypeface(Typeface.DEFAULT, Typeface.BOLD);
        view.setGravity(Gravity.CENTER);
        return view;
    }

    private EditText numberField() {
        EditText view = new EditText(this);
        view.setGravity(Gravity.CENTER_VERTICAL);
        view.setTypeface(Typeface.MONOSPACE, Typeface.BOLD);
        view.setSingleLine(true);
        view.setInputType(InputType.TYPE_CLASS_NUMBER);
        view.setShowSoftInputOnFocus(false);
        view.setSelectAllOnFocus(false);
        view.setHorizontallyScrolling(true);
        view.setPadding(dp(6), 0, dp(6), 0);
        view.setTextColor(Color.rgb(25, 35, 40));
        view.setHintTextColor(Color.rgb(112, 124, 130));
        view.setTextSize(18);
        return view;
    }

    private LinearLayout fieldColumn(int labelResource, EditText field) {
        LinearLayout column = new LinearLayout(this);
        column.setOrientation(LinearLayout.VERTICAL);

        TextView label = new TextView(this);
        label.setText(labelResource);
        label.setTextColor(Color.rgb(70, 82, 88));
        label.setTextSize(11);
        label.setGravity(Gravity.CENTER);
        label.setMaxLines(2);
        label.setLineSpacing(0, 1);
        column.addView(field, new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, dp(42)));
        column.addView(label, new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, dp(30)));
        return column;
    }

    private LinearLayout keyRow(int start, int end) {
        LinearLayout row = new LinearLayout(this);
        row.setOrientation(LinearLayout.HORIZONTAL);
        for (int position = start; position < end; position++) {
            TextView key = new TextView(this);
            key.setText(keyLabel(KEYS[position]));
            key.setTextSize(position < 10 ? 21 : 14);
            key.setTypeface(Typeface.DEFAULT, Typeface.BOLD);
            key.setGravity(Gravity.CENTER);
            key.setSingleLine(true);
            LinearLayout.LayoutParams params = new LinearLayout.LayoutParams(
                    0, ViewGroup.LayoutParams.MATCH_PARENT, 1);
            params.setMargins(dp(1), dp(1), dp(1), dp(1));
            row.addView(key, params);
            keyViews[position] = key;
        }
        return row;
    }

    private LinearLayout.LayoutParams weightedRow() {
        return new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, 0, 1);
    }

    private StringBuilder activeNumber() {
        return editingCountry ? countryCode : phoneNumber;
    }

    private void renderField(EditText view, StringBuilder value, boolean active) {
        String text = value.toString();
        if (!TextUtils.equals(view.getText(), text)) view.setText(text);
        view.setHint(null);
        view.setBackground(fieldBackground(active));
        view.setCursorVisible(active);
        if (active) {
            view.requestFocus();
            view.setSelection(view.length());
        }
    }

    private GradientDrawable fieldBackground(boolean active) {
        GradientDrawable drawable = new GradientDrawable();
        drawable.setColor(Color.WHITE);
        drawable.setCornerRadius(dp(2));
        drawable.setStroke(dp(active ? 2 : 1), active
                ? Color.rgb(0, 121, 107) : Color.rgb(112, 124, 130));
        return drawable;
    }

    private GradientDrawable keyBackground(boolean selected) {
        GradientDrawable drawable = new GradientDrawable();
        drawable.setColor(selected ? Color.rgb(0, 121, 107) : Color.rgb(216, 225, 228));
        drawable.setStroke(dp(1), selected
                ? Color.rgb(0, 94, 84) : Color.rgb(196, 207, 211));
        return drawable;
    }

    private int dp(int value) {
        return Math.round(value * getResources().getDisplayMetrics().density);
    }

    private void fitSingleLine(TextView view, float maximumSp, int availablePx) {
        float scaledDensity = getResources().getDisplayMetrics().scaledDensity;
        float textSizePx = maximumSp * scaledDensity;
        view.setTextSize(TypedValue.COMPLEX_UNIT_PX, textSizePx);
        float measured = view.getPaint().measureText(view.getText().toString());
        if (measured > availablePx && measured > 0) {
            view.setTextSize(TypedValue.COMPLEX_UNIT_PX,
                    Math.max(11 * scaledDensity, textSizePx * availablePx / measured));
        }
    }
}
