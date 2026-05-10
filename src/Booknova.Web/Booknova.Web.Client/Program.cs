using Booknova.SharedUI;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddMudServices();
builder.Services.AddSharedUIServices(
    builder.Configuration["ApiBaseUrl"] ?? "https://localhost:7001");

await builder.Build().RunAsync();
