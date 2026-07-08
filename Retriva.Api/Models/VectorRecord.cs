namespace Retriva.Api.Models;

public class VectorRecord
{
	public Guid Id { get; set; }
	public Guid DocumentId { get; set; }
	public string Text { get; set; } = string.Empty;
	public Department Department { get; set; }
	public float[] Embedding { get; set; } = Array.Empty<float>();
	public int PageOrRowNumber { get; set; }
}