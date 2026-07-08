using Microsoft.EntityFrameworkCore;
using Retriva.Api.Models;
using System.Data;

namespace Retriva.Api.Data;

public class RetrivaDbContext : DbContext
{
	public RetrivaDbContext(DbContextOptions<RetrivaDbContext> options) : base(options)
	{
	}

	public DbSet<User> Users => Set<User>();
	public DbSet<DocumentMetadata> DocumentMetadatas => Set<DocumentMetadata>();
	public DbSet<VectorRecord> VectorRecords => Set<VectorRecord>();
	public DbSet<SemanticCache> SemanticCaches => Set<SemanticCache>();

	public async Task<List<VectorRecord>> SearchVectorRecordsAsync(float[] queryVector, string department, int limit = 3)
	{
		var vectorString = "[" + string.Join(",", queryVector.Select(f => f.ToString(System.Globalization.CultureInfo.InvariantCulture))) + "]";

		if (!Enum.TryParse<Department>(department, true, out var deptEnum))
		{
			throw new ArgumentException($"Geçersiz departman bilgisi: {department}");
		}
		int deptValue = (int)deptEnum;

		string sql = @"
    SELECT * FROM ""VectorRecords"" 
    WHERE ""Department"" = {0} 
      AND (""Embedding""::vector <=> {1}::vector) < 0.50
    ORDER BY ""Embedding""::vector <=> {1}::vector 
    LIMIT {2}";

		return await VectorRecords
				.FromSqlRaw(sql, deptValue, vectorString, limit)
				.ToListAsync();
	}

	public async Task<SemanticCache?> SearchSemanticCacheAsync(float[] queryVector, int departmentValue)
	{
		var vectorString = "[" + string.Join(",", queryVector.Select(f => f.ToString(System.Globalization.CultureInfo.InvariantCulture))) + "]";

		string sql = @"
        SELECT * FROM ""SemanticCaches"" 
        WHERE ""Department"" = {0} 
          AND (""Embedding""::vector <=> {1}::vector) < 0.20
        ORDER BY ""Embedding""::vector <=> {1}::vector 
        LIMIT 1";

		var results = await SemanticCaches
				.FromSqlRaw(sql, departmentValue, vectorString)
				.ToListAsync();

		return results.FirstOrDefault();
	}

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		base.OnModelCreating(modelBuilder);

		modelBuilder.HasPostgresExtension("vector");

		modelBuilder.Entity<User>()
				.HasIndex(u => u.Username)
				.IsUnique();
	}
}