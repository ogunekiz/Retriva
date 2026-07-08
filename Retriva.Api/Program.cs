using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.IdentityModel.Tokens;
using Retriva.Api.Data;
using Retriva.Api.Services;
using StackExchange.Redis;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

var aiConfig = builder.Configuration.GetSection("AIConfig");
bool isUseLocalLLM = aiConfig.GetValue<bool>("IsUseLocalLLM");

builder.Services.AddDbContext<RetrivaDbContext>(options =>
		options.UseNpgsql(builder.Configuration.GetConnectionString("PostgresConnection")));

var jwtSecret = builder.Configuration["Jwt:Secret"]!;
var key = Encoding.UTF8.GetBytes(jwtSecret);

builder.Services.AddAuthentication(options =>
{
	options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
	options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
	options.TokenValidationParameters = new TokenValidationParameters
	{
		ValidateIssuer = true,
		ValidateAudience = true,
		ValidateLifetime = true,
		ValidateIssuerSigningKey = true,
		ValidIssuer = builder.Configuration["Jwt:Issuer"],
		ValidAudience = builder.Configuration["Jwt:Audience"],
		IssuerSigningKey = new SymmetricSecurityKey(key),
		ClockSkew = TimeSpan.Zero
	};
});

builder.Services.AddControllers();

builder.Services.AddScoped<IDocumentParser, DocumentParser>();

builder.Services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(sp =>
		new OllamaEmbeddingGenerator(new Uri("http://localhost:11434"), "all-minilm"));

builder.Services.AddScoped<IRagService, RagService>();

builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
	var configOptions = new ConfigurationOptions
	{
		EndPoints = { "127.0.0.1:6379" },
		AbortOnConnectFail = false,
		ConnectTimeout = 15000,
		SyncTimeout = 15000,
		KeepAlive = 30,
		ReconnectRetryPolicy = new LinearRetry(5000)
	};

	return ConnectionMultiplexer.Connect(configOptions);
});

builder.Services.AddSingleton<ISemanticCacheService, RedisSemanticCacheService>();

builder.Services.AddHttpClient();

if (isUseLocalLLM)
{
	var localEndpoint = aiConfig.GetValue<string>("LocalEndpoint") ?? "http://localhost:11434";
	var localModelId = aiConfig.GetValue<string>("LocalModelId") ?? "llama3";

	IChatClient ollamaClient = new OllamaChatClient(new Uri(localEndpoint), localModelId);

	builder.Services.AddSingleton<IChatClient>(ollamaClient);
	Console.WriteLine($"[AI Katmanı]: Docker üzerindeki yerel model ({localModelId}) aktif edildi.");
}
else
{

	builder.Services.AddScoped<IChatClient>(sp =>
{
	var httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();
	var config = sp.GetRequiredService<IConfiguration>();

	var modelName = config["Gemini:Model"] ?? "gemini-2.5-flash";
	var apiKey = config["Gemini:ApiKey"]!;

	var httpClient = httpClientFactory.CreateClient();

	return new GeminiChatClient(httpClient, apiKey, modelName);
});
	Console.WriteLine("[AI Katmanı]: Bulut tabanlı Google Gemini AI aktif edildi.");
}

builder.Services.AddCors(options =>
{
	options.AddPolicy("RetrivaUIPolicy", policy =>
	{
		policy.WithOrigins("http://localhost:4200")
					.AllowAnyHeader()
					.AllowAnyMethod();
	});
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
	app.UseSwagger();
	app.UseSwaggerUI();
}

app.UseCors("RetrivaUIPolicy");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
