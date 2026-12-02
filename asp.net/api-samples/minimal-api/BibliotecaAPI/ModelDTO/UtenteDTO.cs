using BibliotecaAPI.Model;

namespace BibliotecaAPI.ModelDTO;

public class UtenteInputDTO
{
    public string? Nome { get; set; }
    public string? Cognome { get; set; }
    public string? Email { get; set; }
}

public class UtenteDTO
{
    public int Id { get; set; }
    public string Nome { get; set; } = null!;
    public string Cognome { get; set; } = null!;
    public string Email { get; set; } = null!;

    public UtenteDTO() { }

    public UtenteDTO(Utente utente) =>
        (Id, Nome, Cognome, Email) = (utente.Id, utente.Nome, utente.Cognome, utente.Email);
}
