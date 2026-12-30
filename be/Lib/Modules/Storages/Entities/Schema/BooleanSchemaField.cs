using System.Text.Json;

namespace Lib.Modules.Storages.Entities.Schema;

public class BooleanSchemaField : SchemaField
{
    public bool DefaultValue { get; init; }

    public BooleanSchemaField()
    {
        Type = SchemaFieldType.Boolean;
    }

    public override string? Validate(JsonElement value)
    {
        return value.ValueKind is JsonValueKind.True or JsonValueKind.False ? null : "must be a boolean";
    }
}
