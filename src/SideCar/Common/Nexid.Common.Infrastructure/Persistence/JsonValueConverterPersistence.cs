using System.Text.Json;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Nexid.Common.Persistence;

/// <summary>Stores a value as a JSON text column (used where the provider has no native JSON or primitive-collection mapping).</summary>
public sealed class JsonValueConverterPersistence<T>() : ValueConverter<T, string>(
    v => JsonSerializer.Serialize(v, JsonColumnPersistence.Options),
    v => JsonSerializer.Deserialize<T>(v, JsonColumnPersistence.Options)!);
