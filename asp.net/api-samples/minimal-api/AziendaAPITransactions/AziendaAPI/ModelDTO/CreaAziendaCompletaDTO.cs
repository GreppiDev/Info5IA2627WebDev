namespace AziendaAPI.ModelDTO;

public class CreaAziendaCompletaDTO
{
    public string Nome { get; set; } = null!;
    public string? Indirizzo { get; set; }
    public List<ProdottoInputDTO> Prodotti { get; set; } = [];
    public List<SviluppatoreInputDTO> Sviluppatori { get; set; } = [];
    public bool AssociaTuttiGliSviluppatoriAiProdotti { get; set; }
}

public class AziendaCompletaResultDTO
{
    public AziendaDTO Azienda { get; set; } = null!;
    public List<ProdottoDTO> Prodotti { get; set; } = [];
    public List<SviluppatoreDTO> Sviluppatori { get; set; } = [];
    public int AssociazioniCreate { get; set; }
}
