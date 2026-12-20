using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio.Shell;

namespace PaulFJohnson.MauiDesigner
{
    /// <summary>Options for the MAUI Designer extension.</summary>
    [Guid("6b7c8d9e-0f1a-4b2c-8d3e-4f5a6b7c8d9e")]
    public sealed class MauiDesignerOptions : DialogPage
    {
        [Category("General")]
        [DisplayName("Show designer when a XAML file is selected")]
        [Description("Open the MAUI Designer tab when a XAML file is selected.")]
        public bool ShowDesignerOnXamlSelection { get; set; } = true;

        [Category("General")]
        [DisplayName("Open plain XAML file")]
        [Description("Open the XAML document first, then the designer. The order is XAML then designer.")]
        public bool OpenPlainXamlFile { get; set; } = true;
    }
}
