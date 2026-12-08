using Nodify.Interactivity;
using System.Windows.Input;
using MouseGesture = Nodify.Interactivity.MouseGesture;

namespace ScenarioConsumer.WpfReference;

/// <summary>Adds Ctrl+left-drag panning to the standard Nodify editor gestures.</summary>
internal sealed class ScenarioEditorGestures : EditorGestures
{
    private readonly InputGesture _cutting;

    public ScenarioEditorGestures()
    {
        _cutting = Editor.Cutting.Value;
        Editor.Selection.Invert.Unbind();
        Editor.Pan.Value = new AnyGesture(Editor.Pan.Value,
            new MouseGesture(MouseAction.LeftClick, ModifierKeys.Control, ignoreModifierKeysOnRelease: true));
    }

    internal void SetCuttingEnabled(bool enabled)
    {
        if (enabled)
        {
            Editor.Cutting.Value = _cutting;
        }
        else
        {
            Editor.Cutting.Unbind();
        }
    }
}
