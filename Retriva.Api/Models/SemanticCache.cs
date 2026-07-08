namespace Retriva.Api.Models
{
	public class SemanticCache
	{
		public Guid Id { get; set; }
		public string StandardizedQuestion { get; set; } = string.Empty;
		public string Answer { get; set; } = string.Empty;
		public int Department { get; set; }
		public float[] Embedding { get; set; } = Array.Empty<float>();
		public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
	}
}
