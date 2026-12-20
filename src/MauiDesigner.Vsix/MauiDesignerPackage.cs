using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.VisualStudio.Shell;
using Task = System.Threading.Tasks.Task;

namespace PaulFJohnson.MauiDesigner
{
    /// <summary>Visual Studio package for the MAUI Designer extension.</summary>
    [PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
    [InstalledProductRegistration("MAUI Designer", "Visual designer for .NET MAUI XAML pages", "1.0.3")]
    [ProvideMenuResource("Menus.ctmenu", 1)]
    [ProvideToolWindow(typeof(MauiDesignerToolWindow), Style = VsDockStyle.Tabbed, Window = "DocumentWell")]
    [ProvideBindingPath]
    [Guid(PackageGuidString)]
    public sealed class MauiDesignerPackage : AsyncPackage
    {
        public const string PackageGuidString = "8f1c2f5e-6a7b-4c3d-9e2f-1a2b3c4d5e6f";

        protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
        {
            await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
            await MauiDesignerToolWindowCommand.InitializeAsync(this);
        }

        internal async Task<ToolWindowPane> ShowDesignerAsync(string path)
        {
            await JoinableTaskFactory.SwitchToMainThreadAsync();
            ToolWindowPane window = await ShowToolWindowAsync(typeof(MauiDesignerToolWindow), 0, true, CancellationToken.None);
            if (window == null || window.Frame == null)
            {
                throw new NotSupportedException("Cannot create the MAUI Designer tool window.");
            }

            if (!string.IsNullOrEmpty(path) && window.Content is MauiDesignerControl control)
            {
                control.OpenFile(path);
            }

            return window;
        }
    }
}
