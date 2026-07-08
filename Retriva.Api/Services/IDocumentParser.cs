using Retriva.Api.Models;

namespace Retriva.Api.Services;

public interface IDocumentParser
{
	Task<List<DocumentChunk>> ParsePdfAsync(Stream fileStream, Guid documentId, Department department);
	Task<List<DocumentChunk>> ParseExcelAsync(Stream fileStream, Guid documentId, Department department);
}