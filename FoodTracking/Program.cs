using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using FoodTracking;
using FoodTracking.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<IStorageService, IndexedDbStorageService>();
builder.Services.AddScoped<ProfileStateService>();
builder.Services.AddScoped<JsonImportService>();
builder.Services.AddScoped<JsonExportService>();
builder.Services.AddScoped<ProfileResolver>();
builder.Services.AddScoped<ToastService>();

await builder.Build().RunAsync();
