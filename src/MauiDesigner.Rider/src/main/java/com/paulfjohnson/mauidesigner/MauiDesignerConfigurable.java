package com.paulfjohnson.mauidesigner;

import com.intellij.openapi.options.Configurable;
import org.jetbrains.annotations.Nls;
import org.jetbrains.annotations.Nullable;

import javax.swing.BoxLayout;
import javax.swing.JCheckBox;
import javax.swing.JComponent;
import javax.swing.JLabel;
import javax.swing.JPanel;
import java.awt.BorderLayout;

/** Settings page for MAUI Designer under Settings | Tools | MAUI Designer. */
public final class MauiDesignerConfigurable implements Configurable {
    private JCheckBox openDesignerCheckBox;
    private JCheckBox openPlainXamlCheckBox;

    @Override
    public @Nls(capitalization = Nls.Capitalization.Title) String getDisplayName() {
        return "MAUI Designer";
    }

    @Override
    public @Nullable JComponent createComponent() {
        JPanel panel = new JPanel();
        panel.setLayout(new BoxLayout(panel, BoxLayout.Y_AXIS));

        openDesignerCheckBox = new JCheckBox("Show designer when a XAML file is selected");
        openDesignerCheckBox.setToolTipText("Open the MAUI Designer when a .xaml file is selected.");
        panel.add(openDesignerCheckBox);

        openPlainXamlCheckBox = new JCheckBox("Open plain XAML file");
        openPlainXamlCheckBox.setToolTipText("Open the XAML document first, then the designer.");
        panel.add(openPlainXamlCheckBox);

        JLabel orderNote = new JLabel("The order is XAML then designer.");
        panel.add(orderNote);

        JPanel wrapper = new JPanel(new BorderLayout());
        wrapper.add(panel, BorderLayout.NORTH);
        return wrapper;
    }

    @Override
    public boolean isModified() {
        MauiDesignerSettings settings = MauiDesignerSettings.getInstance();
        return (openDesignerCheckBox != null && openDesignerCheckBox.isSelected() != settings.openDesignerOnXamlSelection)
            || (openPlainXamlCheckBox != null && openPlainXamlCheckBox.isSelected() != settings.openPlainXamlFile);
    }

    @Override
    public void apply() {
        MauiDesignerSettings settings = MauiDesignerSettings.getInstance();
        if (openDesignerCheckBox != null) {
            settings.openDesignerOnXamlSelection = openDesignerCheckBox.isSelected();
        }
        if (openPlainXamlCheckBox != null) {
            settings.openPlainXamlFile = openPlainXamlCheckBox.isSelected();
        }
    }

    @Override
    public void reset() {
        MauiDesignerSettings settings = MauiDesignerSettings.getInstance();
        if (openDesignerCheckBox != null) {
            openDesignerCheckBox.setSelected(settings.openDesignerOnXamlSelection);
        }
        if (openPlainXamlCheckBox != null) {
            openPlainXamlCheckBox.setSelected(settings.openPlainXamlFile);
        }
    }
}
