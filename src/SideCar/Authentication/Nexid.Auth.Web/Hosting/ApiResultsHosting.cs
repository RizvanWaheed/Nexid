using System.Text;
using Microsoft.AspNetCore.Http;
using Nexid.Auth.Contracts;
using Nexid.Auth.Security;
using Nexid.Common.Contracts;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Hosting;

public static class ApiResultsHosting
{
    /// <summary>RFC 9457 problem with a machine-readable <c>code</c> extension (<see cref="ProblemResultsHosting"/>).</summary>
    public static IResult Problem(int status, string code, string title) => ProblemResultsHosting.Problem(status, code, title);

    /// <summary>Only same-origin relative paths are accepted as post-login destinations (open-redirect protection).</summary>
    public static string SafeReturnUrl(string? returnUrl, string fallback = "/account") => ReturnUrlsSecurity.Safe(returnUrl, fallback);

    public static IResult Csv<T>(IEnumerable<T> rows, string fileName) =>
        Results.File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(CsvWriterContracts.Write(rows))).ToArray(), "text/csv", fileName);
}
