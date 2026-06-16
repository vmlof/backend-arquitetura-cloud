namespace GestaoRH.Application.Features.Bff.Common;

public record PersonSummaryDto(
    int Id,
    string Name,
    string Role,
    string Department,
    string Email,
    string Status);

public record PersonDetailDto(
    int Id,
    string Name,
    string Role,
    string Department,
    string Email,
    string Status,
    string Summary,
    DateTimeOffset LastUpdatedAtUtc,
    string Source);

public record DocumentSummaryDto(
    string Id,
    string Title,
    string EmployeeName,
    string Department,
    string Status,
    int PendingSignatures,
    string Description,
    DateTimeOffset UpdatedAtUtc);

public record DocumentDetailDto(
    string Id,
    string Title,
    string EmployeeName,
    string Department,
    string Status,
    int PendingSignatures,
    string Description,
    DateTimeOffset LastUpdatedAtUtc,
    string Source);

public record DocumentUpsertRequestDto(
    string Title,
    string EmployeeName,
    string Department,
    string Status,
    int PendingSignatures,
    string Description);

public record EnrichmentSummaryDto(
    string Message,
    int TotalPeople,
    int TotalDocuments,
    DateTimeOffset GeneratedAtUtc,
    string Source);

public record AggregatedDataResponseDto(
    IReadOnlyCollection<PersonSummaryDto> People,
    IReadOnlyCollection<DocumentSummaryDto> Documents,
    EnrichmentSummaryDto FunctionData,
    DateTimeOffset AggregatedAtUtc,
    string Client);
