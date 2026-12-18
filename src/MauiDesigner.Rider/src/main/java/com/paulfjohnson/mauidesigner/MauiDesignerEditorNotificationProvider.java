package com.paulfjohnson.mauidesigner;

import com.intellij.openapi.fileEditor.FileEditor;
import com.intellij.openapi.project.Project;
import com.intellij.openapi.vfs.VirtualFile;
import com.intellij.ui.EditorNotificationPanel;
import com.intellij.ui.EditorNotificationProvider;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import javax.swing.JComponent;
import java.util.function.Function;

/** Shows a Preview button in the editor for MAUI XAML files. */
public final class MauiDesignerEditorNotificationProvider implements EditorNotificationProvider {
    @Override
    public @Nullable Function<? super FileEditor, ? extends JComponent> collectNotificationData(
        @NotNull Project project,
        @NotNull VirtualFile file
    ) {
        if (!MauiDesignerToolWindowFactory.isXaml(file) || !OpenMauiDesignerAction.isMauiProject(project, file)) {
            return null;
        }

        return editor -> {
            EditorNotificationPanel panel = new EditorNotificationPanel(editor, EditorNotificationPanel.Status.Info);
            panel.setText("MAUI Designer");
            panel.createActionLabel("Preview", () -> OpenMauiDesignerAction.openDesigner(project, file));
            return panel;
        };
    }
}
