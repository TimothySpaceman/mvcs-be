using System.Text.Json;

namespace Lib.Modules.Storages.Entities.Schema;

public enum SchemaFieldType
{
    Text = 0,
    Number = 1,
    Boolean = 2,
    Select = 3,
    Password = 4
}

public abstract class SchemaField
{
    public string Key { get; init; } = null!;
    public string Label { get; init; } = null!;
    public string? Description { get; init; }
    public bool Required { get; init; }
    public SchemaFieldType Type { get; init; }

    public abstract string? Validate(JsonElement value);

    protected static string? ValidateLength(JsonElement value, int? min, int? max)
    {
        if (value.ValueKind != JsonValueKind.String) return "must be a string";

        var length = value.GetString()!.Length;
        if (length < min) return $"must be at least {min} characters long";
        if (length > max) return $"must be at most {max} characters long";
        return null;
    }
}
