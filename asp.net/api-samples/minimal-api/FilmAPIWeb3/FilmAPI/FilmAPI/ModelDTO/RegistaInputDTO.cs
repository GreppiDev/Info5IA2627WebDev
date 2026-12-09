namespace FilmAPI.ModelDTO;

public class RegistaInputDTO
{
    public string Nome { get; set; } = null!;
    public string Cognome { get; set; } = null!;
    public string Nazionalità { get; set; } = null!;
    public int? TmdbId { get; set; }
}
