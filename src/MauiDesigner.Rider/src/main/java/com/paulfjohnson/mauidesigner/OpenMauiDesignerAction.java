package com.paulfjohnson.mauidesigner;

import com.intellij.openapi.actionSystem.AnAction;
import com.intellij.openapi.actionSystem.AnActionEvent;
import com.intellij.openapi.actionSystem.CommonDataKeys;
import com.intellij.openapi.project.Project;
import com.intellij.openapi.vfs.VirtualFile;
import com.intellij.openapi.wm.ToolWindow;
import com.intellij.openapi.wm.ToolWindowManager;
import com.intellij.ui.content.Content;
import org.jetbrains.annotations.NotNull;

import java.io.IOException;
import java.nio.charset.StandardCharsets;

/** Opens the selected or active MAUI XAML file in the visual designer. */
public final class OpenMauiDesignerAction extends AnAction {
    @Override
    public void update(@NotNull AnActionEvent event) {
        Project project = event.getProject();
        VirtualFile file = resolveXamlFile(event);
        boolean enabled = project != null && file != null && isMauiProject(project, file);
        event.getPresentation().setEnabledAndVisible(enabled);
        event.getPresentation().setText("Open MAUI Designer");
    }

    @Override
    public void actionPerformed(@NotNull AnActionEvent event) {
        Project project = event.getProject();
        VirtualFile file = resolveXamlFile(event);
        if (project == null || file == null) {
            return;
        }

        openDesigner(project, file);
    }

    public static void openDesigner(Project project, VirtualFile file) {
        if (project == null || file == null) {
            return;
        }

        String path = file.getPath();
        ToolWindow window = ToolWindowManager.getInstance(project).getToolWindow(MauiDesignerToolWindowFactory.TOOL_WINDOW_ID);
        if (window == null) {
            return;
        }

        window.show(() -> {
            Content[] contents = window.getContentManager().getContents();
            if (contents.length > 0 && contents[0].getComponent() instanceof MauiDesignerPanel panel) {
                panel.openFile(path, true);
            }
        });
    }

    private static VirtualFile resolveXamlFile(AnActionEvent event) {
        VirtualFile file = event.getData(CommonDataKeys.VIRTUAL_FILE);
        if (MauiDesignerToolWindowFactory.isXaml(file)) {
            return file;
        }
        VirtualFile[] files = event.getData(CommonDataKeys.VIRTUAL_FILE_ARRAY);
        if (files != null) {
            for (VirtualFile candidate : files) {
                if (MauiDesignerToolWindowFactory.isXaml(candidate)) {
                    return candidate;
                }
            }
        }
        Project project = event.getProject();
        return project == null ? null : MauiDesignerToolWindowFactory.findXamlFile(project);
    }

    public static boolean isMauiProject(Project project, VirtualFile file) {
        VirtualFile base = project.getBaseDir();
        VirtualFile directory = file.getParent();
        while (directory != null) {
            VirtualFile[] children = directory.getChildren();
            if (children != null) {
                for (VirtualFile child : children) {
                    if (child.isDirectory() || !child.getName().endsWith(".csproj")) {
                        continue;
                    }
                    try {
                        String content = new String(child.contentsToByteArray(), StandardCharsets.UTF_8);
                        if (content.contains("UseMaui") || content.contains("Microsoft.Maui")) {
                            return true;
                        }
                    } catch (IOException ignored) {
                        // Unreadable project files do not enable the action.
                    }
                }
            }
            if (directory.equals(base)) {
                break;
            }
            directory = directory.getParent();
        }
        return false;
    }
}
