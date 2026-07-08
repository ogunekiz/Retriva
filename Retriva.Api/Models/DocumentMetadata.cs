namespace Retriva.Api.Models;

public class DocumentMetadata
{
	public Guid Id { get; set; }
	public string FileName { get; set; } = string.Empty;
	public Department AssociatedDepartment { get; set; }
	public Guid UploadedById { get; set; }
	public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}