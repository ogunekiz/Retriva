using Retriva.Api.Models;

namespace Retriva.Api.Services;

public interface ISemanticCacheService
{
	Task<string?> GetCachedResponseAsync(float[] questionVector, Department department);
	Task SetCacheResponseAsync(string question, float[] questionVector, string response, Department department);
}