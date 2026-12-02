using Microsoft.EntityFrameworkCore;

namespace AziendaAPI.Model;

[PrimaryKey(nameof(SviluppatoreId), nameof(ProdottoId))]
public class SviluppaProdotto
{
    public int ProdottoId { get; set; }

    // Modifica il vincolo di integrità referenziale da Cascade (default) a Restrict
    [DeleteBehavior(DeleteBehavior.Restrict)]
    public Prodotto Prodotto { get; set; } = null!;

    public int SviluppatoreId { get; set; }

    [DeleteBehavior(DeleteBehavior.Restrict)]
    public Sviluppatore Sviluppatore { get; set; } = null!;
}
