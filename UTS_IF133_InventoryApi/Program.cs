using Microsoft.EntityFrameworkCore;
using UTS_IF133_InventoryApi.Data;
using UTS_IF133_InventoryApi.Middleware;

var builder = WebApplication.CreateBuilder(args);

// 1) Daftarkan service ke DI container
builder.Services.AddControllers()
    // JSON rusak tetap 400, tapi tanpa pesan internal dari parser System.Text.Json
    .AddJsonOptions(o => o.AllowInputFormatterExceptionMessages = false);
builder.Services.AddOpenApi(); // dokumen OpenAPI di /openapi/v1.json

// Connection string dibaca dari appsettings.json -> ConnectionStrings:DefaultConnection
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Error handling terpusat: semua error keluar sebagai ProblemDetails
builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = ctx =>
    {
        ctx.ProblemDetails.Instance = $"{ctx.HttpContext.Request.Method} {ctx.HttpContext.Request.Path}";
        ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier;
    });
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

// 2) Susun pipeline middleware (urutan penting)
app.UseExceptionHandler();   // paling luar supaya bisa menangkap exception dari semua middleware di bawahnya
app.UseStatusCodePages();    // 404/405 tanpa body (mis. route tidak ada) juga jadi ProblemDetails

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(o => o.SwaggerEndpoint("/openapi/v1.json", "Inventory Product API v1")); // buka /swagger

    // Khusus Development: sengaja memicu exception untuk membuktikan respons 500 tidak membocorkan detail internal.
    app.MapGet("/api/dev/error", () =>
    {
        throw new InvalidOperationException("Rahasia internal: connection string, path file, dll. Tidak boleh bocor.");
    }).ExcludeFromDescription();
}

app.MapControllers();
app.Run();
