using System.Text.Json;
using System.Text.Json.Nodes;
using Lib.Modules.Storages.Entities.Schema;
using Lib.Shared.Exceptions;

namespace Lib.Modules.Storages.Services;

public static class StorageConfigNormalizer
{
    private static readonly JsonDocumentOptions ParseOptions = new() { AllowDuplicateProperties = false };

    public static string Normalize(StorageConfigSchema schema, string config, string? currentConfig = null)
    {
        var values = Parse(config);
        var currentValues = currentConfig is null ? [] : Parse(currentConfig);

        foreach (var field in schema.Fields)
        {
            var value = values[field.Key];
            if (value is null && field.Type is SchemaFieldType.Password)
            {
                value = currentValues[field.Key]?.DeepClone();
            }

            values.Remove(field.Key);
            if (IsEmpty(value) && field.Required && field.Type is not SchemaFieldType.Boolean)
            {
                throw new BadRequestException($"Field '{field.Key}' is required");
            }

            if (value is null) continue;

            var error = field.Validate(JsonSerializer.SerializeToElement(value));
            if (error is not null) throw new BadRequestException($"Field '{field.Key}' {error}");
            values[field.Key] = value;
        }

        return values.ToJsonString();
    }

    private static JsonObject Parse(string config)
    {
        try
        {
            if (JsonNode.Parse(config, documentOptions: ParseOptions) is JsonObject values) return values;
        }
        catch (JsonException ex)
        {
            throw new BadRequestException("Storage config is not valid JSON", ex);
        }

        throw new BadRequestException("Storage config must be a JSON object");
    }

    private static bool IsEmpty(JsonNode? value)
    {
        return value is null || (value.GetValueKind() is JsonValueKind.String && value.GetValue<string>().Length == 0);
    }
}
