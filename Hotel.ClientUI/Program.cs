using Hotel.ClientUI;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiBaseUrl = builder.Configuration["services:apiservice:https:0"]
                 ?? builder.Configuration["services:apiservice:http:0"];

if (string.IsNullOrEmpty(apiBaseUrl))
{
    apiBaseUrl = "https://localhost:5000";
}

builder.Services.AddScoped(sp => new HttpClient
{
    BaseAddress = new Uri(apiBaseUrl)
}); 

await builder.Build().RunAsync();
