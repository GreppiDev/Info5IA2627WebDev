using System.ComponentModel.DataAnnotations.Schema;

namespace BibliotecaAPI.Model;

public class Libro
{
    public int Id { get; set; }

    [Column(TypeName = "nvarchar(150)")]
    public string Titolo { get; set; } = null!;

    [Column(TypeName = "nvarchar(100)")]
    public string Autore { get; set; } = null!;

    public int CopieDisponibili { get; set; }

    // collection property verso la tabella di collegamento
    public List<PrestitoLibro> PrestitiLibri { get; set; } = [];

    // skip navigation property verso Prestito
    public List<Prestito> Prestiti { get; set; } = [];
}
