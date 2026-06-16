using GestaoRH.Application.Features.Bff.Common;
namespace GestaoRH.Application.Common.Interfaces;

public interface IBffDocumentsClient
{
    Task<IReadOnlyCollection<DocumentSummaryDto>> ListAsync(CancellationToken cancellationToken = default);
    Task<DocumentDetailDto?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<DocumentDetailDto?> CreateAsync(DocumentUpsertRequestDto payload, CancellationToken cancellationToken = default);
    Task<DocumentDetailDto?> UpdateAsync(string id, DocumentUpsertRequestDto payload, CancellationToken cancellationToken = default);
    Task DeleteAsync(string id, CancellationToken cancellationToken = default);
}
