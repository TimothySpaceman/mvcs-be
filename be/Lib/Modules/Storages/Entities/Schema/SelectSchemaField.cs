using System.Text.Json;

namespace Lib.Modules.Storages.Entities.Schema;

public record SelectSchemaFieldOption(string Value, string Label);

public class SelectSchemaField : SchemaField
{
    public string? Placeholder { get; init; }
    public IReadOnlyList<SelectSchemaFieldOption> Options { get; init; } = [];

    public SelectSchemaField()
    {
        Type = SchemaFieldType.Select;
    }

    public override string? Validate(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.String) return "must be a string";
        return Options.Any(o => o.Value == value.GetString()) ? null : "has an unknown option";
    }
}
