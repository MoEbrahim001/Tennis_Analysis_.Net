using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using tennis.webapi;
using tennis.core;
using Tennis.Model;
using Tennis.Core;
using tennis.domain.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------------- SERVICES ----------------

// DB
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Controllers & Swagger
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy =
        System.Text.Json.JsonNamingPolicy.CamelCase);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Analysis Store
builder.Services.AddSingleton<IAnalysisStore, InMemoryAnalysisStore>();

// CORS (Angular frontend)
builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy", policy =>
    {
        policy
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithOrigins("http://localhost:4200")
            .AllowCredentials();
    });
});

// Allow very large uploads
builder.Services.Configure<FormOptions>(o =>
{
    o.MultipartBodyLengthLimit = long.MaxValue;
});

// Remove Kestrel size limits
builder.WebHost.ConfigureKestrel(o =>
{
    o.Limits.MaxRequestBodySize = null;
});

// IIS size limits (optional)
builder.Services.Configure<IISServerOptions>(o =>
{
    o.MaxRequestBodySize = int.MaxValue;
});

// HttpClient for Python Analyzer
builder.Services.AddHttpClient<IAnalyzerClient, AnalyzerClient>((sp, client) =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    client.BaseAddress = new Uri(cfg["Analyzer:BaseUrl"]!);   // e.g. http://localhost:8001/
    client.Timeout = TimeSpan.FromMinutes(10);
});

// Metrics services
builder.Services.AddScoped<MetricsIngestService>();
builder.Services.AddScoped<MetricsRepository>();
builder.Services.AddScoped<IAnalyzeService, tennis.core.Services.AnalyzeService>();


var app = builder.Build();

// ---------------- MIDDLEWARE ----------------

// Swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// CORS (must be before routing)
app.UseCors("CorsPolicy");

// Serve static files from wwwroot (if you have any)
app.UseStaticFiles();

// -------- STATIC FILES FOR PYTHON OUTPUT --------
var pythonOutputDir = @"C:\Users\dell\Downloads\tennis-shot-counter\tennis-shot-counter\output";

if (Directory.Exists(pythonOutputDir))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(pythonOutputDir),
        RequestPath = "/output",
        ServeUnknownFileTypes = true // mp4 is known anyway, but this is harmless
    });
}

// Remove request limits per request
app.Use(async (ctx, next) =>
{
    var maxBody = ctx.Features.Get<IHttpMaxRequestBodySizeFeature>();
    if (maxBody != null)
        maxBody.MaxRequestBodySize = null;

    await next();
});

app.UseRouting();

app.UseAuthorization();

// Map controllers
app.MapControllers();

// Redirect root to Swagger
app.MapGet("/", () => Results.Redirect("/swagger"));

app.Run();
