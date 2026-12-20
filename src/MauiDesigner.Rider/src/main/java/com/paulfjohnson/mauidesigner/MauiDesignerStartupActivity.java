package com.paulfjohnson.mauidesigner;

import com.intellij.openapi.application.ApplicationManager;
import com.intellij.openapi.fileEditor.FileEditorManager;
import com.intellij.openapi.fileEditor.FileEditorManagerEvent;
import com.intellij.openapi.fileEditor.FileEditorManagerListener;
import com.intellij.openapi.project.Project;
import com.intellij.openapi.startup.ProjectActivity;
import com.intellij.openapi.vfs.VirtualFile;
import kotlin.Unit;
import kotlin.coroutines.Continuation;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import java.util.Set;
import java.util.concurrent.ConcurrentHashMap;

/** Opens the designer when a XAML file is selected. */
public final class MauiDesignerStartupActivity implements ProjectActivity {
    private static final Set<String> autoOpeningPaths = ConcurrentHashMap.newKeySet();

    @Override
    public @Nullable Object execute(@NotNull Project project, @NotNull Continuation<? super Unit> continuation) {
        project.getMessageBus().connect().subscribe(FileEditorManagerListener.FILE_EDITOR_MANAGER, new FileEditorManagerListener() {
            @Override
            public void selectionChanged(@NotNull FileEditorManagerEvent event) {
                VirtualFile file = event.getNewFile();
                if (MauiDesignerToolWindowFactory.isXaml(file)) {
                    autoOpen(project, file);
                }
            }
        });

        for (VirtualFile file : FileEditorManager.getInstance(project).getSelectedFiles()) {
            if (MauiDesignerToolWindowFactory.isXaml(file)) {
                autoOpen(project, file);
                break;
            }
        }
        return Unit.INSTANCE;
    }

    private static void autoOpen(Project project, VirtualFile file) {
        ApplicationManager.getApplication().invokeLater(() -> autoOpenOnEdt(project, file));
    }

    private static void autoOpenOnEdt(Project project, VirtualFile file) {
        if (project.isDisposed()) {
            return;
        }
        MauiDesignerSettings settings = MauiDesignerSettings.getInstance();
        if (settings == null || !settings.openDesignerOnXamlSelection) {
            return;
        }
        if (!OpenMauiDesignerAction.isMauiProject(project, file)) {
            return;
        }

        String path = file.getPath();
        if (!autoOpeningPaths.add(path)) {
            return;
        }
        try {
            if (settings.openPlainXamlFile) {
                FileEditorManager manager = FileEditorManager.getInstance(project);
                if (!manager.isFileOpen(file)) {
                    manager.openFile(file, true, true);
                }
            }
            OpenMauiDesignerAction.openDesigner(project, file);
        } finally {
            autoOpeningPaths.remove(path);
        }
    }
}
