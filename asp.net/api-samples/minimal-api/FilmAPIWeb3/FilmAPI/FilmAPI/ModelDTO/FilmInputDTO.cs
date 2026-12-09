namespace FilmAPI.ModelDTO;

public class FilmInputDTO
{
    public string Titolo { get; set; } = null!;
    public DateTime DataProduzione { get; set; }
    public int Durata { get; set; }
    public int RegistaId { get; set; }
    public int? TmdbId { get; set; }
}
