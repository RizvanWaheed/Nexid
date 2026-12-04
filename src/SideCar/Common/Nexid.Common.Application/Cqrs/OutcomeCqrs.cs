using System.Text;
using Nexid.Common.Contracts;

namespace Nexid.Common.Cqrs;

/// <summary>
/// Transport-neutral result of a handler whose answer is more than a value (created/accepted/no-content, a problem with
/// a machine-readable code, a file, a redirect). The Api layer maps it to an HTTP result with <c>ToHttpResult()</c>;
/// the Application layer never references ASP.NET Core.
/// </summary>
public sealed class OutcomeCqrs
{
    private OutcomeCqrs(OutcomeKindCqrs kind) => Kind = kind;

    public OutcomeKindCqrs Kind { get; }
    public object? Value { get; private init; }
    public string? Location { get; private init; }
    public int? StatusCode { get; private init; }
    public string? ProblemCode { get; private init; }
    public string? ProblemTitle { get; private init; }
    public string? Text { get; private init; }
    public byte[]? Bytes { get; private init; }
    public string? ContentType { get; private init; }
    public string? FileName { get; private init; }
    public bool Permanent { get; private init; }

    public static OutcomeCqrs Ok(object? value = null) => new(OutcomeKindCqrs.Ok) { Value = value };

    public static OutcomeCqrs Created(string? location, object? value = null) => new(OutcomeKindCqrs.Created) { Location = location, Value = value };

    public static OutcomeCqrs Accepted(string? location = null, object? value = null) => new(OutcomeKindCqrs.Accepted) { Location = location, Value = value };

    public static OutcomeCqrs NoContent() => new(OutcomeKindCqrs.NoContent);

    public static OutcomeCqrs NotFound(object? value = null) => new(OutcomeKindCqrs.NotFound) { Value = value };

    /// <summary>RFC 9457 problem details with an extension <c>code</c> the UI can switch on.</summary>
    public static OutcomeCqrs Problem(int status, string code, string title) =>
        new(OutcomeKindCqrs.Problem) { StatusCode = status, ProblemCode = code, ProblemTitle = title };

    public static OutcomeCqrs Content(string content, string? contentType = null, int? statusCode = null) =>
        new(OutcomeKindCqrs.Content) { Text = content, ContentType = contentType, StatusCode = statusCode };

    public static OutcomeCqrs File(byte[] contents, string? contentType = null, string? fileName = null) =>
        new(OutcomeKindCqrs.File) { Bytes = contents, ContentType = contentType, FileName = fileName };

    public static OutcomeCqrs Redirect(string url, bool permanent = false) => new(OutcomeKindCqrs.Redirect) { Location = url, Permanent = permanent };

    public static OutcomeCqrs Empty { get; } = new(OutcomeKindCqrs.Empty);

    /// <summary>UTF-8 (with BOM, for spreadsheet tools) CSV download of the public properties of <typeparamref name="T"/>.</summary>
    public static OutcomeCqrs Csv<T>(IEnumerable<T> rows, string fileName) =>
        File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(CsvWriterContracts.Write(rows))).ToArray(), "text/csv", fileName);
}
