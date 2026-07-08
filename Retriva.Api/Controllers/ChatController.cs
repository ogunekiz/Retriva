using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;
using Retriva.Api.Data;
using Retriva.Api.Models;
using Retriva.Api.Services;
using System.Net;

namespace Retriva.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ChatController : ControllerBase
{
	private readonly RetrivaDbContext _context;
	private readonly IEmbeddingGenerator<string, Embedding<float>> _embeddingGenerator;
	private readonly ISemanticCacheService _cacheService;
	private readonly IChatClient _chatClient;
	private readonly IConfiguration _configuration;

	public ChatController(RetrivaDbContext context, IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator, ISemanticCacheService cacheService, IChatClient chatClient, IConfiguration configuration)
	{
		_context = context;
		_embeddingGenerator = embeddingGenerator;
		_cacheService = cacheService;
		_chatClient = chatClient;
		_configuration = configuration;
	}

	[HttpPost("ask")]
	public async Task<IActionResult> AskQuestion([FromBody] string question)
	{
		if (string.IsNullOrWhiteSpace(question))
			return BadRequest("Soru boş olamaz.");

		try
		{
			var userDepartment = User.FindFirst("Department")?.Value;
			if (string.IsNullOrEmpty(userDepartment))
				return Unauthorized("Departman bilgisi bulunamadı.");

			if (!Enum.TryParse<Department>(userDepartment, true, out Department currentDepartmentEnum))
			{
				return BadRequest($"Geçersiz departman bilgisi: {userDepartment}");
			}
			int deptValue = (int)currentDepartmentEnum;

			var rawEmbeddingResult = await _embeddingGenerator.GenerateAsync(question);
			var rawQuestionVector = rawEmbeddingResult.Vector.ToArray();

			var normalizationPrompt = $@"Kullanıcının sorduğu soruyu analiz et ve JSON formatında dönüştür.
Dönüşüm kuralları:
1. 'StandardizedQuestion': Soruyu anlamsal aramaya en uygun, yalın ve standart Türkçe bir arama ifadesine dönüştür.
2. 'TargetDepartment': Sorunun içeriğine göre hangi departmanı ilgilendirdiğini şu seçeneklerden biri olarak seç: 'HR', 'Finance', 'IT', 'Legal'

Örnek JSON Çıktısı:
{{
  ""StandardizedQuestion"": ""Maaş ödeme günü"",
  ""TargetDepartment"": ""Finance""
}}

Dönüştürülecek Soru: '{question}'";

			ChatResponse normalizationResult = await _chatClient.GetResponseAsync(new List<ChatMessage>
						{
								new(ChatRole.User, normalizationPrompt)
						}, new ChatOptions
						{
							Temperature = 0.0f,
							ResponseFormat = ChatResponseFormat.Json
						});

			string jsonRaw = normalizationResult.Messages.FirstOrDefault()?.Text?.Trim() ?? "{}";

			string standardizedQuestion = question;
			string targetDepartmentStr = currentDepartmentEnum.ToString();

			try
			{
				using var doc = System.Text.Json.JsonDocument.Parse(jsonRaw);
				var root = doc.RootElement;
				if (root.TryGetProperty("StandardizedQuestion", out var qProp)) standardizedQuestion = qProp.GetString() ?? question;
				if (root.TryGetProperty("TargetDepartment", out var dProp)) targetDepartmentStr = dProp.GetString() ?? targetDepartmentStr;
			}
			catch
			{
				standardizedQuestion = jsonRaw;
			}

			Console.WriteLine($"[Niyet Analizi]: Soru: '{question}' ➔ Standart: '{standardizedQuestion}' | Hedef Departman: '{targetDepartmentStr}'");


			if (!string.Equals(targetDepartmentStr, currentDepartmentEnum.ToString(), StringComparison.OrdinalIgnoreCase))
			{
				var forbiddenMessage = $"Yetki İhlali: Sorduğunuz soru '{targetDepartmentStr}' departmanına ait kuralları içeriyor. Sizin yetki alanınız: '{currentDepartmentEnum}'.";

				return StatusCode(StatusCodes.Status403Forbidden, forbiddenMessage);
			}

			var standardizedEmbeddingResult = await _embeddingGenerator.GenerateAsync(standardizedQuestion);
			var standardizedQuestionVector = standardizedEmbeddingResult.Vector.ToArray();

			var cachedRecord = await _context.SearchSemanticCacheAsync(standardizedQuestionVector, deptValue);
			if (cachedRecord != null)
			{
				return Ok(new { Answer = cachedRecord.Answer, Source = "Kurumsal Semantic Cache (PostgreSQL)" });
			}

			var matchedChunks = await _context.SearchVectorRecordsAsync(rawQuestionVector, currentDepartmentEnum.ToString(), limit: 4);

			if (matchedChunks == null || !matchedChunks.Any())
			{
				return Ok(new { Answer = "Yetkileriniz dahilinde bu soruya cevap verebilecek herhangi bir döküman bulunamadı.", Source = "RAG Guard Barrier" });
			}

			var contextText = string.Join("\n", matchedChunks.Select(c => $"[Döküman]: {c.Text}"));

			var systemPrompt = $@"Sen Retriva kurumsal asistanısın. 
												KESİNLİKLE VE SADECE TÜRKÇE CEVAP VERECEKSİN. İngilizce cevap vermek kesinlikle yasaktır.
												Sadece sana sağlanan şu kurumsal kaynaklara dayanarak cevap ver:
												{contextText}";

			var messages = new List<ChatMessage> { new(ChatRole.System, systemPrompt), new(ChatRole.User, question) };

			ChatResponse aiResult = null!;
			bool isLocal = _configuration.GetValue<bool>("AIConfig:IsUseLocalLLM");

			if (isLocal)
			{
				aiResult = await _chatClient.GetResponseAsync(messages, new ChatOptions { Temperature = 0.3f });
			}
			else
			{
				int maxRetries = 3;
				int delayMilliseconds = 1500;

				for (int retry = 0; retry <= maxRetries; retry++)
				{
					try
					{
						aiResult = await _chatClient.GetResponseAsync(messages, new ChatOptions { Temperature = 0.2f });
						break;
					}
					catch (HttpRequestException ex) when ((ex.Message.Contains("429") || ex.StatusCode == HttpStatusCode.TooManyRequests) && retry < maxRetries)
					{
						Console.WriteLine($"[Gemini Rate Limit - 429]: Hız sınırına takılındı. {delayMilliseconds}ms sonra tekrar deneniyor...");
						await Task.Delay(delayMilliseconds);
						delayMilliseconds *= 2;
					}
				}
			}

			if (aiResult == null)
			{
				return StatusCode(500, "Yapay zeka motorundan yanıt alınamadı.");
			}

			var answer = aiResult.Messages.FirstOrDefault()?.Text ?? "Cevap üretilemedi.";

			bool isTrueNegative = answer.Contains("dökümanlarımda yer almıyor", StringComparison.OrdinalIgnoreCase) ||
														answer.Contains("bilgisi sağlanan kaynaklarda bulunmamaktadır", StringComparison.OrdinalIgnoreCase);

			if (!isTrueNegative)
			{
				var newCache = new SemanticCache
				{
					Id = Guid.NewGuid(),
					StandardizedQuestion = standardizedQuestion,
					Answer = answer,
					Department = deptValue,
					Embedding = standardizedQuestionVector
				};
				_context.SemanticCaches.Add(newCache);
				await _context.SaveChangesAsync();
				Console.WriteLine($"[Cache Kayıt]: '{standardizedQuestion}' Postgres'e yazıldı.");
			}

			string sourceName = isLocal ? $"Local Docker LLM ({_configuration["AIConfig:LocalModelId"]})" : "Google Gemini AI";
			return Ok(new { Answer = answer, Source = sourceName });
		}
		catch (Exception ex)
		{
			Console.WriteLine($"[Kritik Hata]: {ex.ToString()}");
			return StatusCode(500, "Bir hata oluştu.");
		}
	}

}