package net.elfradio.d22settings;

import android.content.Intent;
import android.os.Bundle;
import android.widget.Toast;

public final class CallWhitelistEntryActivity extends BaseListActivity {
    static final String EXTRA_INDEX = "index";
    private int index;
    private CallWhitelistConfig config;

    @Override
    protected void onCreate(Bundle state) {
        index = getIntent().getIntExtra(EXTRA_INDEX, -1);
        config = CallWhitelistStore.read(this);
        if (index < 0 || index >= config.numbers.size()) {
            finish();
            return;
        }
        super.onCreate(state);
    }

    @Override protected String getScreenTitle() { return getString(R.string.title_number_actions); }
    @Override protected int getRowCount() { return 3; }

    @Override
    protected String getRowTitle(int position) {
        if (position == 0) return getString(R.string.edit_number);
        if (position == 1) return getString(R.string.delete_number);
        return getString(R.string.cancel);
    }

    @Override protected String getRowValue(int position) { return position < 2 ? ">" : ""; }

    @Override
    protected void onRowActivated(int position) {
        if (position == 0) {
            Intent intent = new Intent(this, CallWhitelistNumberActivity.class);
            intent.putExtra(CallWhitelistNumberActivity.EXTRA_INDEX, index);
            startActivityForResult(intent, 1);
        } else if (position == 1) {
            try {
                if (!CallWhitelistStore.write(this, config.withoutNumber(index))) {
                    throw new SecurityException();
                }
                setResult(RESULT_OK);
                finish();
            } catch (SecurityException error) {
                Toast.makeText(this, R.string.save_failed, Toast.LENGTH_LONG).show();
            }
        } else {
            finish();
        }
    }

    @Override
    protected void onActivityResult(int requestCode, int resultCode, Intent data) {
        super.onActivityResult(requestCode, resultCode, data);
        if (resultCode == RESULT_OK) {
            setResult(RESULT_OK);
            finish();
        }
    }
}
