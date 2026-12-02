using BibliotecaAPI.Model;

namespace BibliotecaAPI.ModelDTO;

public class LibroInputDTO
{
    public string? Titolo { get; set; }
    public string? Autore { get; set; }
    public int CopieDisponibili { get; set; }
}

public class LibroDTO
{
    public int Id { get; set; }
    public string Titolo { get; set; } = null!;
    public string Autore { get; set; } = null!;
    public int CopieDisponibili { get; set; }

    public LibroDTO() { }

    public LibroDTO(Libro libro) =>
        (Id, Titolo, Autore, CopieDisponibili) =
        (libro.Id, libro.Titolo, libro.Autore, libro.CopieDisponibili);
}
