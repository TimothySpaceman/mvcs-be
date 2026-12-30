using Lib.Modules.Storages.Entities.Schema;

namespace Tests.Storages;

public class StorageConfigSchemaBuilderTests
{
    [Fact]
    public void KeepsFieldsInOrder()
    {
        var schema = new StorageConfigSchemaBuilder()
            .AddText("host", "Host", required: true)
            .AddNumber("port", "Port", min: 1, max: 65535)
            .AddPassword("password", "Password")
            .Build();

        Assert.Equal(["host", "port", "password"], schema.Fields.Select(f => f.Key));
        Assert.Equal(
            [SchemaFieldType.Text, SchemaFieldType.Number, SchemaFieldType.Password],
            schema.Fields.Select(f => f.Type)
        );
        Assert.True(schema.Fields[0].Required);
    }

    [Fact]
    public void BuiltSchemaIsNotAffectedByBuilder()
    {
        var builder = new StorageConfigSchemaBuilder().AddText("host", "Host");
        var schema = builder.Build();

        builder.AddText("username", "Username");

        Assert.Single(schema.Fields);
    }

    [Fact]
    public void RejectsInvalidSchema()
    {
        var builder = new StorageConfigSchemaBuilder();

        Assert.Throws<InvalidOperationException>(() => builder.Build());
        Assert.Throws<ArgumentException>(() => builder.AddNumber("port", "Port", min: 10, max: 1));
        Assert.Throws<ArgumentException>(() => builder.AddSelect("mode", "Mode", []));
        Assert.Throws<ArgumentException>(() => builder.AddText("host", "Host").AddText("host", "Host"));
    }
}
