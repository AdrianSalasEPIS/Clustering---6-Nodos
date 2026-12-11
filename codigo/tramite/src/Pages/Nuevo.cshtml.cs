using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
namespace Tramite.Pages;
[RequestSizeLimit(11 * 1024 * 1024)]
public class NuevoModel(Repositorio repo) : PageModel
{
    public class Datos
    {
        [Required(ErrorMessage = "Escriba el solicitante."), StringLength(120)] public string Solicitante { get; set; } = "";
        [Required(ErrorMessage = "Escriba el DNI o RUC."), RegularExpression(@"\d{8}|\d{11}", ErrorMessage = "El DNI tiene 8 dígitos y el RUC, 11.")] public string Documento { get; set; } = "";
        [Required(ErrorMessage = "Escriba el asunto."), StringLength(200)] public string Asunto { get; set; } = "";
        [Range(1, 9999, ErrorMessage = "Los folios van de 1 a 9999.")] public int Folios { get; set; } = 1;
    }
    [BindProperty] public Datos D { get; set; } = new();
    [BindProperty] public IFormFile? Pdf { get; set; }
    public async Task<IActionResult> OnPost()
    {
        Archivo? a = null;
        if (Pdf is { Length: > 0 })
        {
            using var m = new MemoryStream();
            await Pdf.CopyToAsync(m);
            var b = m.ToArray();
            if (b.Length > 10 * 1024 * 1024) ModelState.AddModelError("", "El PDF supera los 10 MB.");
            else if (b.Length < 5 || !b.AsSpan(0, 5).SequenceEqual("%PDF-"u8)) ModelState.AddModelError("", "El archivo no es un PDF.");
            else { var n = Path.GetFileName(Pdf.FileName); a = new(n.Length > 150 ? n[^150..] : n, b); }
        }
        if (!ModelState.IsValid) return Page();
        var id = await repo.Registrar(D.Solicitante.Trim(), D.Documento, D.Asunto.Trim(), D.Folios, a);
        return RedirectToPage("Detalle", new { id });
    }
}
