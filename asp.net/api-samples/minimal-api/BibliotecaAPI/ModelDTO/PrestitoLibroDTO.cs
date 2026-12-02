namespace BibliotecaAPI.ModelDTO;

public class PrestitoLibroInputDTO
{
    public int Quantita { get; set; }
}

public class PrestitoLibroDTO
{
    public int LibroId { get; set; }
    public string Titolo { get; set; } = null!;
    public string Autore { get; set; } = null!;
    public int Quantita { get; set; }
}
