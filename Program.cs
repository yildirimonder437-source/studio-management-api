using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using StudioManagement.Controllers;
using StudioManagement.Repositories;
using StudioManagement.Services;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// Production, Render ve container her zaman sınırlı sınıf demosudur.
var publicDemo = !builder.Environment.IsDevelopment()
    || builder.Configuration.GetValue<bool>("Demo:Public")
    || Environment.GetEnvironmentVariable("RENDER") == "true"
    || Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true";
var provider = builder.Configuration["Storage:Provider"] ?? "Memory";
if (provider is not ("Memory" or "Postgres"))
    throw new InvalidOperationException("Storage:Provider yalnızca Memory veya Postgres olabilir.");
if (publicDemo && provider != "Memory")
    throw new InvalidOperationException("Public demo yalnızca sentetik Memory verisiyle çalışır. Storage__Provider=Memory kullanın.");

var port = Environment.GetEnvironmentVariable("PORT");
if (port is not null)
{
    if (!int.TryParse(port, out var portNumber) || portNumber < 1024 || portNumber > 65535)
        throw new InvalidOperationException("PORT 1024-65535 arasında bir sayı olmalıdır.");
    builder.WebHost.UseUrls($"http://0.0.0.0:{portNumber}");
}

builder.Services.AddControllers(options => options.Filters.Add<ApiExceptionFilter>())
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
            new BadRequestObjectResult(new ValidationProblemDetails(context.ModelState)
            {
                Status = 400,
                Title = "Giriş geçersiz. Alanları ve JSON biçimini kontrol edin."
            });
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Controller'lardaki /// <summary> açıklamaları Swagger'da her endpoint'in altında görünür.
    var xmlFile = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    if (File.Exists(xmlFile)) options.IncludeXmlComments(xmlFile);
});

builder.Services.AddSingleton<StudioClock>();
if (provider == "Memory")
{
    builder.Services.AddSingleton<IStudioRepository>(services =>
        new MockStudioRepository(services.GetRequiredService<StudioClock>(), publicDemo));
}
else
{
    // Bağlantı JSON dosyasından veya komut satırından alınmaz.
    var secretConfiguration = new ConfigurationBuilder();
    if (builder.Environment.IsDevelopment()) secretConfiguration.AddUserSecrets<Program>(optional: true);
    secretConfiguration.AddEnvironmentVariables();
    var connectionString = secretConfiguration.Build().GetConnectionString("StudioDatabase");
    if (string.IsNullOrWhiteSpace(connectionString))
        throw new InvalidOperationException("Postgres seçildi: ConnectionStrings__StudioDatabase ortam değişkenini veya ConnectionStrings:StudioDatabase user-secret değerini ayarlayın.");
    try
    {
        var settings = new NpgsqlConnectionStringBuilder(connectionString)
        {
            IncludeErrorDetail = false,
            LogParameters = false
        };
        builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(settings.ConnectionString));
        builder.Services.AddSingleton<IStudioRepository, PostgresStudioRepository>();
    }
    catch (ArgumentException)
    {
        throw new InvalidOperationException("PostgreSQL bağlantı biçimi geçersiz. Backend bağlantı ayarını kontrol edin.");
    }
}
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<CatalogService>();
builder.Services.AddScoped<SessionService>();
builder.Services.AddScoped<MemberService>();
// Proje kapsamında eklenen servisler: aidat takibi ve tahsilat raporları.
builder.Services.AddScoped<DueService>();
builder.Services.AddScoped<ReportService>();

var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy("React", policy =>
    // DELETE, silme işlemleri (üye, salon, oturum, kayıt, aidat) için eklendi.
    policy.WithOrigins(origins).WithMethods("GET", "POST", "PUT", "DELETE").WithHeaders("Content-Type")));

builder.Services.AddScoped<Supabase.Client>(_ =>
{
    /* builder.Services: API projesinin servis koleksiyonudur.
     AddScoped: her HTTP isteği için yeni bir servis nesnesi oluşturulmasını sağlar.
     Supabase.Client: Supabase API'si ile etkileşim kurmak için kullanılan sınıf.
     _ =>: lambda ifadesi ile Supabase.Client nesnesi oluşturulur.
     Not: Veri katmanı (PostgresStudioRepository) Supabase PostgreSQL'e Npgsql ile bağlanır;
     bu istemci hiçbir sınıfa enjekte edilmediği için oluşturulmaz ve uygulamanın çalışmasını etkilemez. */

    var url = builder.Configuration["Supabase:Url"];
    var key = builder.Configuration["Supabase:Key"];
    
    return new Supabase.Client(url!, key!,
    new Supabase.SupabaseOptions
    {
        AutoConnectRealtime = true,// gerçek zamanlı bağlantı otomatik olarak bağlanmasını sağlar
    }
    );
});
/* SupabaseOptions: Supabase istemcisinin çalışma ayarlarını belirler.
   AutoConnectRealtime = false yazılırsa gerçek zamanlı bağlantı otomatik açılmaz. */

var app = builder.Build();
if (provider == "Postgres")
{
    try
    {
        // Eksik şema veya ulaşılamayan DB, ilk öğrenci isteğini beklemeden anlaşılır hata verir.
        var repository = (PostgresStudioRepository)app.Services.GetRequiredService<IStudioRepository>();
        repository.CheckConnection();
    }
    catch (Exception error) when (error is NpgsqlException or ArgumentException or TimeoutException)
    {
        throw new InvalidOperationException("PostgreSQL bağlantısı/şeması doğrulanamadı. Bağlantıyı, backend rolü yetkilerini ve database/01_schema.sql kurulumunu kontrol edin. Bellek moduna geçilmedi. "
            + $"Ayrıntı: {(error as PostgresException)?.SqlState} {error.Message}", error);
    }
}
if (publicDemo)
{
    app.Use(async (context, next) =>
    {
        var path = context.Request.Path.Value?.TrimEnd('/');
        var allowedPath = string.Equals(path, "/api/dashboard/getDashboardSummary", StringComparison.OrdinalIgnoreCase)
            || string.Equals(path, "/api/sessions/getTodaySessions", StringComparison.OrdinalIgnoreCase);
        var allowedMethod = HttpMethods.IsGet(context.Request.Method)
            || (HttpMethods.IsOptions(context.Request.Method)
                && context.Request.Headers.AccessControlRequestMethod == "GET");
        if (!allowedPath || !allowedMethod)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }
        await next(context);
    });
}
if (app.Environment.IsDevelopment() && !publicDemo)
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseCors("React");
app.MapControllers();
app.Run();
