package net.elfradio.d22settings;

import android.content.ComponentName;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.content.pm.ResolveInfo;
import android.os.Bundle;

import java.text.Collator;
import java.util.ArrayList;
import java.util.Collections;
import java.util.List;
import java.util.Locale;

public final class AppPickerActivity extends BaseListActivity {
    static final String EXTRA_COMPONENT = "component";
    private final List<AppEntry> entries = new ArrayList<>();

    @Override
    protected void onCreate(Bundle state) {
        loadApps();
        super.onCreate(state);
    }

    @Override protected String getScreenTitle() { return getString(R.string.title_apps); }
    @Override protected int getRowCount() { return entries.size() + 1; }

    @Override
    protected String getRowTitle(int position) {
        return position == 0 ? getString(R.string.disabled) : entries.get(position - 1).label;
    }

    @Override
    protected String getRowValue(int position) {
        return position == 0 ? "" : ">";
    }

    @Override
    protected void onRowActivated(int position) {
        Intent result = new Intent();
        if (position > 0) {
            result.putExtra(EXTRA_COMPONENT, entries.get(position - 1).component.flattenToString());
        }
        setResult(RESULT_OK, result);
        finish();
    }

    private void loadApps() {
        PackageManager pm = getPackageManager();
        Intent query = new Intent(Intent.ACTION_MAIN).addCategory(Intent.CATEGORY_LAUNCHER);
        List<ResolveInfo> results = pm.queryIntentActivities(query, 0);
        for (ResolveInfo info : results) {
            if (getPackageName().equals(info.activityInfo.packageName)) continue;
            entries.add(new AppEntry(info.loadLabel(pm).toString(),
                    new ComponentName(info.activityInfo.packageName, info.activityInfo.name)));
        }
        Collator collator = Collator.getInstance(Locale.getDefault());
        Collections.sort(entries, (left, right) -> collator.compare(left.label, right.label));
    }

    private static final class AppEntry {
        final String label;
        final ComponentName component;

        AppEntry(String label, ComponentName component) {
            this.label = label;
            this.component = component;
        }
    }
}
