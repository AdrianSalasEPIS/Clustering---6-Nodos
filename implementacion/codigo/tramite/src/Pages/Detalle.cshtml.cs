using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
namespace Tramite.Pages;
public class DetalleModel(Repositorio repo) : PageModel
{
    public Expediente? Exp { get; private set; }
    public List<Movimiento> Historial { get; private set; } = [];
    public List<Area> Areas { get; private set; } = [];
    public async Task<IActionResult> OnGet(int id)
    {
        (Exp, Historial) = await repo.Detalle(id);
        if (Exp is null) return NotFound();
        Areas = await repo.Areas();
        return Page();
    }
    static string? Obs(string? o) => string.IsNullOrWhiteSpace(o) ? null : o.Trim()[..Math.Min(o.Trim().Length, 300)];
    public async Task<IActionResult> OnPostDerivar(int id, int destino, string? obs)
    {
        if ((await repo.Areas()).All(a => a.Id != destino)) return BadRequest();
        await repo.Derivar(id, destino, Obs(obs));
        return RedirectToPage(new { id });
    }
    public async Task<IActionResult> OnPostEstado(int id, string estado, string? obs)
    {
        if (!Repositorio.Estados.Contains(estado)) return BadRequest();
        await repo.CambiarEstado(id, estado, Obs(obs));
        return RedirectToPage(new { id });
    }
}
