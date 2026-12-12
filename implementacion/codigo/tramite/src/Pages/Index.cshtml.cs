using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
namespace Tramite.Pages;
public class IndexModel(Repositorio repo) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Texto { get; set; }
    [BindProperty(SupportsGet = true)] public int? Area { get; set; }
    [BindProperty(SupportsGet = true)] public string? Estado { get; set; }
    public List<Expediente> Lista { get; private set; } = [];
    public List<Area> Areas { get; private set; } = [];
    public Dictionary<string, int> Resumen { get; private set; } = [];
    public async Task OnGet() { Areas = await repo.Areas(); Resumen = await repo.Resumen(); Lista = await repo.Buscar(Texto, Area, Estado); }
}
