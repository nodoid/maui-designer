using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace PaulFJohnson.MauiDesigner
{
    /// <summary>Starts and stops the isolated MAUI Designer surface process.</summary>
    internal sealed class MauiDesignerServer : IDisposable
    {
        private readonly object gate = new object();
        private readonly List<string> output = new List<string>();
        private Process process;
        private string url;
        private string filePath;

        public string Open(string file)
        {
            lock (gate)
            {
                if (process != null && !HasExited(process) && url != null
                    && string.Equals(file, filePath, StringComparison.OrdinalIgnoreCase))
                {
                    return url;
                }

                StopProcess();
                lock (output)
                {
                    output.Clear();
                }

                int port = FindFreePort();
                string surfaceDirectory = ResolveSurfaceDirectory();
                string surfaceDll = Path.Combine(surfaceDirectory, "MauiDesigner.Surface.dll");

                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = ResolveDotnet(),
                    Arguments = Quote(surfaceDll) + " --port " + port + " --no-browser"
                        + (string.IsNullOrEmpty(file) ? string.Empty : " --file " + Quote(file)),
                    WorkingDirectory = surfaceDirectory,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                };

                Process started = new Process { StartInfo = startInfo };
                started.OutputDataReceived += (sender, args) => AppendOutput(args.Data);
                started.ErrorDataReceived += (sender, args) => AppendOutput(args.Data);
                started.Start();
                started.BeginOutputReadLine();
                started.BeginErrorReadLine();
                process = started;
                url = "http://127.0.0.1:" + port + "/";
                filePath = file;

                WaitForServer(port, started);
                return url;
            }
        }

        public void Dispose()
        {
            lock (gate)
            {
                StopProcess();
            }
        }

        private static string ResolveDotnet()
        {
            string configured = Environment.GetEnvironmentVariable("MAUIDESIGNER_DOTNET");
            if (!string.IsNullOrEmpty(configured) && File.Exists(configured))
            {
                return configured;
            }

            List<string> candidates = new List<string>();
            string dotnetRoot = Environment.GetEnvironmentVariable("DOTNET_ROOT");
            if (!string.IsNullOrEmpty(dotnetRoot))
            {
                candidates.Add(Path.Combine(dotnetRoot, "dotnet.exe"));
            }

            candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet", "dotnet.exe"));
            candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "dotnet", "dotnet.exe"));
            candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".dotnet", "dotnet.exe"));

            foreach (string candidate in candidates)
            {
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return "dotnet.exe";
        }

        private static string ResolveSurfaceDirectory()
        {
            string fromEnvironment = Environment.GetEnvironmentVariable("MAUIDESIGNER_SURFACE_DIR");
            if (!string.IsNullOrEmpty(fromEnvironment) && File.Exists(Path.Combine(fromEnvironment, "MauiDesigner.Surface.dll")))
            {
                return fromEnvironment;
            }

            string assemblyDirectory = Path.GetDirectoryName(typeof(MauiDesignerServer).Assembly.Location) ?? string.Empty;
            string[] candidates =
            {
                Path.Combine(assemblyDirectory, "surface"),
                Path.Combine(assemblyDirectory, "..", "surface"),
            };

            foreach (string candidate in candidates)
            {
                string fullPath = Path.GetFullPath(candidate);
                if (File.Exists(Path.Combine(fullPath, "MauiDesigner.Surface.dll")))
                {
                    return fullPath;
                }
            }

            throw new FileNotFoundException("MauiDesigner.Surface.dll was not found. Reinstall the MAUI Designer extension.");
        }

        private void WaitForServer(int port, Process started)
        {
            DateTime deadline = DateTime.UtcNow.AddSeconds(30);
            string health = "http://127.0.0.1:" + port + "/api/health";

            while (DateTime.UtcNow < deadline)
            {
                if (started.HasExited)
                {
                    throw new InvalidOperationException("The MAUI Designer surface exited early. " + GetOutput());
                }

                try
                {
                    HttpWebRequest request = (HttpWebRequest)WebRequest.Create(health);
                    request.Timeout = 1000;
                    using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                    {
                        if (response.StatusCode == HttpStatusCode.OK)
                        {
                            return;
                        }
                    }
                }
                catch (WebException)
                {
                    // The server is not ready yet. Wait and retry.
                }

                Thread.Sleep(200);
            }

            throw new InvalidOperationException("The MAUI Designer surface did not start in time. " + GetOutput());
        }

        private void AppendOutput(string line)
        {
            if (line == null)
            {
                return;
            }

            lock (output)
            {
                output.Add(line);
                if (output.Count > 200)
                {
                    output.RemoveAt(0);
                }
            }
        }

        private string GetOutput()
        {
            lock (output)
            {
                return string.Join(Environment.NewLine, output);
            }
        }

        private void StopProcess()
        {
            Process current = process;
            process = null;
            url = null;
            filePath = null;
            if (current == null)
            {
                return;
            }

            try
            {
                if (!current.HasExited)
                {
                    current.Kill();
                    current.WaitForExit(2000);
                }
            }
            catch (InvalidOperationException)
            {
                // The process already exited.
            }
            finally
            {
                current.Dispose();
            }
        }

        private static bool HasExited(Process candidate)
        {
            try
            {
                return candidate.HasExited;
            }
            catch (InvalidOperationException)
            {
                return true;
            }
        }

        private static int FindFreePort()
        {
            TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            try
            {
                return ((IPEndPoint)listener.LocalEndpoint).Port;
            }
            finally
            {
                listener.Stop();
            }
        }

        private static string Quote(string value)
        {
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }
    }
}
