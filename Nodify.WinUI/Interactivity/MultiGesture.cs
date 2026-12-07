using System;
using Microsoft.UI.Xaml;

namespace Nodify.Interactivity;

public class MultiGesture(MultiGesture.Match match, params InputGesture[] gestures) : InputGesture
{
    public static readonly MultiGesture None = new(Match.Any);

    public enum Match { Any, All }

    public InputGesture[] Gestures { get; } = gestures ?? throw new ArgumentNullException(nameof(gestures));

    public override bool Matches(UIElement targetElement, InputEventArgs inputEventArgs)
    {
        bool all = match == Match.All;
        foreach (var gesture in Gestures)
            if (gesture.Matches(targetElement, inputEventArgs) != all)
                return !all;
        return all;
    }
}
