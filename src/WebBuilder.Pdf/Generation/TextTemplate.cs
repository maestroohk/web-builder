using System.Text;
using System.Text.RegularExpressions;
using WebBuilder.Core.Common;
using WebBuilder.Pdf.Data;

namespace WebBuilder.Pdf.Generation;

/// <summary>Turns "Due {DueDate:d MMM}" into a C# string expression.</summary>
public static partial class TextTemplate
{
    /// <param name="onUnknown">Called with each placeholder that matches no field. It is then printed as typed.</param>
    public static string ToExpression(string text, Scope scope, Action<string> onUnknown)
    {
        var result = new StringBuilder();
        var position = 0;
        var holes = 0;
        BoundField? only = null;

        foreach (Match match in Placeholder().Matches(text))
        {
            var path = match.Groups["path"].Value;
            if (scope.Find(path) is not { } field || field.Shape.Kind is DataKind.Object or DataKind.List or DataKind.Binary)
            {
                onUnknown(path);
                continue;
            }

            AppendLiteral(text[position..match.Index]);
            position = match.Index + match.Length;
            holes++;
            only = field;
            result.Append('{').Append(field.Expression);
            if (match.Groups["format"] is { Success: true } format) result.Append(':').Append(format.Value);
            result.Append('}');
        }

        if (holes == 0) return CSharpText.Literal(text);
        var isWholeText = holes == 1 && Placeholder().Match(text) is { Success: true } first && first.Length == text.Length;
        if (isWholeText && only is { IsNullable: false, Shape.IsString: true }) return only.Expression;

        AppendLiteral(text[position..]);
        return $"$\"{result}\"";

        void AppendLiteral(string literal) => result.Append(CSharpText.Escape(literal).Replace("{", "{{").Replace("}", "}}"));
    }

    public static string Token(string path, DataShape shape) =>
        shape.DefaultFormat is { } format ? $"{{{path}:{format}}}" : $"{{{path}}}";

    /// <summary>Formats are limited to characters that cannot end the placeholder or the string.</summary>
    [GeneratedRegex(@"\{(?<path>[A-Za-z_]\w*(?:\.[A-Za-z_]\w*)*)(?::(?<format>[A-Za-z0-9#.,%/ \-]+))?\}")]
    private static partial Regex Placeholder();
}
