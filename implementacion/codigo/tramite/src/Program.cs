using System.Globalization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http.Features;
using Tramite;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();
builder.Services.AddSingleton<Repositorio>();
builder.Services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = 11 * 1024 * 1024);

// Las claves que protegen los formularios se guardan en el disco compartido:
// si el servicio pasa a otro nodo, un formulario abierto sigue siendo válido.
var claves = builder.Configuration["RutaClaves"];
var dp = builder.Services.AddDataProtection().SetApplicationName("Tramite");
if (!string.IsNullOrWhiteSpace(claves)) dp.PersistKeysToFileSystem(new DirectoryInfo(claves));

var cultura = new CultureInfo("es-PE");
CultureInfo.DefaultThreadCurrentCulture = cultura;
CultureInfo.DefaultThreadCurrentUICulture = cultura;

var app = builder.Build();
app.UseExceptionHandler("/SinServicio");
app.Use(async (ctx, siguiente) =>
{
    ctx.Response.Headers["X-Nodo"] = Environment.MachineName;
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    await siguiente();
});
app.UseStaticFiles();
app.MapRazorPages();

// Estado para monitoreo y para la medición de caídas
app.MapGet("/estado", async (Repositorio r) =>
{
    try
    {
        var (nodo, total) = await r.Estado();
        return Results.Ok(new { web = Environment.MachineName, sql = nodo, expedientes = total, hora = DateTime.Now });
    }
    catch (Exception) { return Results.Json(new { web = Environment.MachineName, sql = "sin conexión" }, statusCode: 503); }
});
app.MapGet("/adjunto/{id:int}", async (int id, Repositorio r) =>
    await r.Adjunto(id) is { } a ? Results.File(a.Contenido, "application/pdf", a.Nombre) : Results.NotFound());
app.Run();
