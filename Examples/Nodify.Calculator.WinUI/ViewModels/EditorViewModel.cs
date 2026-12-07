using System;
using CommunityToolkit.Mvvm.Input;

namespace Nodify.Calculator;

public class EditorViewModel : ObservableObject
{
    private CalculatorViewModel _calculator = new();
    private string? _name;

    public EditorViewModel()
    {
        OpenCalculatorCommand = new RelayCommand<CalculatorViewModel>(
            calculator => OnOpenInnerCalculator?.Invoke(this, calculator!), calculator => calculator != null);
    }

    public event Action<EditorViewModel, CalculatorViewModel>? OnOpenInnerCalculator;
    public EditorViewModel? Parent { get; set; }
    public IRelayCommand<CalculatorViewModel> OpenCalculatorCommand { get; }
    public Guid Id { get; } = Guid.NewGuid();

    public CalculatorViewModel Calculator
    {
        get => _calculator;
        set => SetProperty(ref _calculator, value);
    }

    public string? Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }
}
