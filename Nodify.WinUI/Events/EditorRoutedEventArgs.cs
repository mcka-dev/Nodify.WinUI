using System;

namespace Nodify.Events;

public abstract class EditorRoutedEventArgs : EventArgs
{
    public bool Handled { get; set; }
}
