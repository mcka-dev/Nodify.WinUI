using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Nodify.Interactivity;
using Windows.System;

namespace Nodify.StateMachine.WinUI;

public sealed class StateMachineEditor : NodifyEditor
{
    static StateMachineEditor()
    {
        EnableCuttingLinePreview = true;
        ConnectorState.EnableToggledConnectingMode = true;
    }

    public StateMachineEditor()
    {
        var gestures = new EditorGestures();
        gestures.Connection.Disconnect.Unbind();
        gestures.Editor.ZoomModifierKey = VirtualKeyModifiers.Control;
        gestures.Editor.PanWithMouseWheel = true;
        InputGestures = gestures;
    }

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is ItemContainer container && item is StateViewModel state)
        {
            container.SetBinding(ItemContainer.LocationProperty, new Binding
            {
                Source = state,
                Path = new PropertyPath(nameof(StateViewModel.Location)),
                Mode = BindingMode.TwoWay
            });
            container.SetBinding(ItemContainer.IsDraggableProperty, new Binding
            {
                Source = state.Graph,
                Path = new PropertyPath(nameof(StateMachineViewModel.CanEdit)),
                Mode = BindingMode.OneWay
            });
            container.SizeChanged += UpdateStateSize;
        }
    }

    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        if (element is ItemContainer container)
        {
            container.SizeChanged -= UpdateStateSize;
            container.ClearValue(ItemContainer.IsDraggableProperty);
            container.ClearValue(ItemContainer.LocationProperty);
        }
        base.ClearContainerForItemOverride(element, item);
    }

    private static void UpdateStateSize(object sender, SizeChangedEventArgs args)
    {
        if (sender is ItemContainer { DataContext: StateViewModel state })
            state.Size = args.NewSize;
    }
}
