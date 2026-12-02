using BibliotecaAPI.Data;
using BibliotecaAPI.Model;
using BibliotecaAPI.ModelDTO;
using Microsoft.EntityFrameworkCore;

namespace BibliotecaAPI.Endpoints;

public static class UtentiEndpoints
{
    public static void MapUtentiEndpoints(this WebApplication app)
    {
        app.MapGet("/utenti", async (AppDbContext db) =>
            Results.Ok(await db.Utenti
                .AsNoTracking()
                .OrderBy(u => u.Id)
                .Select(u => new UtenteDTO(u))
                .ToListAsync()));

        app.MapGet("/utenti/{id:int}", async (AppDbContext db, int id) =>
            await db.Utenti
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == id) is Utente utente
                ? Results.Ok(new UtenteDTO(utente))
                : Results.NotFound());

        app.MapPost("/utenti", async (AppDbContext db, UtenteInputDTO input) =>
        {
            if (string.IsNullOrWhiteSpace(input.Nome) || input.Nome.Length > 60
                || string.IsNullOrWhiteSpace(input.Cognome) || input.Cognome.Length > 60
                || string.IsNullOrWhiteSpace(input.Email) || input.Email.Length > 120)
            {
                return Results.BadRequest("Nome, cognome ed email sono obbligatori.");
            }

            var utente = new Utente
            {
                Nome = input.Nome,
                Cognome = input.Cognome,
                Email = input.Email
            };

            db.Utenti.Add(utente);
            await db.SaveChangesAsync();

            return Results.Created($"/utenti/{utente.Id}", new UtenteDTO(utente));
        });

        app.MapPut("/utenti/{id:int}", async (AppDbContext db, int id, UtenteInputDTO input) =>
        {
            var utente = await db.Utenti.FindAsync(id);
            if (utente is null)
            {
                return Results.NotFound();
            }

            if (string.IsNullOrWhiteSpace(input.Nome) || input.Nome.Length > 60
                || string.IsNullOrWhiteSpace(input.Cognome) || input.Cognome.Length > 60
                || string.IsNullOrWhiteSpace(input.Email) || input.Email.Length > 120)
            {
                return Results.BadRequest("Nome, cognome ed email sono obbligatori.");
            }

            utente.Nome = input.Nome;
            utente.Cognome = input.Cognome;
            utente.Email = input.Email;
            await db.SaveChangesAsync();

            return Results.NoContent();
        });

        app.MapDelete("/utenti/{id:int}", async (AppDbContext db, int id) =>
        {
            var utente = await db.Utenti.FindAsync(id);
            if (utente is null)
            {
                return Results.NotFound();
            }

            db.Utenti.Remove(utente);
            await db.SaveChangesAsync();

            return Results.NoContent();
        });
    }
}
