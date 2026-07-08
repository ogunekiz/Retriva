using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Retriva.Api.Data;
using Retriva.Api.Models;
using Retriva.Api.Services;
using System.Security.Claims;

namespace Retriva.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class DocumentController : ControllerBase
{
	private readonly IDocumentParser _parser;
	private readonly IRagService _ragService;
	private readonly RetrivaDbContext _context;

	public DocumentController(IDocumentParser parser, IRagService ragService, RetrivaDbContext context)
	{
		_parser = parser;
		_ragService = ragService;
		_context = context;
	}

	[HttpPost("upload")]
	public async Task<IActionResult> UploadDocument(IFormFile file, [FromForm] Department targetDepartment)
	{
		if (file == null || file.Length == 0)
			return BadRequest("Geçersiz dosya.");

		var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
		if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
			return Unauthorized();

		var documentMetadata = new DocumentMetadata
		{
			Id = Guid.NewGuid(),
			FileName = file.FileName,
			AssociatedDepartment = targetDepartment,
			UploadedById = userId,
			UploadedAt = DateTime.UtcNow
		};

		_context.DocumentMetadatas.Add(documentMetadata);
		await _context.SaveChangesAsync();

		List<DocumentChunk> chunks;
		using var stream = file.OpenReadStream();

		var extension = Path.GetExtension(file.FileName).ToLower();
		if (extension == ".pdf")
		{
			chunks = await _parser.ParsePdfAsync(stream, documentMetadata.Id, targetDepartment);
		}
		else if (extension == ".xlsx" || extension == ".xls")
		{
			chunks = await _parser.ParseExcelAsync(stream, documentMetadata.Id, targetDepartment);
		}
		else
		{
			return BadRequest("Sadece PDF veya Excel dosyaları desteklenmektedir.");
		}

		await _ragService.StoreDocumentChunksAsync(chunks);

		return Ok(new { Message = "Dosya başarıyla yüklendi, parçalandı ve vektör veri tabanına kaydedildi.", DocumentId = documentMetadata.Id });
	}
}