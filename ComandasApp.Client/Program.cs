using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ComandasApp.Client;
using ComandasApp.Client.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<ClientAuthService>();
builder.Services.AddScoped<GraphQlClientService>();
builder.Services.AddScoped<ComandasApiService>();
builder.Services.AddScoped<OrderRealtimeService>();
builder.Services.AddScoped<KitchenSoundService>();

await builder.Build().RunAsync();
