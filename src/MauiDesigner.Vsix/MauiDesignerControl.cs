using System;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace PaulFJohnson.MauiDesigner
{
    /// <summary>WPF control with a toolbar and a WebView2 that shows the MAUI Designer surface.</summary>
    public sealed class MauiDesignerControl : UserControl
    {
        private readonly WebView2 webView;
        private readonly TextBlock status;
        private readonly MauiDesignerServer server = new MauiDesignerServer();
        private CoreWebView2Environment environment;

        public MauiDesignerControl()
        {
            Background = Brushes.White;

            DockPanel layout = new DockPanel
            {
                Background = Brushes.White,
            };

            Border toolbar = new Border
            {
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xD0, 0xD0, 0xD0)),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(6, 4, 6, 4),
                Background = Brushes.White,
            };

            StackPanel buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
            };

            Button openButton = new Button
            {
                Content = "Open current XAML",
                Padding = new Thickness(8, 2, 8, 2),
            };
            openButton.Click += (sender, args) => OpenCurrentDocument();

            status = new TextBlock
            {
                Text = "Ready",
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 0, 0),
            };

            buttons.Children.Add(openButton);
            buttons.Children.Add(status);
            toolbar.Child = buttons;
            DockPanel.SetDock(toolbar, Dock.Top);
            layout.Children.Add(toolbar);

            webView = new WebView2
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
            };
            layout.Children.Add(webView);

            Content = layout;
            Unloaded += (sender, args) => server.Dispose();
            Dispatcher.ShutdownStarted += (sender, args) => server.Dispose();
        }

        internal static void Log(string message)
        {
            try
            {
                string directory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "MauiDesigner",
                    "Logs");
                Directory.CreateDirectory(directory);
                File.AppendAllText(
                    Path.Combine(directory, "vsix.log"),
                    DateTime.UtcNow.ToString("o") + " " + message + Environment.NewLine);
            }
            catch (Exception)
            {
                // Logging must never stop the designer.
            }
        }

        public async void OpenFile(string path)
        {
            try
            {
                Log("OpenFile " + path);
                status.Text = "Starting surface...";
                await EnsureInitializedAsync();
                string url = await Task.Run(() => server.Open(path));
                Log("Navigating to " + url);
                if (webView.CoreWebView2 == null)
                {
                    throw new InvalidOperationException("WebView2 is not ready.");
                }

                webView.CoreWebView2.Navigate(url);
                status.Text = "Designer ready";
            }
            catch (Exception exception)
            {
                Log("OpenFile failed: " + exception);
                status.Text = "Failed to start";
                await ShowErrorAsync(exception);
            }
        }

        public void OpenCurrentDocument()
        {
            string path = ActiveXamlFile.Find();
            Log("OpenCurrentDocument -> " + (path ?? "(none)"));
            if (path == null)
            {
                status.Text = "Open a .xaml file first";
                return;
            }

            OpenFile(path);
        }

        private async Task EnsureInitializedAsync()
        {
            if (webView.CoreWebView2 != null)
            {
                return;
            }

            string userData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MauiDesigner",
                "WebView2");
            Directory.CreateDirectory(userData);
            if (environment == null)
            {
                Log("Creating WebView2 environment in " + userData);
                environment = await CoreWebView2Environment.CreateAsync(null, userData);
            }

            await webView.EnsureCoreWebView2Async(environment);
            Log("EnsureCoreWebView2Async done");
            if (webView.CoreWebView2 != null)
            {
                webView.NavigateToString(
                    "<html><body style='font-family:Segoe UI,sans-serif;padding:24px;color:#333'>"
                    + "<h2>MAUI Designer</h2>"
                    + "<p>Open a .xaml file in a MAUI project, then choose <b>Tools | MAUI Designer | Open MAUI Designer</b>.</p>"
                    + "</body></html>");
            }
        }

        private async Task ShowErrorAsync(Exception exception)
        {
            try
            {
                await EnsureInitializedAsync();

                if (webView.CoreWebView2 != null)
                {
                    webView.NavigateToString(
                        "<html><body style='font-family:Segoe UI,sans-serif;padding:24px;color:#a33'>"
                        + "<h2>MAUI Designer failed to start</h2><pre>"
                        + WebUtility.HtmlEncode(exception.ToString())
                        + "</pre></body></html>");
                }
            }
            catch (Exception inner)
            {
                Log("ShowError failed: " + inner);
                MessageBox.Show(
                    exception.Message,
                    "MAUI Designer",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}
