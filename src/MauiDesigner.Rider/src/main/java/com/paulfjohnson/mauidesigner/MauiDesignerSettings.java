package com.paulfjohnson.mauidesigner;

import com.intellij.openapi.application.ApplicationManager;
import com.intellij.openapi.components.PersistentStateComponent;
import com.intellij.openapi.components.State;
import com.intellij.openapi.components.Storage;
import com.intellij.util.xmlb.XmlSerializerUtil;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

/** Persistent settings for the MAUI Designer plugin. */
@State(name = "MauiDesignerSettings", storages = @Storage("mauiDesigner.xml"))
public final class MauiDesignerSettings implements PersistentStateComponent<MauiDesignerSettings> {
    public boolean openDesignerOnXamlSelection = true;
    public boolean openPlainXamlFile = true;

    public static MauiDesignerSettings getInstance() {
        return ApplicationManager.getApplication().getService(MauiDesignerSettings.class);
    }

    @Override
    public @Nullable MauiDesignerSettings getState() {
        return this;
    }

    @Override
    public void loadState(@NotNull MauiDesignerSettings state) {
        XmlSerializerUtil.copyBean(state, this);
    }
}
