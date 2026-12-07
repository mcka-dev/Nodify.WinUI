using System.Windows.Input;
using System.Windows.Interop;
using Nodify.Interactivity;
using Xunit;

namespace Nodify.Wpf.ContractTests;

public sealed class CompositeGestureContractTests
{
    [Fact]
    public Task CompositeGesturesUseAnyAndAllAndKeepReferenceAcrossRemapping() => StaThread.Run(() =>
    {
        var editor = new NodifyEditor();
        using var source = new HwndSource(new HwndSourceParameters("Nodify gesture contract"));
        var input = new KeyEventArgs(Keyboard.PrimaryDevice, source, Environment.TickCount, Key.F4)
        {
            RoutedEvent = Keyboard.KeyDownEvent
        };
        var match = new KeyGesture(Key.F4);
        var mismatch = new KeyGesture(Key.F5);
        Assert.True(new AnyGesture(mismatch, match).Matches(editor, input));
        Assert.False(new AllGestures(match, mismatch).Matches(editor, input));
        Assert.True(new AllGestures(match, match).Matches(editor, input));

        var reference = mismatch.AsRef();
        var composite = new AnyGesture(reference, mismatch);
        Assert.False(composite.Matches(editor, input));
        reference.Value = match;
        Assert.True(composite.Matches(editor, input));
        reference.Unbind();
        Assert.False(composite.Matches(editor, input));
    });
}
