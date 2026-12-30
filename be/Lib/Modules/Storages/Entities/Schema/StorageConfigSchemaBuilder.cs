namespace Lib.Modules.Storages.Entities.Schema;

public class StorageConfigSchemaBuilder
{
    private readonly List<SchemaField> _fields = [];

    public StorageConfigSchemaBuilder AddText(
        string key,
        string label,
        bool required = false,
        string? description = null,
        string? placeholder = null,
        int? minLength = null,
        int? maxLength = null,
        string? pattern = null
    )
    {
        return AddField(new TextSchemaField
        {
            Key = key,
            Label = label,
            Required = required,
            Description = description,
            Placeholder = placeholder,
            MinLength = minLength,
            MaxLength = maxLength,
            Pattern = pattern
        });
    }

    public StorageConfigSchemaBuilder AddPassword(
        string key,
        string label,
        bool required = false,
        string? description = null,
        string? placeholder = null,
        int? minLength = null,
        int? maxLength = null
    )
    {
        return AddField(new PasswordSchemaField
        {
            Key = key,
            Label = label,
            Required = required,
            Description = description,
            Placeholder = placeholder,
            MinLength = minLength,
            MaxLength = maxLength
        });
    }

    public StorageConfigSchemaBuilder AddNumber(
        string key,
        string label,
        bool required = false,
        string? description = null,
        string? placeholder = null,
        double? min = null,
        double? max = null,
        double? step = null
    )
    {
        if (min > max) throw new ArgumentException($"Min value of field '{key}' is greater than max value");

        return AddField(new NumberSchemaField
        {
            Key = key,
            Label = label,
            Required = required,
            Description = description,
            Placeholder = placeholder,
            Min = min,
            Max = max,
            Step = step
        });
    }

    public StorageConfigSchemaBuilder AddBoolean(
        string key,
        string label,
        bool required = false,
        string? description = null,
        bool defaultValue = false
    )
    {
        return AddField(new BooleanSchemaField
        {
            Key = key,
            Label = label,
            Required = required,
            Description = description,
            DefaultValue = defaultValue
        });
    }

    public StorageConfigSchemaBuilder AddSelect(
        string key,
        string label,
        IReadOnlyList<SelectSchemaFieldOption> options,
        bool required = false,
        string? description = null,
        string? placeholder = null
    )
    {
        if (options.Count == 0) throw new ArgumentException($"Select field '{key}' has no options");

        return AddField(new SelectSchemaField
        {
            Key = key,
            Label = label,
            Required = required,
            Description = description,
            Placeholder = placeholder,
            Options = options
        });
    }

    public StorageConfigSchema Build()
    {
        if (_fields.Count == 0) throw new InvalidOperationException("Cannot build a config schema without fields");
        return new StorageConfigSchema { Fields = _fields.ToList() };
    }

    private StorageConfigSchemaBuilder AddField(SchemaField field)
    {
        if (_fields.Any(f => f.Key == field.Key))
        {
            throw new ArgumentException($"Field '{field.Key}' is already added to the config schema");
        }

        _fields.Add(field);
        return this;
    }
}
