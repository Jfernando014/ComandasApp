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
using ComandasApp.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Configuración de Inyección de Dependencias
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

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

// Configuración de CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy",
        policy => policy
        .AllowAnyMethod()
        .AllowAnyHeader()
        .SetIsOriginAllowed((host) => true)
        .AllowCredentials());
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

app.UseHttpsRedirection();
app.UseBlazorFrameworkFiles();
app.UseStaticFiles();

app.UseRouting();

// Mapeo de Endpoints (GraphQL, REST Menú del Día / WhatsApp y SignalR)
app.MapGraphQL();
app.MapDailyMenuEndpoints();
app.MapHub<OrderHub>("/orderhub");

// Fallback para SPA Blazor WebAssembly
app.MapFallbackToFile("index.html");

// Inicialización de BD y Seed formal de categorías, mesas y menú del día
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ComandasDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");
    try
    {
        if (app.Environment.IsDevelopment())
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
