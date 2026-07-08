using ExcelDataReader;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using Retriva.Api.Models;
using System.Text;

namespace Retriva.Api.Services;

public class DocumentParser : IDocumentParser
{
	public async Task<List<DocumentChunk>> ParsePdfAsync(Stream fileStream, Guid documentId, Department department)
	{
		var chunks = new List<DocumentChunk>();

		await Task.Run(() =>
		{
			using var pdfReader = new PdfReader(fileStream);
			using var pdfDocument = new PdfDocument(pdfReader);

			for (int pageNum = 1; pageNum <= pdfDocument.GetNumberOfPages(); pageNum++)
			{
				var page = pdfDocument.GetPage(pageNum);
				string text = PdfTextExtractor.GetTextFromPage(page);

				if (string.IsNullOrWhiteSpace(text)) continue;

				chunks.Add(new DocumentChunk
				{
					DocumentId = documentId,
					Text = text.Trim(),
					Department = department,
					PageOrRowNumber = pageNum
				});
			}
		});

		return chunks;
	}

	public async Task<List<DocumentChunk>> ParseExcelAsync(Stream fileStream, Guid documentId, Department department)
	{
		var chunks = new List<DocumentChunk>();

		await Task.Run(() =>
		{
			Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

			using var reader = ExcelReaderFactory.CreateReader(fileStream);
			int rowNumber = 0;

			while (reader.Read())
			{
				rowNumber++;
				var rowBuilder = new StringBuilder();

				for (int i = 0; i < reader.FieldCount; i++)
				{
					var value = reader.GetValue(i)?.ToString();
					if (!string.IsNullOrWhiteSpace(value))
					{
						rowBuilder.Append(value + " ");
					}
				}

				string rowText = rowBuilder.ToString().Trim();
				if (string.IsNullOrWhiteSpace(rowText)) continue;

				chunks.Add(new DocumentChunk
				{
					DocumentId = documentId,
					Text = rowText,
					Department = department,
					PageOrRowNumber = rowNumber
				});
			}
		});

		return chunks;
	}
}