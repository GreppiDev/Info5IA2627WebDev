namespace AziendaAPI.ModelDTO;

public class TrasferimentoAziendaResultDTO
{
    public int AziendaOrigineId { get; set; }
    public int AziendaDestinazioneId { get; set; }
    public int ProdottiTrasferiti { get; set; }
    public int SviluppatoriTrasferiti { get; set; }
    public bool AziendaOrigineEliminata { get; set; }
}
