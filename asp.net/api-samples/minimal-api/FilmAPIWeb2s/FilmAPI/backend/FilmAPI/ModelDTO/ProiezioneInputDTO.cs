namespace FilmAPI.ModelDTO;

public class ProiezioneInputDTO
{
    public int CinemaId { get; set; }
    public int FilmId { get; set; }
    public DateOnly Data { get; set; }
    public TimeOnly Ora { get; set; }
}
