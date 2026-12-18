package com.paulfjohnson.mauidesigner;

import com.intellij.openapi.fileEditor.FileEditorManager;
import com.intellij.openapi.project.DumbAware;
import com.intellij.openapi.project.Project;
import com.intellij.openapi.vfs.VirtualFile;
import com.intellij.openapi.wm.ToolWindow;
import com.intellij.openapi.wm.ToolWindowFactory;
import com.intellij.ui.content.Content;
import com.intellij.ui.content.ContentFactory;
import org.jetbrains.annotations.NotNull;

/** Creates the MAUI Designer tool window. */
public final class MauiDesignerToolWindowFactory implements ToolWindowFactory, DumbAware {
    public static final String TOOL_WINDOW_ID = "MauiDesigner";

    @Override
    public void createToolWindowContent(@NotNull Project project, @NotNull ToolWindow toolWindow) {
        MauiDesignerPanel panel = new MauiDesignerPanel(project);
        Content content = ContentFactory.getInstance().createContent(panel, "MAUI Designer", false);
        content.setDisposer(panel);
        toolWindow.getContentManager().addContent(content);

        VirtualFile file = findXamlFile(project);
        if (file != null) {
            panel.openFile(file.getPath());
        }
    }

    public static VirtualFile findXamlFile(Project project) {
        FileEditorManager manager = FileEditorManager.getInstance(project);
        for (VirtualFile file : manager.getSelectedFiles()) {
            if (isXaml(file)) {
                return file;
            }
        }
        for (VirtualFile file : manager.getOpenFiles()) {
            if (isXaml(file)) {
                return file;
            }
        }
        return null;
    }

    public static boolean isXaml(VirtualFile file) {
        return file != null && !file.isDirectory() && "xaml".equalsIgnoreCase(file.getExtension());
    }
}
