using System.Collections.Generic;
using Microsoft.UI.Xaml;

namespace Nodify.Automation;

internal sealed partial class NodifyEditorAutomationPeer(NodifyEditor editor) : GraphSelectionAutomationPeer(editor)
{
    public override bool CanSelectMultiple => editor.CanSelectMultipleItems;
    protected override IEnumerable<FrameworkElement> SelectedElements => editor.SelectedContainers;
    protected override string GetClassNameCore() => nameof(NodifyEditor);
}
