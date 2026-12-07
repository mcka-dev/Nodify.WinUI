namespace Nodify.Interactivity;

/// <summary>Identifies a built-in or application-defined keyboard navigation layer.</summary>
public class KeyboardNavigationLayerId
{
    public static readonly KeyboardNavigationLayerId Nodes = new();
    public static readonly KeyboardNavigationLayerId Connections = new();
    public static readonly KeyboardNavigationLayerId Decorators = new();
}
