using System;
using System.ComponentModel.Design;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Task = System.Threading.Tasks.Task;

namespace PaulFJohnson.MauiDesigner
{
    /// <summary>Handles the Tools | MAUI Designer | Open MAUI Designer command.</summary>
    internal sealed class MauiDesignerToolWindowCommand
    {
        public const int CommandId = 0x0100;
        public static readonly Guid CommandSet = new Guid("b5a1d3c7-2e4f-4a6b-8c9d-0e1f2a3b4c5d");

        private readonly MauiDesignerPackage package;
        private readonly MenuCommand menuCommand;

        private MauiDesignerToolWindowCommand(MauiDesignerPackage package, IMenuCommandService commandService)
        {
            this.package = package;
            menuCommand = new MenuCommand(Execute, new CommandID(CommandSet, CommandId));
            commandService.AddCommand(menuCommand);
        }

        public static MauiDesignerToolWindowCommand Instance { get; private set; }

        public static async Task InitializeAsync(MauiDesignerPackage package)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
            IMenuCommandService commandService = await package.GetServiceAsync(typeof(IMenuCommandService)) as IMenuCommandService;
            if (commandService == null)
            {
                throw new InvalidOperationException("IMenuCommandService is not available.");
            }

            Instance = new MauiDesignerToolWindowCommand(package, commandService);
        }

        private void Execute(object sender, EventArgs e)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            _ = ExecuteAsync();
        }

        private async Task ExecuteAsync()
        {
            try
            {
                string path = ActiveXamlFile.Find();
                MauiDesignerControl.Log("Command execute, path=" + (path ?? "(none)"));
                await package.ShowDesignerAsync(path);
            }
            catch (Exception exception)
            {
                MauiDesignerControl.Log("Command execute failed: " + exception);
                ActivityLog.TryLogError("MauiDesigner", exception.ToString());
            }
        }
    }

    /// <summary>Finds the active document or selected Solution Explorer item when it is a XAML file.</summary>
    internal static class ActiveXamlFile
    {
        internal static bool IsXamlFile(string path)
        {
            return IsXaml(path);
        }

        public static string FindActiveDocument()
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            IVsMonitorSelection monitor = Package.GetGlobalService(typeof(SVsShellMonitorSelection)) as IVsMonitorSelection;
            if (monitor == null)
            {
                return null;
            }

            if (monitor.GetCurrentElementValue((uint)VSConstants.VSSELELEMID.SEID_DocumentFrame, out object frameObject) == 0
                && frameObject is IVsWindowFrame frame
                && frame.GetProperty((int)__VSFPROPID.VSFPROPID_pszMkDocument, out object pathObject) == 0
                && pathObject is string documentPath
                && IsXaml(documentPath))
            {
                return documentPath;
            }

            return null;
        }

        public static string Find()
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            string activeDocument = FindActiveDocument();
            if (activeDocument != null)
            {
                return activeDocument;
            }

            IVsMonitorSelection monitor = Package.GetGlobalService(typeof(SVsShellMonitorSelection)) as IVsMonitorSelection;
            if (monitor == null)
            {
                return null;
            }

            IntPtr hierarchyPointer;
            IVsMultiItemSelect multiSelect;
            IntPtr selectionPointer;
            uint itemId;
            if (monitor.GetCurrentSelection(out hierarchyPointer, out itemId, out multiSelect, out selectionPointer) == 0)
            {
                try
                {
                    IVsHierarchy hierarchy = Marshal.GetObjectForIUnknown(hierarchyPointer) as IVsHierarchy;
                    if (hierarchy != null
                        && hierarchy.GetCanonicalName(itemId, out string selectedPath) == 0
                        && IsXaml(selectedPath))
                    {
                        return selectedPath;
                    }
                }
                finally
                {
                    if (selectionPointer != IntPtr.Zero)
                    {
                        Marshal.Release(selectionPointer);
                    }

                    if (hierarchyPointer != IntPtr.Zero)
                    {
                        Marshal.Release(hierarchyPointer);
                    }
                }
            }

            return null;
        }

        internal static bool IsXaml(string path)
        {
            return !string.IsNullOrEmpty(path) && path.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase);
        }
    }
}
