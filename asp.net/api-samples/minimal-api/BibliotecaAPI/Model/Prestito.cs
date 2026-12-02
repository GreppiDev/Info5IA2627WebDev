namespace BibliotecaAPI.Model;

public class Prestito
{
    public int Id { get; set; }
    public int UtenteId { get; set; }
    public DateOnly DataPrestito { get; set; }
    public DateOnly DataScadenza { get; set; }
    public bool Restituito { get; set; }

    public Utente Utente { get; set; } = null!;

    // collection property verso la tabella di collegamento
    public List<PrestitoLibro> PrestitiLibri { get; set; } = [];

    // skip navigation property verso Libro
    public List<Libro> Libri { get; set; } = [];
}
