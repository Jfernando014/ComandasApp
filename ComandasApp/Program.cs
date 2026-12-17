using ComandasApp.Application;
using ComandasApp.Application.Interfaces.Services;
using ComandasApp.Endpoints;
using ComandasApp.GraphQL.Errors;
using ComandasApp.GraphQL.Mutations;
using ComandasApp.GraphQL.Queries;
using ComandasApp.Hubs;
using ComandasApp.Infrastructure;
using ComandasApp.Infrastructure.Persistence;
using ComandasApp.Infrastructure.Persistence.Seed;
using ComandasApp.Security;
using ComandasApp.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Configuración de Inyección de Dependencias
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSingleton<StaffTokenService>();

// Configuración de SignalR para tiempo real
builder.Services.AddSignalR();
builder.Services.AddScoped<IOrderNotificationService, OrderNotificationService>();

// Configuración de GraphQL (HotChocolate)
builder.Services
    .AddGraphQLServer()
    .AddQueryType<OrderQuery>()
    .AddTypeExtension<MenuQuery>()
    .AddTypeExtension<TableQuery>()
    .AddTypeExtension<AnalyticsQuery>()
    .AddMutationType<OrderMutation>()
    .AddTypeExtension<MenuMutation>()
    .AddTypeExtension<TableMutation>()
    .AddErrorFilter<DomainErrorFilter>()
    .AddSorting();

// Configuración de CORS (configurable por entorno)
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy", policy =>
    {
        policy.AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();

        if (allowedOrigins is { Length: > 0 })
        {
            policy.WithOrigins(allowedOrigins);
        }
        else
        {
            policy.SetIsOriginAllowed(_ => true);
        }
    });
});

var app = builder.Build();

app.UseCors("CorsPolicy");

// Configuración del entorno y archivos de Blazor WebAssembly
if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

if (!string.Equals(Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER"), "true", StringComparison.OrdinalIgnoreCase))
{
    app.UseHttpsRedirection();
}

app.UseBlazorFrameworkFiles();
app.UseStaticFiles();

app.UseRouting();
app.UseMiddleware<StaffBearerAuthMiddleware>();

// Health Check para Docker / Orquestadores
app.MapGet("/health", async (ComandasDbContext db, CancellationToken ct) =>
{
    try
    {
        var canConnect = await db.Database.CanConnectAsync(ct);
        return canConnect
            ? Results.Ok(new { status = "healthy", database = "connected" })
            : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
    catch
    {
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
});

// Mapeo de Endpoints (Auth PIN, GraphQL, REST Menú del Día / WhatsApp y SignalR)
app.MapAuthEndpoints();
app.MapGraphQL();
app.MapDailyMenuEndpoints();
app.MapHub<OrderHub>("/orderhub");

// Fallback para SPA Blazor WebAssembly
app.MapFallbackToFile("index.html");

// Inicialización de BD y Seed formal de categorías, mesas, menú del día y personal
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ComandasDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");
    try
    {
        var autoMigrate = app.Environment.IsDevelopment() ||
            string.Equals(app.Configuration["Database:AutoMigrate"], "true", StringComparison.OrdinalIgnoreCase);

        if (autoMigrate)
        {
            await context.Database.MigrateAsync();
        }
        await ComandasDbSeeder.SeedAsync(context);
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "No se pudo migrar o inicializar la base de datos al arranque. Verifica que PostgreSQL esté activo.");
    }
}

app.Run();
