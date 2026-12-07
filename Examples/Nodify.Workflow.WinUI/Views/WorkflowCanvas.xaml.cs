using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Nodify.Workflow.Designer;

namespace Nodify.Workflow.WinUI;

public sealed partial class WorkflowCanvas : UserControl
{
    internal WorkflowEditor Graph => Editor;

    internal WorkflowCanvas(WorkflowDesignerViewModel workflow)
    {
        InitializeComponent();
        DataContext = workflow;
        bool root = workflow is MainWorkflowDesignerViewModel;
        Editor.ItemTemplate = (DataTemplate)Resources[root ? "RootStep" : "ChildStep"];
        Editor.ConnectionTemplate = (DataTemplate)Resources[root ? "RootEdge" : "ChildEdge"];
        ChildTools.Visibility = root ? Visibility.Collapsed : Visibility.Visible;
        Loaded += (_, _) =>
        {
            if (Editor.Workflow == null)
                Editor.Attach(workflow);
        };
    }
}
