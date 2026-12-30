using System.Text.Json;

namespace Lib.Modules.Storages.Entities.Schema;

public class NumberSchemaField : SchemaField
{
    public double? Min { get; init; }
    public double? Max { get; init; }
    public double? Step { get; init; }
    public string? Placeholder { get; init; }

    public NumberSchemaField()
    {
        Type = SchemaFieldType.Number;
    }

    public override string? Validate(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Number) return "must be a number";

        var number = value.GetDouble();
        if (number < Min) return $"must be at least {Min}";
        if (number > Max) return $"must be at most {Max}";
        if (Step > 0 && !IsWhole((number - (Min ?? 0)) / Step.Value)) return $"must be a multiple of {Step}";
        return null;
    }

    private static bool IsWhole(double value) => Math.Abs(value - Math.Round(value)) < 1e-9;
}
