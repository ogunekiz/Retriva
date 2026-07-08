using Microsoft.Extensions.AI;
using Retriva.Api.Data;
using Retriva.Api.Models;

namespace Retriva.Api.Services;

public class RagService : IRagService
{
	private readonly RetrivaDbContext _context;
	private readonly IEmbeddingGenerator<string, Embedding<float>> _embeddingGenerator;

	public RagService(RetrivaDbContext context, IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator)
	{
		_context = context;
		_embeddingGenerator = embeddingGenerator;
	}

	public async Task StoreDocumentChunksAsync(List<DocumentChunk> chunks)
	{
		foreach (var chunk in chunks)
		{
			var embeddingResult = await _embeddingGenerator.GenerateAsync(chunk.Text);

			var vector = embeddingResult.Vector.ToArray();

			var vectorRecord = new VectorRecord
			{
				Id = Guid.NewGuid(),
				DocumentId = chunk.DocumentId,
				Text = chunk.Text,
				Department = chunk.Department,
				Embedding = vector,
				PageOrRowNumber = chunk.PageOrRowNumber
			};

			_context.VectorRecords.Add(vectorRecord);
		}

		await _context.SaveChangesAsync();
	}
}