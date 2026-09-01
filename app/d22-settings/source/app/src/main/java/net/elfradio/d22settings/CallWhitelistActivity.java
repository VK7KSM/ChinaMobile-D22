package net.elfradio.d22settings;

import android.content.Intent;
import android.os.Bundle;
import android.view.KeyEvent;
import android.widget.Toast;

public final class CallWhitelistActivity extends BaseListActivity {
    private static final int EDIT_NUMBER = 200;
    private CallWhitelistConfig config;

    @Override
    protected void onCreate(Bundle state) {
        config = CallWhitelistStore.read(this);
        super.onCreate(state);
    }

    @Override protected String getScreenTitle() { return getString(R.string.title_call_whitelist); }
    @Override protected int getRowCount() { return config.numbers.size() + 2; }

    @Override
    protected String getRowTitle(int position) {
        if (position == 0) return getString(R.string.whitelist_filter);
        if (position == 1) return getString(R.string.add_number);
        return config.numbers.get(position - 2);
    }

    @Override
    protected String getRowValue(int position) {
        if (position == 0) return getString(config.enabled ? R.string.enabled : R.string.off);
        return ">";
    }

    @Override float getRowTitleTextSize(int position) { return position >= 2 ? 17 : 19; }
    @Override int getRowValueWidth(int position) { return position >= 2 ? 24 : 92; }

    @Override
    protected void onRowActivated(int position) {
        if (position == 0) {
            save(config.withEnabled(!config.enabled));
        } else if (position == 1) {
            editNumber(-1);
        } else {
            Intent intent = new Intent(this, CallWhitelistEntryActivity.class);
            intent.putExtra(CallWhitelistEntryActivity.EXTRA_INDEX, position - 2);
            startActivityForResult(intent, EDIT_NUMBER);
        }
    }

    @Override
    public boolean dispatchKeyEvent(KeyEvent event) {
        int code = event.getKeyCode();
        if ((code == KeyEvent.KEYCODE_DPAD_LEFT || code == KeyEvent.KEYCODE_DPAD_RIGHT)
                && selectedPosition() == 0) {
            if (event.getAction() == KeyEvent.ACTION_UP) {
                save(config.withEnabled(!config.enabled));
            }
            return true;
        }
        return super.dispatchKeyEvent(event);
    }

    @Override
    protected void onActivityResult(int requestCode, int resultCode, Intent data) {
        super.onActivityResult(requestCode, resultCode, data);
        config = CallWhitelistStore.read(this);
        refreshRows();
    }

    private void editNumber(int index) {
        Intent intent = new Intent(this, CallWhitelistNumberActivity.class);
        intent.putExtra(CallWhitelistNumberActivity.EXTRA_INDEX, index);
        startActivityForResult(intent, EDIT_NUMBER);
    }

    private void save(CallWhitelistConfig value) {
        try {
            if (!CallWhitelistStore.write(this, value)) throw new SecurityException();
            config = value;
            refreshRows();
        } catch (SecurityException error) {
            Toast.makeText(this, R.string.save_failed, Toast.LENGTH_LONG).show();
        }
    }
}
