using Microsoft.UI.Xaml.Controls;
using Nodify.Workflow.Settings;
using Windows.System;

namespace Nodify.Workflow.WinUI;

public sealed partial class WorkflowSettingsView : UserControl
{
    internal WorkflowSettingsView(ApplicationSettingsViewModel model)
    {
        InitializeComponent();
        DataContext = model;
        BreadcrumbHost.ItemsSource = model.Breadcrumbs.Breadcrumbs;
    }

    public static object PointerActions => MouseGestureSelectorViewModel.AvailableOptions;
    public static VirtualKeyModifiers[] PointerModifiers { get; } =
        [VirtualKeyModifiers.None, VirtualKeyModifiers.Control, VirtualKeyModifiers.Shift, VirtualKeyModifiers.Menu,
         VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift, VirtualKeyModifiers.Menu | VirtualKeyModifiers.Shift];
}
