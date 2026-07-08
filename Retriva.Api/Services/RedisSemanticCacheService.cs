using StackExchange.Redis;

namespace Retriva.Api.Services
{
	public class RedisSemanticCacheService : ISemanticCacheService
	{
		private readonly IConnectionMultiplexer _redis;
		private const string IndexName = "retriva_cache_idx";

		private IDatabase Db => _redis.GetDatabase();

		public RedisSemanticCacheService(IConnectionMultiplexer redis)
		{
			_redis = redis;
			InitializeIndex();
		}

		private void InitializeIndex()
		{
			try
			{
				Db.Execute("FT.CREATE", IndexName,
						"ON", "HASH",
						"PREFIX", "1", "cache:",
						"SCHEMA",
						"department", "TAG",
						"vector", "VECTOR", "HNSW",
								"10",
								"TYPE", "FLOAT32",
								"DIM", "384",
								"DISTANCE_METRIC", "COSINE",
								"M", "16",
								"EF_CONSTRUCTION", "200"
				);
				Console.WriteLine($"[Redis Başarılı]: '{IndexName}' indeksi başarıyla oluşturuldu.");
			}
			catch (RedisServerException ex) when (ex.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase))
			{

			}
			catch (Exception ex)
			{
				Console.WriteLine($"[Redis İndeks Hatası]: {ex.Message}");
			}
		}

		public async Task<string?> GetCachedResponseAsync(float[] queryVector, Models.Department department)
		{
			try
			{
				byte[] byteArray = new byte[queryVector.Length * sizeof(float)];
				Buffer.BlockCopy(queryVector, 0, byteArray, 0, byteArray.Length);

				string deptStr = department.ToString().ToLower().Trim();

				var query = $"(@department:{{{deptStr}}}) => [KNN 1 @vector $vec AS vector_score]";

				var rawReply = await Db.ExecuteAsync("FT.SEARCH", IndexName, query,
						"PARAMS", "2", "vec", byteArray,
						"SORTBY", "vector_score", "ASC",
						"DIALECT", "2"
				);

				if (rawReply == null || rawReply.IsNull)
				{
					Console.WriteLine("[Redis Cache]: MISS - Yanıt boş veya geçersiz.");
					return null;
				}

				var replyArray = (RedisResult[])rawReply;

				long count = 0;
				if (replyArray.Length > 7)
				{
					long.TryParse(replyArray[7].ToString(), out count);
				}

				if (count == 0)
				{
					Console.WriteLine($"[Redis Cache]: MISS - Eşleşen kayıt sayısı 0 (Filtreye takıldı).");
					return null;
				}

				var resultsNode = replyArray[5];
				if (resultsNode.IsNull) return null;

				var resultsArray = (RedisResult[])resultsNode;
				if (resultsArray.Length == 0) return null;

				string? answer = null;
				double score = 1.0;

				string rawResultStr = resultsNode.ToString();

				var docArray = (RedisResult[])resultsArray[0];

				for (int i = 0; i < docArray.Length; i++)
				{
					string itemStr = docArray[i].ToString();

					if (docArray[i].Type == ResultType.MultiBulk)
					{
						var subArray = (RedisResult[])docArray[i];
						for (int j = 0; j < subArray.Length; j++)
						{
							if (subArray[j].Type == ResultType.MultiBulk)
							{
								var innerArray = (RedisResult[])subArray[j];
								for (int k = 0; k < innerArray.Length; k += 2)
								{
									if (k + 1 >= innerArray.Length) break;

									string key = innerArray[k].ToString();
									if (key == "response")
									{
										answer = innerArray[k + 1].ToString();
									}
									else if (key == "vector_score")
									{
										double.TryParse(innerArray[k + 1].ToString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out score);
									}
								}
							}
							else if (j + 1 < subArray.Length)
							{
								string key = subArray[j].ToString();
								if (key == "response") answer = subArray[j + 1].ToString();
								else if (key == "vector_score") double.TryParse(subArray[j + 1].ToString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out score);
							}
						}
					}
				}

				if (answer != null && score <= 0.35)
				{
					Console.WriteLine($"[Redis Cache HIT]: Skor: {score:F4} - Bilgi önbellekten getirildi.");
					return answer;
				}

				Console.WriteLine($"[Redis Cache]: MISS - En yakın kayıt skor eşiğini geçemedi veya veri okunamadı. Skor: {score:F4}");
				return null;
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[Redis Cache Arama Hatası]: {ex.Message}");
				return null;
			}
		}

		public async Task SetCacheResponseAsync(string question, float[] queryVector, string response, Models.Department department)
		{
			try
			{
				string cacheKey = $"cache:{Guid.NewGuid()}";

				byte[] byteArray = new byte[queryVector.Length * sizeof(float)];
				Buffer.BlockCopy(queryVector, 0, byteArray, 0, byteArray.Length);

				await Db.HashSetAsync(cacheKey, new HashEntry[]
				{
						new("question", question),
						new("department", department.ToString().ToLower().Trim()),
						new("vector", byteArray),
						new("response", response)
				});

				Console.WriteLine($"[Redis Cache Kayıt]: '{question}' başarıyla cache'lendi.");
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[Redis Cache Yazma Hatası]: {ex.Message}");
			}
		}
	}
}