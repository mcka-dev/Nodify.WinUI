using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Nodify.Workflow.Settings;
using R3;
using Windows.System;

namespace Nodify.Workflow.WinUI;

public sealed partial class WorkflowSettingsView : UserControl
{
    private IDisposable? _pageSubscription;

    internal WorkflowSettingsView(ApplicationSettingsViewModel model)
    {
        InitializeComponent();
        DataContext = model;
        BreadcrumbHost.ItemsSource = model.Breadcrumbs.Breadcrumbs;
        Loaded += (_, _) => _pageSubscription = model.NavigationService.CurrentView.Subscribe(ShowPage);
        Unloaded += (_, _) =>
        {
            _pageSubscription?.Dispose();
            _pageSubscription = null;
        };
    }

    private void ShowPage(object? page)
    {
        PageHost.ContentTemplate = page switch
        {
            KeybindingsSettingsViewModel => (DataTemplate)Resources["CategoryList"],
            KeybindingsListViewModel => (DataTemplate)Resources["BindingList"],
            _ => null
        };
        PageHost.Content = page;
    }

    public static object PointerActions => MouseGestureSelectorViewModel.AvailableOptions;
    public static VirtualKeyModifiers[] PointerModifiers { get; } =
        [VirtualKeyModifiers.None, VirtualKeyModifiers.Control, VirtualKeyModifiers.Shift, VirtualKeyModifiers.Menu,
         VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift, VirtualKeyModifiers.Menu | VirtualKeyModifiers.Shift];
}
