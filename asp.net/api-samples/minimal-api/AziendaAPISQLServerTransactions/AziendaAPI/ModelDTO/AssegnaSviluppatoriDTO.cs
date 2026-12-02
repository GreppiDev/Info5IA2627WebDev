namespace AziendaAPI.ModelDTO;

public class AssegnaSviluppatoriDTO
{
    public List<int> SviluppatoreIds { get; set; } = [];
    public bool Atomico { get; set; } = true;
}

public class AssegnaSviluppatoriResultDTO
{
    public int ProdottoId { get; set; }
    public List<int> SviluppatoriAssegnati { get; set; } = [];
    public List<string> SviluppatoriSaltati { get; set; } = [];
}
