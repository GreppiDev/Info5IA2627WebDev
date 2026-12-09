namespace FilmAPI.ModelDTO;

public class FilmDelRegistaInputDTO
{
    public string Titolo { get; set; } = null!;
    public DateTime DataProduzione { get; set; }
    public int Durata { get; set; }
}
