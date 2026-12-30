using Lib.Modules.Storages.Entities.Schema;

namespace Lib.Modules.Storages.Definitions;

public interface IStorageTypeDefinition
{
    public string Key { get; }
    public string Label { get; }
    public string Description { get; }

    public StorageConfigSchema BuildConfigSchema();
}
