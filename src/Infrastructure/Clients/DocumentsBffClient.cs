using GestaoRH.Application.Common.Interfaces;
using GestaoRH.Application.Features.Bff.Common;
using GestaoRH.Infrastructure.Configuration;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;
using System.Text.Json;

namespace GestaoRH.Infrastructure.Clients;

public class DocumentsBffClient : IBffDocumentsClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _httpClient;
    private readonly DownstreamServicesOptions _options;

    public DocumentsBffClient(HttpClient httpClient, IOptions<DownstreamServicesOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<IReadOnlyCollection<DocumentSummaryDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        if (_options.UseMocks || _options.UseDocumentsMocks)
        {
            return
            [
                new("101", "Contrato de Admissao", "Ana Souza", "Admissao", "pending", 1, "Contrato inicial do colaborador.", DateTimeOffset.UtcNow.AddDays(-4)),
                new("102", "Termo de Ferias", "Carlos Lima", "People", "completed", 0, "Registro do fluxo de ferias aprovado.", DateTimeOffset.UtcNow.AddDays(-2)),
                new("103", "Atestado Medico", "Marina Costa", "Saude Ocupacional", "partially_signed", 2, "Atestado em revisao do RH.", DateTimeOffset.UtcNow.AddHours(-8))
            ];
        }

        EnsureConfigured(_options.DocumentsBaseUrl, "DocumentsBaseUrl");
        using var httpResponse = await _httpClient.GetAsync("", cancellationToken);
        await EnsureSuccessWithDetailsAsync(httpResponse, cancellationToken);

        var response = await httpResponse.Content.ReadFromJsonAsync<IReadOnlyCollection<DocumentsServiceDocumentDto>>(JsonOptions, cancellationToken)
            ?? [];

        return response.Select(MapToSummary).ToList();
    }

    public async Task<DocumentDetailDto?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        if (_options.UseMocks || _options.UseDocumentsMocks)
        {
            var documents = await ListAsync(cancellationToken);
            return documents
                .Where(x => x.Id == id)
                .Select(x => new DocumentDetailDto(
                    x.Id,
                    x.Title,
                    x.EmployeeName,
                    x.Department,
                    x.Status,
                    x.PendingSignatures,
                    x.Description,
                    DateTimeOffset.UtcNow.AddMinutes(-30),
                    "mock-documents-service"))
                .FirstOrDefault();
        }

        EnsureConfigured(_options.DocumentsBaseUrl, "DocumentsBaseUrl");
        using var httpResponse = await _httpClient.GetAsync($"{id}", cancellationToken);
        if (httpResponse.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessWithDetailsAsync(httpResponse, cancellationToken);
        var response = await httpResponse.Content.ReadFromJsonAsync<DocumentsServiceDocumentDto>(JsonOptions, cancellationToken);
        return response is null ? null : MapToDetail(response);
    }

    public Task<DocumentDetailDto?> CreateAsync(DocumentUpsertRequestDto payload, CancellationToken cancellationToken = default)
    {
        if (_options.UseMocks || _options.UseDocumentsMocks)
        {
            var now = DateTimeOffset.UtcNow;
            return Task.FromResult<DocumentDetailDto?>(new DocumentDetailDto(
                "999",
                payload.Title,
                payload.EmployeeName,
                payload.Department,
                payload.Status,
                payload.PendingSignatures,
                payload.Description,
                now,
                "mock-documents-service"));
        }

        return SendAsync(HttpMethod.Post, "", payload, cancellationToken);
    }

    public Task<DocumentDetailDto?> UpdateAsync(string id, DocumentUpsertRequestDto payload, CancellationToken cancellationToken = default)
    {
        if (_options.UseMocks || _options.UseDocumentsMocks)
        {
            return Task.FromResult<DocumentDetailDto?>(new DocumentDetailDto(
                id,
                payload.Title,
                payload.EmployeeName,
                payload.Department,
                payload.Status,
                payload.PendingSignatures,
                payload.Description,
                DateTimeOffset.UtcNow,
                "mock-documents-service"));
        }

        return SendAsync(HttpMethod.Put, $"{id}", payload, cancellationToken);
    }

    public async Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        if (_options.UseMocks || _options.UseDocumentsMocks)
        {
            await Task.CompletedTask;
            return;
        }

        EnsureConfigured(_options.DocumentsBaseUrl, "DocumentsBaseUrl");
        using var response = await _httpClient.DeleteAsync($"{id}", cancellationToken);
        await EnsureSuccessWithDetailsAsync(response, cancellationToken);
    }

    private async Task<DocumentDetailDto?> SendAsync(HttpMethod method, string path, DocumentUpsertRequestDto payload, CancellationToken cancellationToken)
    {
        EnsureConfigured(_options.DocumentsBaseUrl, "DocumentsBaseUrl");
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(MapToServiceRequest(payload), options: JsonOptions) };
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessWithDetailsAsync(response, cancellationToken);
        var downstreamResponse = await response.Content.ReadFromJsonAsync<DocumentsServiceDocumentDto>(JsonOptions, cancellationToken);
        return downstreamResponse is null ? null : MapToDetail(downstreamResponse);
    }

    private static async Task EnsureSuccessWithDetailsAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        var detail = string.IsNullOrWhiteSpace(responseBody) ? "Sem detalhes retornados pelo downstream." : responseBody;

        throw new InvalidOperationException(
            $"Documents downstream retornou {(int)response.StatusCode} ({response.ReasonPhrase}). Body: {detail}");
    }

    private static void EnsureConfigured(string? url, string settingName)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            throw new InvalidOperationException($"Configure DownstreamServices:{settingName} para usar o BFF sem mocks.");
        }
    }

    private static DocumentSummaryDto MapToSummary(DocumentsServiceDocumentDto document)
    {
        return new DocumentSummaryDto(
            document.Id,
            document.Title,
            document.OwnerName,
            document.Category,
            document.Status,
            document.PendingSignatures,
            document.Content,
            document.UpdatedAtUtc);
    }

    private static DocumentDetailDto MapToDetail(DocumentsServiceDocumentDto document)
    {
        return new DocumentDetailDto(
            document.Id,
            document.Title,
            document.OwnerName,
            document.Category,
            document.Status,
            document.PendingSignatures,
            document.Content,
            document.UpdatedAtUtc,
            "documents-mongodb-service");
    }

    private static DocumentsServiceUpsertRequestDto MapToServiceRequest(DocumentUpsertRequestDto payload)
    {
        var normalizedTitle = payload.Title?.Trim() ?? string.Empty;
        var normalizedEmployeeName = payload.EmployeeName?.Trim() ?? string.Empty;
        var normalizedDepartment = payload.Department?.Trim() ?? string.Empty;
        var normalizedStatus = payload.Status?.Trim() ?? string.Empty;
        var normalizedDescription = payload.Description?.Trim() ?? string.Empty;
        var ownerId = BuildOwnerId(normalizedEmployeeName);

        return new DocumentsServiceUpsertRequestDto(
            normalizedTitle,
            normalizedDepartment,
            ownerId,
            normalizedEmployeeName,
            normalizedStatus,
            payload.PendingSignatures,
            normalizedDescription,
            []);
    }

    private static string BuildOwnerId(string employeeName)
    {
        var chars = employeeName
            .ToLowerInvariant()
            .Select(ch => char.IsLetterOrDigit(ch) ? ch : '-')
            .ToArray();

        var compact = new string(chars).Trim('-');
        while (compact.Contains("--", StringComparison.Ordinal))
        {
            compact = compact.Replace("--", "-", StringComparison.Ordinal);
        }

        return string.IsNullOrWhiteSpace(compact) ? $"owner-{Guid.NewGuid():N}" : compact;
    }

    private sealed record DocumentsServiceDocumentDto(
        string Id,
        string Title,
        string Category,
        string OwnerId,
        string OwnerName,
        string Status,
        int PendingSignatures,
        string Content,
        IReadOnlyCollection<string> Tags,
        DateTimeOffset CreatedAtUtc,
        DateTimeOffset UpdatedAtUtc);

    private sealed record DocumentsServiceUpsertRequestDto(
        string Title,
        string Category,
        string OwnerId,
        string OwnerName,
        string Status,
        int PendingSignatures,
        string Content,
        IReadOnlyCollection<string> Tags);
}
