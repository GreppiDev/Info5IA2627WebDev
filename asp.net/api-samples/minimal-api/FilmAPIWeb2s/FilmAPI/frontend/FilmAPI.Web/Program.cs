using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

var apiBaseUrl = builder.Configuration["Api:BaseUrl"];
if (!Uri.TryCreate(apiBaseUrl, UriKind.Absolute, out var apiUri) ||
    (apiUri.Scheme != Uri.UriSchemeHttp && apiUri.Scheme != Uri.UriSchemeHttps) ||
    apiUri.AbsolutePath != "/" || !string.IsNullOrEmpty(apiUri.Query) ||
    !string.IsNullOrEmpty(apiUri.Fragment) || !string.IsNullOrEmpty(apiUri.UserInfo))
{
    throw new InvalidOperationException("Api:BaseUrl must be an HTTP(S) origin, for example http://localhost:5000.");
}

var app = builder.Build();

app.MapGet("/api-config", (HttpContext context) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return Results.Ok(new { baseUrl = apiUri.GetLeftPart(UriPartial.Authority) });
});

var pages = new PhysicalFileProvider(Path.Combine(app.Environment.WebRootPath, "pages"));
app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = pages });
app.UseStaticFiles();
app.UseStaticFiles(new StaticFileOptions { FileProvider = pages });

app.Run();
