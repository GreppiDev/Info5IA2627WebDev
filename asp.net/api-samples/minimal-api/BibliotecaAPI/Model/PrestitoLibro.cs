using Microsoft.EntityFrameworkCore;

namespace BibliotecaAPI.Model;

[PrimaryKey(nameof(PrestitoId), nameof(LibroId))]
public class PrestitoLibro
{
    public int PrestitoId { get; set; }
    public int LibroId { get; set; }
    public int Quantita { get; set; }

    [DeleteBehavior(DeleteBehavior.Cascade)]
    public Prestito Prestito { get; set; } = null!;

    [DeleteBehavior(DeleteBehavior.Restrict)]
    public Libro Libro { get; set; } = null!;
}
