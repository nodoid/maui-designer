using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Task = System.Threading.Tasks.Task;

namespace PaulFJohnson.MauiDesigner
{
    /// <summary>Visual Studio package for the MAUI Designer extension.</summary>
    [PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
    [InstalledProductRegistration("MAUI Designer", "Visual designer for .NET MAUI XAML pages", "1.0.3")]
    [ProvideMenuResource("Menus.ctmenu", 1)]
    [ProvideOptionPage(typeof(MauiDesignerOptions), "MAUI Designer", "General", 0, 0, true)]
    [ProvideAutoLoad(UIContextGuids80.SolutionExists, PackageAutoLoadFlags.BackgroundLoad)]
    [ProvideToolWindow(typeof(MauiDesignerToolWindow), Style = VsDockStyle.Tabbed, Window = "DocumentWell")]
    [ProvideBindingPath]
    [Guid(PackageGuidString)]
    public sealed class MauiDesignerPackage : AsyncPackage
    {
        public const string PackageGuidString = "8f1c2f5e-6a7b-4c3d-9e2f-1a2b3c4d5e6f";
        private uint selectionCookie;
        private uint runningDocumentsCookie;
        private AutoShowSelectionEvents selectionEvents;
        private AutoShowRunningDocumentEvents runningDocumentEvents;
        private bool autoShowInProgress;
        private string lastAutoShownPath;

        protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
        {
            await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
            await MauiDesignerToolWindowCommand.InitializeAsync(this);
            AdviseSelectionEvents();
            AdviseRunningDocumentEvents();
            MauiDesignerControl.Log("Package initialized");
            TriggerAutoShow(null);
        }

        private void AdviseSelectionEvents()
        {
            IVsMonitorSelection monitor = GetGlobalService(typeof(SVsShellMonitorSelection)) as IVsMonitorSelection;
            if (monitor == null)
            {
                return;
            }

            selectionEvents = new AutoShowSelectionEvents(this);
            monitor.AdviseSelectionEvents(selectionEvents, out selectionCookie);
        }

        private void AdviseRunningDocumentEvents()
        {
            IVsRunningDocumentTable table = GetGlobalService(typeof(SVsRunningDocumentTable)) as IVsRunningDocumentTable;
            if (table == null)
            {
                return;
            }

            runningDocumentEvents = new AutoShowRunningDocumentEvents(this);
            table.AdviseRunningDocTableEvents(runningDocumentEvents, out runningDocumentsCookie);
        }

        internal void TriggerAutoShow(string preferredPath)
        {
            if (autoShowInProgress)
            {
                return;
            }

            _ = AutoShowAsync(preferredPath);
        }

        internal void TriggerAutoShowAfterDelay()
        {
            _ = AutoShowAfterDelayAsync();
        }

        private async Task AutoShowAfterDelayAsync()
        {
            try
            {
                await Task.Delay(350);
                await JoinableTaskFactory.SwitchToMainThreadAsync();
                TriggerAutoShow(null);
            }
            catch (Exception exception)
            {
                MauiDesignerControl.Log("Auto show delay failed: " + exception);
            }
        }

        private async Task AutoShowAsync(string preferredPath)
        {
            try
            {
                await JoinableTaskFactory.SwitchToMainThreadAsync();
                if (autoShowInProgress)
                {
                    return;
                }

                string activeDocument = ActiveXamlFile.FindActiveDocument();
                string path = preferredPath;
                if (string.IsNullOrEmpty(path) || !ActiveXamlFile.IsXamlFile(path))
                {
                    path = ActiveXamlFile.Find();
                }

                if (string.IsNullOrEmpty(path))
                {
                    lastAutoShownPath = null;
                    return;
                }

                MauiDesignerOptions options = (MauiDesignerOptions)GetDialogPage(typeof(MauiDesignerOptions));
                if (!options.ShowDesignerOnXamlSelection)
                {
                    return;
                }

                if (string.Equals(lastAutoShownPath, path, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                autoShowInProgress = true;
                lastAutoShownPath = path;
                try
                {
                    MauiDesignerControl.Log("Auto show path=" + path + " active=" + (activeDocument ?? "(none)") + " openPlain=" + options.OpenPlainXamlFile);
                    if (options.OpenPlainXamlFile
                        && !string.Equals(activeDocument, path, StringComparison.OrdinalIgnoreCase))
                    {
                        VsShellUtilities.OpenDocument(this, path);
                    }

                    await ShowDesignerAsync(path);
                }
                finally
                {
                    autoShowInProgress = false;
                }
            }
            catch (Exception exception)
            {
                autoShowInProgress = false;
                MauiDesignerControl.Log("Auto show failed: " + exception);
            }
        }

        private sealed class AutoShowRunningDocumentEvents : IVsRunningDocTableEvents
        {
            private readonly MauiDesignerPackage package;

            public AutoShowRunningDocumentEvents(MauiDesignerPackage package)
            {
                this.package = package;
            }

            public int OnAfterAttributeChange(uint docCookie, uint grfAttribs)
            {
                return VSConstants.S_OK;
            }

            public int OnAfterDocumentWindowHide(uint docCookie, IVsWindowFrame pFrame)
            {
                return VSConstants.S_OK;
            }

            public int OnAfterFirstDocumentLock(uint docCookie, uint dwRDTLockType, uint dwReadLocksRemaining, uint dwEditLocksRemaining)
            {
                return VSConstants.S_OK;
            }

            public int OnAfterSave(uint docCookie)
            {
                return VSConstants.S_OK;
            }

            public int OnBeforeDocumentWindowShow(uint docCookie, int fFirstShow, IVsWindowFrame pFrame)
            {
                if (fFirstShow != 0)
                {
                    package.TriggerAutoShowAfterDelay();
                }

                return VSConstants.S_OK;
            }

            public int OnBeforeLastDocumentUnlock(uint docCookie, uint dwRDTLockType, uint dwReadLocksRemaining, uint dwEditLocksRemaining)
            {
                return VSConstants.S_OK;
            }
        }

        private sealed class AutoShowSelectionEvents : IVsSelectionEvents
        {
            private readonly MauiDesignerPackage package;

            public AutoShowSelectionEvents(MauiDesignerPackage package)
            {
                this.package = package;
            }

            public int OnSelectionChanged(
                IVsHierarchy oldHierarchy,
                uint oldItemId,
                IVsMultiItemSelect oldMultiSelect,
                ISelectionContainer oldContainer,
                IVsHierarchy newHierarchy,
                uint newItemId,
                IVsMultiItemSelect newMultiSelect,
                ISelectionContainer newContainer)
            {
                string selectedPath = null;
                if (newHierarchy != null
                    && newHierarchy.GetCanonicalName(newItemId, out string canonicalName) == 0
                    && ActiveXamlFile.IsXamlFile(canonicalName))
                {
                    selectedPath = canonicalName;
                }

                package.TriggerAutoShow(selectedPath);
                return VSConstants.S_OK;
            }

            public int OnElementValueChanged(uint elementid, object varValueOld, object varValueNew)
            {
                if (elementid == (uint)VSConstants.VSSELELEMID.SEID_DocumentFrame)
                {
                    package.TriggerAutoShow(null);
                }

                return VSConstants.S_OK;
            }

            public int OnCmdUIContextChanged(uint dwCmdUICookie, int fActive)
            {
                return VSConstants.S_OK;
            }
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
