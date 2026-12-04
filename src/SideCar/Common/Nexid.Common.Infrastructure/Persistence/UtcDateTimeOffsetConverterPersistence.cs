using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Nexid.Common.Persistence;

/// <summary>Stores DateTimeOffset as UTC DATETIME(6) on MySQL, which has no time-zone-aware column type.</summary>
public sealed class UtcDateTimeOffsetConverterPersistence() : ValueConverter<DateTimeOffset, DateTime>(
    v => v.UtcDateTime,
    v => new DateTimeOffset(DateTime.SpecifyKind(v, DateTimeKind.Utc)));
