namespace Retriva.Api.Models;

public class DocumentChunk
{
	public string Id { get; set; } = Guid.NewGuid().ToString();
	public Guid DocumentId { get; set; }
	public string Text { get; set; } = string.Empty;
	public Department Department { get; set; }
	public int PageOrRowNumber { get; set; }
}