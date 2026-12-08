using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Nexid.Auth;
using Nexid.Auth.Biometric.Domain;
using Nexid.Auth.Biometric.Application.Abstractions;
using Nexid.Auth.Biometric.Application.Contracts;
using Nexid.Common.Deployment;

namespace Nexid.Auth.Biometric.Infrastructure.Clients;

/// <summary>
/// Relays enrollment captures and template management to the modality services' internal surface (<c>/internal/biometrics/{slug}</c>) with service tokens
/// carrying the tenant and, for account calls, the acting user. Unreachable services answer 503 instead of throwing.
/// </summary>
public sealed class ModalityClient(IHttpClientFactory factory, DeployedModulesDeployment modules, ILogger<ModalityClient> logger) : IModalityClientAbstractions
{
    public static string ClientName(string service) => "biometric-relay:" + service;

    public static string ServiceOf(string modality) => "bio-" + modality;

    public bool IsDeployed(string modality) => modules.IsDeployed(ServiceOf(modality));

    public async Task<JsonElement?> GetCapabilitiesAsync(string modality, CancellationToken ct)
    {
        var result = await SendAsync(modality, HttpMethod.Get, $"internal/biometrics/{modality}/capabilities", null, ct);
        return result.IsSuccess ? result.Body : null;
    }

    public async Task EnsureUserSubjectAsync(Guid userId, CancellationToken ct)
    {
        var http = factory.CreateClient(ClientName(ServiceNames.BioSubjects));
        using var response = await http.PostAsync($"internal/biometrics/subjects/users/{userId}", null, ct);
        if (response.IsSuccessStatusCode) return;
        var result = await ReadAsync(response, ct);
        throw new BiometricRelayExceptionDomain(result.Reason ?? "The biometric profile could not be created.",
            response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Conflict ? (int)response.StatusCode : 502, result.ReasonCode ?? "subject_unavailable");
    }

    public Task<ModalityResultContracts> EnrollAsync(string modality, Guid subjectId, CaptureUploadContracts capture, CancellationToken ct) =>
        SendAsync(modality, HttpMethod.Post, $"internal/biometrics/{modality}/subjects/{subjectId}/enrollments", Form(capture, null), ct);

    public async Task<JsonElement?> ListTemplatesAsync(string modality, Guid subjectId, CancellationToken ct)
    {
        var result = await SendAsync(modality, HttpMethod.Get, $"internal/biometrics/{modality}/subjects/{subjectId}/templates", null, ct);
        return result.IsSuccess ? result.Body : null;
    }

    public async Task<int> EraseAsync(string modality, Guid subjectId, CancellationToken ct)
    {
        var result = await SendAsync(modality, HttpMethod.Delete, $"internal/biometrics/{modality}/subjects/{subjectId}/templates", null, ct);
        if (!result.IsSuccess && result.Status != 404)
            throw new BiometricRelayExceptionDomain("The biometric service could not remove the templates. Try again.", 502, "biometric_unavailable");
        return result.IsSuccess && result.Body.TryGetProperty("deleted", out var d) ? d.GetInt32() : 0;
    }

    private async Task<ModalityResultContracts> SendAsync(string modality, HttpMethod method, string path, HttpContent? content, CancellationToken ct)
    {
        var service = ServiceOf(modality);
        try
        {
            var http = factory.CreateClient(ClientName(service));
            using var request = new HttpRequestMessage(method, path) { Content = content };
            using var response = await http.SendAsync(request, ct);
            return await ReadAsync(response, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or ModuleNotDeployedExceptionDeployment || ex is TaskCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Biometric service {Service} is unavailable", service);
            return Unavailable();
        }
        finally
        {
            content?.Dispose();
        }
    }

    private static async Task<ModalityResultContracts> ReadAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var raw = await response.Content.ReadAsByteArrayAsync(ct);
        JsonElement body;
        try
        {
            body = raw.Length == 0 ? EmptyObject() : JsonDocument.Parse(raw).RootElement.Clone();
        }
        catch (JsonException)
        {
            body = EmptyObject();
        }
        return new ModalityResultContracts((int)response.StatusCode, body);
    }

    private static MultipartFormDataContent Form(CaptureUploadContracts capture, int? maxCandidates)
    {
        var form = new MultipartFormDataContent();
        foreach (var file in capture.Files)
        {
            var part = new ByteArrayContent(file.Data);
            part.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
            form.Add(part, "images", string.IsNullOrWhiteSpace(file.FileName) ? "capture" : file.FileName);
        }
        if (!string.IsNullOrWhiteSpace(capture.Position)) form.Add(new StringContent(capture.Position), "position");
        form.Add(new StringContent(string.IsNullOrWhiteSpace(capture.Source) ? "Camera" : capture.Source), "source");
        if (maxCandidates is int max) form.Add(new StringContent(max.ToString(System.Globalization.CultureInfo.InvariantCulture)), "maxCandidates");
        return form;
    }

    private static JsonElement EmptyObject() => JsonDocument.Parse("{}").RootElement.Clone();

    private static ModalityResultContracts Unavailable() =>
        new(503, JsonDocument.Parse("""{"code":"biometric_unavailable","title":"The biometric service is unavailable. Try again later."}""").RootElement.Clone());
}
