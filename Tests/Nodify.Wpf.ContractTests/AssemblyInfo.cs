using Xunit;

// Each case owns an STA, but WPF input and animations also interact with the shared Windows desktop.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
