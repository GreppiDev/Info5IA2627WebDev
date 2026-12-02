using BibliotecaAPI.Model;

namespace BibliotecaAPI.ModelDTO;

public class PrestitoInputDTO
{
    public DateOnly? DataPrestito { get; set; }
    public DateOnly? DataScadenza { get; set; }
    public bool Restituito { get; set; }
}

public class PrestitoDTO
{
    public int Id { get; set; }
    public int UtenteId { get; set; }
    public DateOnly DataPrestito { get; set; }
    public DateOnly DataScadenza { get; set; }
    public bool Restituito { get; set; }

    public PrestitoDTO() { }

    public PrestitoDTO(Prestito prestito) =>
        (Id, UtenteId, DataPrestito, DataScadenza, Restituito) =
        (prestito.Id, prestito.UtenteId, prestito.DataPrestito, prestito.DataScadenza, prestito.Restituito);
}
