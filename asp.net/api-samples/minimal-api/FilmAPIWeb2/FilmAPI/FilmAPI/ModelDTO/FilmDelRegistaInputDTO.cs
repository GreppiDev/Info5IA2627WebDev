using System.ComponentModel.DataAnnotations;

namespace FilmAPI.ModelDTO;

public class FilmDelRegistaInputDTO
{
    [Required, MaxLength(200)]
    public string Titolo { get; set; } = null!;
    public DateTime DataProduzione { get; set; }
    public int Durata { get; set; }
}
