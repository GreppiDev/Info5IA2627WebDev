using System.ComponentModel.DataAnnotations;

namespace FilmAPI.ModelDTO;

public class CinemaInputDTO
{
    [Required, MaxLength(100)]
    public string Nome { get; set; } = null!;
    [Required, MaxLength(200)]
    public string Indirizzo { get; set; } = null!;
    [Required, MaxLength(100)]
    public string Citta { get; set; } = null!;
}
