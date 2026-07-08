using Retriva.Api.Models;

namespace Retriva.Api.Services;

public interface IRagService
{
	Task StoreDocumentChunksAsync(List<DocumentChunk> chunks);
}