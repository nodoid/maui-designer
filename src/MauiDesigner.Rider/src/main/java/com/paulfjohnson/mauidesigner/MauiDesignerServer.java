package com.paulfjohnson.mauidesigner;

import com.intellij.ide.plugins.IdeaPluginDescriptorImpl;
import com.intellij.ide.plugins.PluginManagerCore;
import com.intellij.openapi.diagnostic.Logger;
import com.intellij.openapi.extensions.PluginId;
import com.intellij.openapi.util.SystemInfo;
import com.intellij.util.io.HttpRequests;

import java.io.BufferedReader;
import java.io.IOException;
import java.io.InputStreamReader;
import java.net.ServerSocket;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.Paths;
import java.util.ArrayList;
import java.util.Collections;
import java.util.List;
import java.util.Objects;
import java.util.concurrent.TimeUnit;

/** Starts and stops the isolated MAUI Designer surface process. */
public final class MauiDesignerServer {
    public static final MauiDesignerServer INSTANCE = new MauiDesignerServer();

    private static final Logger LOG = Logger.getInstance(MauiDesignerServer.class);
    private static final String PLUGIN_ID = "com.paulfjohnson.mauidesigner";

    private final List<String> output = Collections.synchronizedList(new ArrayList<>());
    private Process process;
    private String url;
    private String filePath;

    private MauiDesignerServer() {
        Runtime.getRuntime().addShutdownHook(new Thread(this::stop, "MauiDesigner-shutdown"));
    }

    public synchronized String reload(String file) throws IOException {
        stop();
        return open(file);
    }

    public synchronized String open(String file) throws IOException {
        if (process != null && process.isAlive() && Objects.equals(file, filePath) && url != null) {
            return url;
        }

        stop();
        output.clear();
        int port = findFreePort();
        Path surfaceDirectory = resolveSurfaceDirectory();
        Path surfaceDll = surfaceDirectory.resolve("MauiDesigner.Surface.dll");
        String dotnet = resolveDotnet();

        List<String> command = new ArrayList<>();
        command.add(dotnet);
        command.add(surfaceDll.toString());
        command.add("--port");
        command.add(Integer.toString(port));
        command.add("--no-browser");
        if (file != null && !file.isEmpty()) {
            command.add("--file");
            command.add(file);
        }

        ProcessBuilder builder = new ProcessBuilder(command);
        builder.directory(surfaceDirectory.toFile());
        builder.redirectErrorStream(true);
        process = builder.start();
        url = "http://127.0.0.1:" + port + "/";
        filePath = file;
        startReader(process);
        waitForServer(port, process);
        LOG.info("MAUI Designer surface started at " + url);
        return url;
    }

    public synchronized void stop() {
        Process current = process;
        process = null;
        url = null;
        filePath = null;
        if (current != null && current.isAlive()) {
            current.destroy();
            try {
                if (!current.waitFor(2, TimeUnit.SECONDS)) {
                    current.destroyForcibly();
                }
            } catch (InterruptedException exception) {
                Thread.currentThread().interrupt();
                current.destroyForcibly();
            }
        }
    }

    public static String resolveDotnet() {
        List<String> candidates = new ArrayList<>();
        String configured = System.getenv("MAUIDESIGNER_DOTNET");
        if (configured != null && !configured.isEmpty()) {
            candidates.add(configured);
        }
        String dotnetRoot = System.getenv("DOTNET_ROOT");
        if (dotnetRoot != null && !dotnetRoot.isEmpty()) {
            candidates.add(Paths.get(dotnetRoot, SystemInfo.isWindows ? "dotnet.exe" : "dotnet").toString());
        }
        String home = System.getProperty("user.home", "");
        if (SystemInfo.isWindows) {
            candidates.add("C:\\Program Files\\dotnet\\dotnet.exe");
            candidates.add("C:\\Program Files (x86)\\dotnet\\dotnet.exe");
        } else if (SystemInfo.isMac) {
            candidates.add("/opt/homebrew/bin/dotnet");
            candidates.add("/usr/local/share/dotnet/dotnet");
            candidates.add("/usr/local/bin/dotnet");
            candidates.add("/usr/share/dotnet/dotnet");
        } else {
            candidates.add("/usr/share/dotnet/dotnet");
            candidates.add("/usr/bin/dotnet");
            candidates.add("/usr/local/share/dotnet/dotnet");
        }
        if (!home.isEmpty()) {
            candidates.add(Paths.get(home, ".dotnet", SystemInfo.isWindows ? "dotnet.exe" : "dotnet").toString());
        }
        for (String candidate : candidates) {
            if (Files.isRegularFile(Paths.get(candidate))) {
                return candidate;
            }
        }
        return SystemInfo.isWindows ? "dotnet.exe" : "dotnet";
    }

    public static Path resolveSurfaceDirectory() throws IOException {
        String fromEnvironment = System.getenv("MAUIDESIGNER_SURFACE_DIR");
        if (fromEnvironment != null && Files.isRegularFile(Paths.get(fromEnvironment, "MauiDesigner.Surface.dll"))) {
            return Paths.get(fromEnvironment);
        }

        var descriptor = PluginManagerCore.getPlugin(PluginId.getId(PLUGIN_ID));
        if (descriptor instanceof IdeaPluginDescriptorImpl pluginDescriptor) {
            Path pluginPath = pluginDescriptor.getPluginPath();
            Path[] candidates = {
                pluginPath.resolve("surface"),
                pluginPath.resolve("lib").resolve("surface"),
            };
            for (Path candidate : candidates) {
                if (Files.isRegularFile(candidate.resolve("MauiDesigner.Surface.dll"))) {
                    return candidate;
                }
            }
        }

        throw new IOException("MauiDesigner.Surface.dll was not found. Reinstall the MAUI Designer plugin.");
    }

    private void startReader(Process started) {
        Thread thread = new Thread(() -> {
            try (BufferedReader reader = new BufferedReader(new InputStreamReader(started.getInputStream(), StandardCharsets.UTF_8))) {
                String line;
                while ((line = reader.readLine()) != null) {
                    output.add(line);
                    if (output.size() > 200) {
                        output.remove(0);
                    }
                }
            } catch (IOException exception) {
                LOG.debug("Surface output reader ended: " + exception.getMessage());
            }
        }, "MauiDesigner-surface-output");
        thread.setDaemon(true);
        thread.start();
    }

    private void waitForServer(int port, Process started) throws IOException {
        long deadline = System.currentTimeMillis() + 30_000;
        String health = "http://127.0.0.1:" + port + "/api/health";
        while (System.currentTimeMillis() < deadline) {
            if (!started.isAlive()) {
                throw new IOException("The MAUI Designer surface exited early. " + String.join("\n", output));
            }

            try {
                HttpRequests.request(health).connect(request -> {
                    request.readString();
                    return true;
                });
                return;
            } catch (Exception exception) {
                try {
                    Thread.sleep(200);
                } catch (InterruptedException interrupted) {
                    Thread.currentThread().interrupt();
                    throw new IOException("Interrupted while starting the MAUI Designer surface.", interrupted);
                }
            }
        }

        throw new IOException("The MAUI Designer surface did not start in time. " + String.join("\n", output));
    }

    private static int findFreePort() throws IOException {
        try (ServerSocket socket = new ServerSocket(0)) {
            return socket.getLocalPort();
        }
    }
}
