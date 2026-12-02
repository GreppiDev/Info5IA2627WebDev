using System.ComponentModel.DataAnnotations.Schema;

namespace BibliotecaAPI.Model;

public class Utente
{
    public int Id { get; set; }

    [Column(TypeName = "nvarchar(60)")]
    public string Nome { get; set; } = null!;

    [Column(TypeName = "nvarchar(60)")]
    public string Cognome { get; set; } = null!;

    [Column(TypeName = "nvarchar(120)")]
    public string Email { get; set; } = null!;

    public List<Prestito> Prestiti { get; set; } = [];
}
