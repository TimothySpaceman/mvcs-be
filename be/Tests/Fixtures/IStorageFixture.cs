using Lib.Modules.Storages.Entities;

namespace Tests.Fixtures;

public interface IStorageFixture : IAsyncLifetime
{
    public Storage CreateStorage(string root = "");
    public Storage CreateUnreachableStorage();
}
