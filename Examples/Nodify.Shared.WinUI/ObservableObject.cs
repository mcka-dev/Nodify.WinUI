using System.Runtime.CompilerServices;

namespace Nodify;

public class ObservableObject : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
{
    protected new virtual bool SetProperty<T>(ref T field, T value, [CallerMemberName] string propertyName = "") =>
        base.SetProperty(ref field, value, propertyName);
}
