using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nexid.Common.Persistence;

public static class JsonColumnPersistence
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };
}
