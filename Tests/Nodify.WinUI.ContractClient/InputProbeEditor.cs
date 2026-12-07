using Nodify;
using Nodify.Interactivity;

namespace ContractClient;

public sealed partial class InputProbeEditor : NodifyEditor
{
    internal InputProcessor Processor => InputProcessor;
}
