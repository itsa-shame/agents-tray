namespace AgentsTray.SwiftGen.Model;

/// <summary>A Swift type expression as a property, a parameter or a result uses it.</summary>
public abstract record SwiftType
{
    public abstract string Render();

    /// <summary>Whether a missing value reads as empty (an array or a dictionary that is not optional).</summary>
    public virtual string? EmptyValue => null;

    public sealed record Named(string Name) : SwiftType
    {
        public override string Render()
        {
            return Name;
        }
    }

    public sealed record Optional(SwiftType Wrapped) : SwiftType
    {
        public override string Render()
        {
            return Wrapped.Render() + "?";
        }
    }

    public sealed record Array(SwiftType Element) : SwiftType
    {
        public override string? EmptyValue => "[]";

        public override string Render()
        {
            return "[" + Element.Render() + "]";
        }
    }

    public sealed record Dictionary(SwiftType Key, SwiftType Value) : SwiftType
    {
        public override string? EmptyValue => "[:]";

        public override string Render()
        {
            return "[" + Key.Render() + ": " + Value.Render() + "]";
        }
    }
}
