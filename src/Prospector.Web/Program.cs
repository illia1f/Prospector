using Prospector.Application;
using Prospector.Infrastructure;
using Prospector.Web.Components;
using Prospector.Web.Components.Shared;
using Prospector.Web.Services;
using MudBlazor;
using MudBlazor.Services;

// The published wwwroot sits next to the dll; the default content root (the current directory) misses it when the app
// is started from another folder, e.g. the Docker image's /app, and every stylesheet comes back empty.
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
});

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddMudServices(options =>
{
    // Bottom centre: the bottom right corner belongs to the pager of every list (PagedList).
    options.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.BottomCenter;
    options.SnackbarConfiguration.SnackbarVariant = Variant.Outlined;
    options.SnackbarConfiguration.ShowCloseIcon = true;
    options.SnackbarConfiguration.VisibleStateDuration = 4000;
});
builder.Services.AddApplication().AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<UiActions>();
builder.Services.AddScoped<PageSizeChoice>();

var app = builder.Build();
await app.Services.InitializeDatabaseAsync();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

await app.RunAsync();
