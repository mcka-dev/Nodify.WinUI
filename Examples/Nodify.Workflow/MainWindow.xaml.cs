using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Nodify.Workflow.Common;
using Nodify.Workflow.Settings;
using Nodify.Workflow.Shell;
using R3;

namespace Nodify.Workflow;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow
{
    private const double _defaultMainWorkflowWidth = 350;
    private const double _defaultWorkflowsPanelWidth = 220;

    private double _lastMainWorkflowWidth = _defaultMainWorkflowWidth;
    private bool _isZenMode;
    private bool _hasSelectedWorkflow;
    private readonly CompositeDisposable _subscriptions = new();

    static MainWindow()
    {
        NodifyEditor.AutoRegisterConnectionsLayer = false;
    }

    public MainWindow()
    {
        InitializeComponent();

        StateChanged += UpdateMainWindowVisuals;
        Loaded += OnLoaded;
        Closed += OnClosed;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is ApplicationViewModel viewModel)
        {
            _subscriptions.Add(viewModel.IsZenMode.Subscribe(OnZenModeChanged));
            _subscriptions.Add(viewModel.SelectedWorkflow.Subscribe(OnSelectedWorkflowChanged));
            viewModel.SettingsRequested += OpenApplicationSettings;
        }
    }

    private void OnClosed(object? sender, EventArgs args)
    {
        _subscriptions.Dispose();
        if (DataContext is ApplicationViewModel viewModel)
        {
            viewModel.SettingsRequested -= OpenApplicationSettings;
            viewModel.Dispose();
        }
    }

    private void OpenApplicationSettings()
    {
        if (DataContext is not ApplicationViewModel viewModel)
            return;

        var target = Keyboard.FocusedElement as UIElement ?? FocusManager.GetFocusedElement(this) as UIElement;
        using var settings = new ApplicationSettingsViewModel(viewModel.SelectedWorkflow.Value?.EditorGestures);
        new ApplicationSettingsWindow { DataContext = settings, Owner = this }.ShowDialog();
        if (target is { IsVisible: true, IsEnabled: true, Focusable: true } && IsVisible)
        {
            FocusManager.SetFocusedElement(this, target);
            Dispatcher.BeginInvoke(() => Keyboard.Focus(target), DispatcherPriority.Input);
        }
    }

    private void OnZenModeChanged(bool isZenMode)
    {
        _isZenMode = isZenMode;
        UpdateSplitterVisibility();

        if (isZenMode)
        {
            // Save current width before collapsing
            _lastMainWorkflowWidth = MainWorkflowColumn.Width.Value;

            if (_hasSelectedWorkflow)
            {
                AnimateColumnWidth(MainWorkflowColumn, 0);
            }
            AnimateColumnWidth(WorkflowsPanelColumn, 0);
        }
        else
        {
            // Restore to saved width
            if (_hasSelectedWorkflow)
            {
                AnimateColumnWidth(MainWorkflowColumn, _lastMainWorkflowWidth);
            }
            AnimateColumnWidth(WorkflowsPanelColumn, _defaultWorkflowsPanelWidth);
        }
    }

    private void OnSelectedWorkflowChanged(object? selectedWorkflow)
    {
        _hasSelectedWorkflow = selectedWorkflow is not null;
        UpdateSplitterVisibility();

        if (_hasSelectedWorkflow)
        {
            // Reset splitter state: restore columns to their default widths
            SelectedWorkflowColumn.Width = new GridLength(1, GridUnitType.Star);
            MainWorkflowColumn.Width = new GridLength(_defaultMainWorkflowWidth);
        }
        else
        {
            // Save current width and expand to fill remaining space
            if (MainWorkflowColumn.Width.IsAbsolute)
            {
                _lastMainWorkflowWidth = MainWorkflowColumn.Width.Value;
            }
            SelectedWorkflowColumn.Width = new GridLength(0);
            MainWorkflowColumn.Width = new GridLength(1, GridUnitType.Star);
        }
    }

    private void UpdateSplitterVisibility()
    {
        ColumnSplitter.Visibility = _hasSelectedWorkflow && !_isZenMode
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private static void AnimateColumnWidth(ColumnDefinition column, double to)
    {
        column.Animate(ColumnDefinition.WidthProperty, new GridLength(to), new AnimationOptions<GridLength>
        {
            Duration = TimeSpan.FromMilliseconds(250),
            Easing = new CubicEase
            {
                EasingMode = to == 0 ? EasingMode.EaseIn : EasingMode.EaseOut
            }
        });
    }

    private void UpdateMainWindowVisuals(object? sender, EventArgs args)
    {
        BorderThickness = WindowState is WindowState.Maximized ? new Thickness(8) : new Thickness(0);
    }
}
