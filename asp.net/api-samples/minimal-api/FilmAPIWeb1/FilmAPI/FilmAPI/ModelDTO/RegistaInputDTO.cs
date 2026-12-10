using System.ComponentModel.DataAnnotations;

namespace FilmAPI.ModelDTO;

public class RegistaInputDTO
{
    [Required, MaxLength(100)]
    public string Nome { get; set; } = null!;
    [Required, MaxLength(100)]
    public string Cognome { get; set; } = null!;
    [Required, MaxLength(50)]
    public string Nazionalità { get; set; } = null!;
}
