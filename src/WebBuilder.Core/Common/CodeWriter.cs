using System.Text;

namespace WebBuilder.Core.Common;

/// <summary>An indentation-aware text builder shared by every code generator.</summary>
public sealed class CodeWriter
{
    private const string IndentUnit = "    ";
    private readonly StringBuilder _text = new();
    private int _depth;

    public CodeWriter Line(string text = "")
    {
        if (text.Length > 0)
        {
            for (var i = 0; i < _depth; i++) _text.Append(IndentUnit);
            _text.Append(text);
        }

        _text.Append('\n');
        return this;
    }

    /// <summary>Indents everything written until the returned scope is disposed, then writes <paramref name="close"/>.</summary>
    public IDisposable Indent(string? close = null)
    {
        _depth++;
        return new Scope(this, close);
    }

    /// <summary>Opens a brace block: header, <c>{</c>, indented body, <c>}</c>.</summary>
    public IDisposable Block(string header, string close = "}")
    {
        Line(header);
        Line("{");
        return Indent(close);
    }

    /// <summary>Same as <see cref="Block"/> with the brace on the header's line, as TypeScript and CSS expect.</summary>
    public IDisposable InlineBlock(string header, string close = "}")
    {
        Line(header + " {");
        return Indent(close);
    }

    public override string ToString() => _text.ToString().TrimEnd('\n') + "\n";

    private sealed class Scope(CodeWriter writer, string? close) : IDisposable
    {
        public void Dispose()
        {
            writer._depth--;
            if (close is not null) writer.Line(close);
        }
    }
}
