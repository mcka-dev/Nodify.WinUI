using System.ComponentModel;
using System.Windows;

namespace Nodify.Wpf.ContractTests;

internal sealed class GraphNode : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public Point Location
    {
        get;
        set
        {
            if (field == value)
                return;

            field = value;
            PropertyChanged?.Invoke(this, new(nameof(Location)));
        }
    }
}
