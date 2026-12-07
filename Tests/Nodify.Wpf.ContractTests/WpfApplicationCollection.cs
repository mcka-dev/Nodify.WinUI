using Xunit;

namespace Nodify.Wpf.ContractTests;

// The original Shared.ObservableObject captures Application.Current.Dispatcher in its constructor.
[CollectionDefinition(DisableParallelization = true)]
public sealed class WpfApplicationCollection;
