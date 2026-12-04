using System.Globalization;
using System.Text;

namespace Nexid.Common.Contracts;

/// <summary>Writes rows as CSV (header = property names), neutralising spreadsheet formula injection.</summary>
public static class CsvWriterContracts
{
    public static string Write<T>(IEnumerable<T> rows)
    {
        var props = typeof(T).GetProperties();
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(',', props.Select(p => Escape(p.Name))));
        foreach (var row in rows)
            sb.AppendLine(string.Join(',', props.Select(p => Escape(Convert.ToString(p.GetValue(row), CultureInfo.InvariantCulture)))));
        return sb.ToString();
    }

    private static string Escape(string? value)
    {
        value ??= string.Empty;
        if (value.Length > 0 && "=+-@\t\r".Contains(value[0])) value = "'" + value; // spreadsheet formula injection
        return value.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
    }
}
