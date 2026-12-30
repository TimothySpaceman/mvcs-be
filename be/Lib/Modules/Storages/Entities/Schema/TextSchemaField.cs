using System.Text.Json;
using System.Text.RegularExpressions;

namespace Lib.Modules.Storages.Entities.Schema;

public class TextSchemaField : SchemaField
{
    private static readonly TimeSpan PatternTimeout = TimeSpan.FromSeconds(1);

    public int? MinLength { get; init; }
    public int? MaxLength { get; init; }
    public string? Placeholder { get; init; }
    public string? Pattern { get; init; }

    public TextSchemaField()
    {
        Type = SchemaFieldType.Text;
    }

    public override string? Validate(JsonElement value)
    {
        var error = ValidateLength(value, MinLength, MaxLength);
        if (error is not null || Pattern is null) return error;
        return Regex.IsMatch(value.GetString()!, $"^(?:{Pattern})$", RegexOptions.None, PatternTimeout)
            ? null
            : "has an invalid format";
    }
}
