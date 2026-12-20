using System;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio.Shell;

namespace PaulFJohnson.MauiDesigner
{
    /// <summary>Tool window that hosts the MAUI Designer surface in WebView2.</summary>
    [Guid(ToolWindowGuidString)]
    public sealed class MauiDesignerToolWindow : ToolWindowPane
    {
        public const string ToolWindowGuidString = "c4d2e5f6-7a8b-4c9d-0e1f-2a3b4c5d6e7f";

        public MauiDesignerToolWindow()
            : base(null)
        {
            Caption = "MAUI Designer";
            Content = new MauiDesignerControl();
        }
    }
}
