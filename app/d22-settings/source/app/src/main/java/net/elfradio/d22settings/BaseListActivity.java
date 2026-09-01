package net.elfradio.d22settings;

import android.app.Activity;
import android.graphics.Color;
import android.graphics.drawable.ColorDrawable;
import android.os.Bundle;
import android.util.TypedValue;
import android.view.KeyEvent;
import android.view.View;
import android.view.ViewGroup;
import android.widget.BaseAdapter;
import android.widget.LinearLayout;
import android.widget.ListView;
import android.widget.TextView;

abstract class BaseListActivity extends Activity {
    ListView listView;
    RowAdapter adapter;
    private int cursorPosition;

    @Override
    protected void onCreate(Bundle state) {
        super.onCreate(state);
        LinearLayout root = new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        root.setBackgroundColor(Color.rgb(238, 243, 245));

        TextView title = new TextView(this);
        title.setText(getScreenTitle());
        title.setTextColor(Color.WHITE);
        title.setTextSize(22);
        title.setGravity(android.view.Gravity.CENTER_VERTICAL);
        title.setPadding(dp(12), 0, dp(8), 0);
        title.setBackgroundColor(Color.rgb(23, 74, 91));
        fitSingleLine(title, 22, getResources().getDisplayMetrics().widthPixels - dp(24));
        root.addView(title, new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, dp(45)));

        listView = new ListView(this);
        listView.setChoiceMode(ListView.CHOICE_MODE_SINGLE);
        listView.setDivider(new ColorDrawable(Color.rgb(190, 200, 204)));
        listView.setDividerHeight(1);
        listView.setSelector(new ColorDrawable(Color.TRANSPARENT));
        listView.setFocusable(true);
        listView.setItemsCanFocus(false);
        adapter = new RowAdapter();
        listView.setAdapter(adapter);
        listView.setOnItemClickListener((parent, view, position, id) -> {
            cursorPosition = position;
            refreshRows();
            onRowActivated(position);
        });
        root.addView(listView, new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, 0, 1));
        setContentView(root);

        cursorPosition = 0;
        listView.setSelection(cursorPosition);
        listView.requestFocus();
    }

    abstract String getScreenTitle();
    abstract int getRowCount();
    abstract String getRowTitle(int position);
    abstract String getRowValue(int position);
    abstract void onRowActivated(int position);

    float getRowTitleTextSize(int position) { return 19; }
    int getRowValueWidth(int position) { return 92; }

    void refreshRows() {
        int count = getRowCount();
        if (count == 0) {
            cursorPosition = 0;
        } else if (cursorPosition >= count) {
            cursorPosition = count - 1;
        }
        adapter.notifyDataSetChanged();
        listView.setSelection(cursorPosition);
    }

    int selectedPosition() {
        return cursorPosition;
    }

    @Override
    public boolean dispatchKeyEvent(KeyEvent event) {
        int keyCode = event.getKeyCode();
        if (keyCode == KeyEvent.KEYCODE_DPAD_UP
                || keyCode == KeyEvent.KEYCODE_DPAD_DOWN
                || keyCode == KeyEvent.KEYCODE_CAMERA
                || keyCode == KeyEvent.KEYCODE_DPAD_CENTER
                || keyCode == KeyEvent.KEYCODE_ENTER) {
            if (event.getAction() != KeyEvent.ACTION_UP) {
                return true;
            }
            if (keyCode == KeyEvent.KEYCODE_DPAD_UP) {
                moveCursor(-1);
            } else if (keyCode == KeyEvent.KEYCODE_DPAD_DOWN) {
                moveCursor(1);
            } else {
                onRowActivated(selectedPosition());
            }
            return true;
        }
        return super.dispatchKeyEvent(event);
    }

    private void moveCursor(int delta) {
        int count = getRowCount();
        if (count == 0) return;
        cursorPosition = Math.max(0, Math.min(count - 1, cursorPosition + delta));
        listView.setSelection(cursorPosition);
        refreshRows();
    }

    int dp(int value) {
        return Math.round(value * getResources().getDisplayMetrics().density);
    }

    private final class RowAdapter extends BaseAdapter {
        @Override public int getCount() { return getRowCount(); }
        @Override public Object getItem(int position) { return position; }
        @Override public long getItemId(int position) { return position; }

        @Override
        public View getView(int position, View convertView, ViewGroup parent) {
            LinearLayout row;
            TextView title;
            TextView value;
            if (convertView == null) {
                row = new LinearLayout(BaseListActivity.this);
                row.setOrientation(LinearLayout.HORIZONTAL);
                row.setGravity(android.view.Gravity.CENTER_VERTICAL);
                row.setPadding(dp(12), 0, dp(10), 0);
                title = new TextView(BaseListActivity.this);
                title.setTextSize(19);
                title.setTextColor(Color.rgb(25, 35, 40));
                title.setSingleLine(true);
                row.addView(title, new LinearLayout.LayoutParams(0, dp(54), 1));

                value = new TextView(BaseListActivity.this);
                value.setTextSize(16);
                value.setTextColor(Color.rgb(0, 91, 83));
                value.setGravity(android.view.Gravity.CENTER_VERTICAL | android.view.Gravity.END);
                value.setSingleLine(true);
                row.addView(value, new LinearLayout.LayoutParams(dp(92), dp(54)));
                row.setTag(new TextView[]{title, value});
            } else {
                row = (LinearLayout) convertView;
                TextView[] views = (TextView[]) row.getTag();
                title = views[0];
                value = views[1];
            }
            title.setText(getRowTitle(position));
            value.setText(getRowValue(position));
            LinearLayout.LayoutParams valueParams = (LinearLayout.LayoutParams) value.getLayoutParams();
            valueParams.width = dp(getRowValueWidth(position));
            value.setLayoutParams(valueParams);
            int titleWidth = getResources().getDisplayMetrics().widthPixels
                    - dp(22) - valueParams.width;
            fitSingleLine(title, getRowTitleTextSize(position), titleWidth);
            fitSingleLine(value, 16, Math.max(dp(20), valueParams.width - dp(4)));
            boolean selected = position == selectedPosition();
            row.setBackgroundColor(selected ? Color.rgb(0, 121, 107) : Color.WHITE);
            title.setTextColor(selected ? Color.WHITE : Color.rgb(25, 35, 40));
            value.setTextColor(selected ? Color.WHITE : Color.rgb(0, 91, 83));
            return row;
        }
    }

    private void fitSingleLine(TextView view, float maximumSp, int availablePx) {
        float scaledDensity = getResources().getDisplayMetrics().scaledDensity;
        float textSizePx = maximumSp * scaledDensity;
        view.setTextSize(TypedValue.COMPLEX_UNIT_PX, textSizePx);
        float measured = view.getPaint().measureText(view.getText().toString());
        if (measured > availablePx && measured > 0) {
            float fittedPx = Math.max(10 * scaledDensity, textSizePx * availablePx / measured);
            view.setTextSize(TypedValue.COMPLEX_UNIT_PX, fittedPx);
        }
    }
}
