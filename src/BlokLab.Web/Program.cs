using BlokLab.Web;
using BlokLab.Web.Services;
using BlokLab.Web.State;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
builder.Services.AddScoped<BrowserApi>();
builder.Services.AddScoped<Shortcuts>();
builder.Services.AddScoped<EditorState>();

await builder.Build().RunAsync();
