using System.Windows.Controls;
using TidyUp.Services.Diagnostics;

namespace TidyUp.Views;

/// <summary>
/// Interaction logic for HelpView.xaml
/// </summary>
public partial class HelpView : UserControl
{
    public string VersionText => AppVersionInfo.Display;
    public string CopyrightText => $"© {DateTime.Now.Year} TidyUp";

    public HelpView()
    {
        InitializeComponent();
    }
}
