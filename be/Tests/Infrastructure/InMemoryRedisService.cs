using System.Collections.Concurrent;
using System.Text.Json;
using Lib.Infrastructure.Redis;

namespace Tests.Infrastructure;

public class InMemoryRedisService : IRedisService
{
    private readonly ConcurrentDictionary<string, string> _values = new();
    private readonly ConcurrentDictionary<string, List<string>> _lists = new();

    public IEnumerable<string> Keys => _values.Keys.Concat(_lists.Keys);

    public Task<T?> GetAsync<T>(string key)
    {
        return Task.FromResult(_values.TryGetValue(key, out var json) ? JsonSerializer.Deserialize<T>(json) : default);
    }

    public Task SetAsync<T>(string key, T value, TimeSpan? expiry = null)
    {
        _values[key] = JsonSerializer.Serialize(value);
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(string key)
    {
        return Task.FromResult(_values.ContainsKey(key) || _lists.ContainsKey(key));
    }

    public Task<bool> DeleteAsync(string key)
    {
        return Task.FromResult(_values.TryRemove(key, out _) | _lists.TryRemove(key, out _));
    }

    public Task<long> ListPushAsync<T>(string key, T value, TimeSpan? expiry = null)
    {
        var list = _lists.GetOrAdd(key, _ => []);
        list.Add(JsonSerializer.Serialize(value));
        return Task.FromResult((long)list.Count);
    }

    public Task<List<T>> ListGetAllAsync<T>(string key)
    {
        var list = _lists.GetValueOrDefault(key) ?? [];
        return Task.FromResult(list.Select(json => JsonSerializer.Deserialize<T>(json)!).ToList());
    }

    public Task<long> ListLengthAsync(string key)
    {
        return Task.FromResult((long)(_lists.GetValueOrDefault(key)?.Count ?? 0));
    }

    public Task<long> ListPushFrontAsync<T>(string key, T value, TimeSpan? expiry = null) =>
        throw new NotSupportedException();

    public Task<T?> ListPopAsync<T>(string key) => throw new NotSupportedException();
    public Task<T?> ListPopFrontAsync<T>(string key) => throw new NotSupportedException();

    public Task<List<T>> ListRangeAsync<T>(string key, long start = 0, long stop = -1) =>
        throw new NotSupportedException();

    public Task<T?> ListGetByIndexAsync<T>(string key, long index) => throw new NotSupportedException();
    public Task ListSetByIndexAsync<T>(string key, long index, T value) => throw new NotSupportedException();
    public Task<long> ListRemoveAsync<T>(string key, T value) => throw new NotSupportedException();
    public Task ListTrimAsync(string key, long start, long stop) => throw new NotSupportedException();
}
