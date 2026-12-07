using CommunityToolkit.Mvvm.ComponentModel;
using Windows.Foundation;

namespace ContractClient;

public sealed class GroupingSizeModel : ObservableObject
{
    private Size _size;

    public Size Size
    {
        get => _size;
        set => SetProperty(ref _size, value);
    }
}
