using System;
using System.IO;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

namespace Nodify.Samples.WinUI;

public sealed partial class ExampleWindow : Window
{
    public ExampleWindow(string title, FrameworkElement workspace)
    {
        InitializeComponent();
        Title = title;
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "Nodify.ico"));
        AppTitleBar.Title = title;
        WorkspaceHost.Content = workspace;

        if (AppWindowTitleBar.IsCustomizationSupported())
        {
            ExtendsContentIntoTitleBar = true;
            SetTitleBar(AppTitleBar);
            AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
        }
        else
        {
            AppTitleBar.Visibility = Visibility.Collapsed;
        }
    }
}
