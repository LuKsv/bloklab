using BlokLab.Editing;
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
builder.Services.AddScoped<AppSettingsStore>();
builder.Services.AddSingleton(Ui.EditorTexts);
builder.Services.AddScoped<EditorState>();
builder.Services.AddScoped<SolutionState>();
builder.Services.AddScoped<StepPlayback>();
builder.Services.AddScoped<LearningMode>();
builder.Services.AddScoped<NotificationCenter>();
builder.Services.AddSingleton<ExampleLibrary>();

await builder.Build().RunAsync();
