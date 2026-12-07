using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using Xunit;

namespace Nodify.Wpf.ContractTests;

public sealed class TemplatePartsContractTests
{
    [Theory]
    [InlineData("", "<Canvas x:Name='PART_ConnectionsHost' />", "PART_ItemsHost")]
    [InlineData("<Border x:Name='PART_ItemsHost' />", "<Canvas x:Name='PART_ConnectionsHost' />", "PART_ItemsHost")]
    [InlineData("<Canvas x:Name='PART_ItemsHost' />", "", "PART_ConnectionsHost")]
    public Task EditorRejectsATemplateMissingARequiredPart(string items, string connections, string missing) => StaThread.Run(() =>
    {
        var editor = new NodifyEditor
        {
            Template = ReadTemplate(nameof(NodifyEditor), $"<Grid>{items}{connections}</Grid>")
        };
        var failure = Assert.Throws<InvalidOperationException>(() => editor.ApplyTemplate());
        Assert.Contains(missing, failure.Message);
    });

    [Fact]
    public Task NodePortGroupAndStateTemplatesTolerateTheirOptionalPartsBeingAbsent() => StaThread.Run(() =>
    {
        Control[] controls = [new Node(), new GroupingNode(), new StateNode(), new Connector()];
        foreach (var control in controls)
        {
            control.Template = ReadTemplate(control.GetType().Name, "<Border />");
            Assert.True(control.ApplyTemplate());
        }
    });

    private static ControlTemplate ReadTemplate(string type, string visual) => (ControlTemplate)XamlReader.Parse($$"""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                         xmlns:nodify="clr-namespace:Nodify;assembly=Nodify"
                         TargetType="{x:Type nodify:{{type}}}">
            {{visual}}
        </ControlTemplate>
        """);
}
