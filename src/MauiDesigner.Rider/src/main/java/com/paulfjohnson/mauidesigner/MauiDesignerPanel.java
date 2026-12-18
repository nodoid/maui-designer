package com.paulfjohnson.mauidesigner;

import com.intellij.openapi.Disposable;
import com.intellij.openapi.application.ApplicationManager;
import com.intellij.openapi.fileEditor.FileEditorManager;
import com.intellij.openapi.fileEditor.FileEditorManagerEvent;
import com.intellij.openapi.fileEditor.FileEditorManagerListener;
import com.intellij.openapi.project.Project;
import org.jetbrains.annotations.NotNull;
import com.intellij.openapi.vfs.VirtualFile;
import com.intellij.ui.components.JBLabel;
import com.intellij.ui.jcef.JBCefApp;
import com.intellij.ui.jcef.JBCefBrowser;

import javax.swing.JButton;
import javax.swing.JPanel;
import java.awt.BorderLayout;
import java.awt.FlowLayout;
import java.io.IOException;

/** Tool window content: an embedded browser that hosts the MAUI Designer surface. */
public final class MauiDesignerPanel extends JPanel implements Disposable {
    private final Project project;
    private final JBLabel status;
    private final JPanel browserHost = new JPanel(new BorderLayout());
    private final JBCefBrowser browser;
    private String currentPath;

    public MauiDesignerPanel(Project project) {
        super(new BorderLayout());
        this.project = project;
        this.status = new JBLabel("Ready");

        JPanel toolbar = new JPanel(new FlowLayout(FlowLayout.LEFT));
        JButton openButton = new JButton("Open current XAML");
        openButton.addActionListener(event -> openActiveFile());
        toolbar.add(openButton);
        toolbar.add(status);
        add(toolbar, BorderLayout.NORTH);

        if (!JBCefApp.isSupported()) {
            browser = null;
            add(new JBLabel("JCEF is not available in this Rider installation."), BorderLayout.CENTER);
            return;
        }

        browser = new JBCefBrowser();
        JPanel placeholder = new JPanel(new BorderLayout());
        placeholder.setBorder(javax.swing.BorderFactory.createEmptyBorder(24, 24, 24, 24));
        placeholder.add(new JBLabel("Open a .xaml file and choose Tools | Open MAUI Designer."), BorderLayout.NORTH);
        browserHost.add(placeholder, BorderLayout.CENTER);
        add(browserHost, BorderLayout.CENTER);

        project.getMessageBus().connect(this).subscribe(FileEditorManagerListener.FILE_EDITOR_MANAGER, new FileEditorManagerListener() {
            @Override
            public void selectionChanged(@NotNull FileEditorManagerEvent event) {
                VirtualFile file = event.getNewFile();
                if (MauiDesignerToolWindowFactory.isXaml(file)) {
                    openFile(file.getPath());
                }
            }
        });
    }

    public void openFile(String path) {
        openFile(path, false);
    }

    public void openFile(String path, boolean forceReload) {
        if (browser == null) {
            status.setText("JCEF is not available");
            return;
        }

        if (!forceReload && path != null && path.equals(currentPath)) {
            return;
        }
        currentPath = path;
        status.setText("Starting surface...");
        ApplicationManager.getApplication().executeOnPooledThread(() -> {
            try {
                String url = forceReload
                    ? MauiDesignerServer.INSTANCE.reload(path)
                    : MauiDesignerServer.INSTANCE.open(path);
                String target = forceReload ? url + "?reload=" + System.currentTimeMillis() : url;
                ApplicationManager.getApplication().invokeLater(() -> {
                    attachBrowser();
                    browser.loadURL(target);
                    status.setText("Designer ready");
                });
            } catch (IOException exception) {
                ApplicationManager.getApplication().invokeLater(() -> {
                    status.setText("Failed to start");
                    attachBrowser();
                    browser.loadHTML("<html><body style='font-family:sans-serif;padding:24px;color:#a33'>"
                        + "<h2>MAUI Designer failed to start</h2><pre>"
                        + escapeHtml(exception.getMessage())
                        + "</pre></body></html>");
                });
            }
        });
    }

    private void openActiveFile() {
        VirtualFile[] files = FileEditorManager.getInstance(project).getSelectedFiles();
        for (VirtualFile file : files) {
            if (MauiDesignerToolWindowFactory.isXaml(file)) {
                openFile(file.getPath());
                return;
            }
        }
        status.setText("Open a .xaml file first");
    }

    private void attachBrowser() {
        if (browser.getComponent().getParent() != browserHost) {
            browserHost.removeAll();
            browserHost.add(browser.getComponent(), BorderLayout.CENTER);
            browserHost.revalidate();
            browserHost.repaint();
        }
    }

    private static String escapeHtml(String value) {
        if (value == null) {
            return "";
        }
        return value.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;");
    }

    @Override
    public void dispose() {
        if (browser != null) {
            browser.dispose();
        }
    }
}
