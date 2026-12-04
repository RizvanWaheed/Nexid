using System.Text.Json;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Nexid.Common.Persistence;

/// <summary>Change tracking for JSON-converted values: compares and snapshots by serialized form (deep copy).</summary>
public sealed class JsonValueComparerPersistence<T>() : ValueComparer<T>(
    (a, b) => JsonSerializer.Serialize(a, JsonColumnPersistence.Options) == JsonSerializer.Serialize(b, JsonColumnPersistence.Options),
    v => JsonSerializer.Serialize(v, JsonColumnPersistence.Options).GetHashCode(),
    v => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(v, JsonColumnPersistence.Options), JsonColumnPersistence.Options)!);
