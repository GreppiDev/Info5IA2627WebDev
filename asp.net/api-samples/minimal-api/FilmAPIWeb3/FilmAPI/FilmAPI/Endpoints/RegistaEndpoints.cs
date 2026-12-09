using System;
using FilmAPI.Data;
using FilmAPI.Model;
using FilmAPI.ModelDTO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FilmAPI.Endpoints;

public static class RegistaEndpoints
{
	public static RouteGroupBuilder MapRegistaEndpoints(this RouteGroupBuilder group)
	{

		//GET /registi/tmdb/{tmdbId}
		//restituisce il regista con il TmdbId specificato
		group.MapGet("/registi/tmdb/{tmdbId}", async (FilmDbContext db, int tmdbId) =>
		{
			var regista = await db.Registi.FirstOrDefaultAsync(r => r.TmdbId == tmdbId);
			if (regista is null)
			{
				return Results.NotFound();
			}
			return Results.Ok(new RegistaDTO(regista));
		});
		
		//GET /registi/{id}/films
		//restituisce tutti i film del regista con l'id specificato
		group.MapGet("/registi/{id}/films", async (FilmDbContext db, int id) =>
		{
			//verifico che il regista con l'id specificato esista
			Regista? regista = await db.Registi.FindAsync(id);
			if (regista is null)
			{
				return Results.NotFound();
			}
			//il regista esiste e recupero i suoi films
			var filmsDelRegista = await db.Films.Where(f => f.RegistaId == regista.Id).Select(f => new FilmDTO(f)).AsNoTracking().ToListAsync();
			return Results.Ok(filmsDelRegista);
		});

		//POST /registi/{id}/films
		//aggiunge un film al regista con l'id specificato
		group.MapPost("/registi/{id}/films", async (FilmDbContext db, int id, FilmDelRegistaInputDTO input) =>
		{
			//verifico che il regista con l'id specificato esista
			Regista? regista = await db.Registi.FindAsync(id);
			if (regista is null)
			{
				return Results.NotFound($"Il regista con l'id = {id} non esiste");
			}
			//creo un oggetto film
			Film film = new()
			{
				Titolo = input.Titolo,
				DataProduzione = input.DataProduzione,
				Durata = input.Durata,
				RegistaId = regista.Id
			};
			//salvo il film
			db.Films.Add(film);
			await db.SaveChangesAsync();
			return Results.Created($"/api/films/{film.Id}", new FilmDTO(film));

		});
		//GET /registi
		//restituisce tutti i registi
		_ = group.MapGet("/registi", async (FilmDbContext db, [FromQuery(Name = "cognome")] string? cognome) =>
		{
			if (cognome is not null)
			{
				return Results.Ok(await db.Registi.Where(r => r.Cognome.Contains(cognome)).Select(r => new RegistaDTO(r)).AsNoTracking().ToListAsync());
			}
			return Results.Ok(await db.Registi.Select(r => new RegistaDTO(r)).AsNoTracking().ToListAsync());
		});



		//GET /registi/{id}
		//restituisce il regista con l'id specificato
		group.MapGet("/registi/{id}", async (FilmDbContext db, int id) =>
		{
			Regista? regista = await db.Registi.FindAsync(id);
			if (regista is null)
			{
				return Results.NotFound();
			}
			return Results.Ok(new RegistaDTO(regista));
		});
		//POST /registi
		//crea un nuovo regista
		group.MapPost("/registi", async (FilmDbContext db, RegistaInputDTO input) =>
		{
			//creo il regista a partire dal DTO di input
			Regista regista = new()
			{
				Nome = input.Nome,
				Cognome = input.Cognome,
				Nazionalità = input.Nazionalità,
				TmdbId = input.TmdbId
			};
			
			// Check if director with same TmdbId already exists
			if (input.TmdbId.HasValue)
			{
				var existingRegista = await db.Registi
					.FirstOrDefaultAsync(r => r.TmdbId == input.TmdbId);
				if (existingRegista != null)
				{
					return Results.Conflict($"Director with TmdbId {input.TmdbId} already exists");
				}
			}
			//aggiungo il regista al DB
			db.Registi.Add(regista);
			//salvo le modifiche
			await db.SaveChangesAsync();
			return Results.Created($"/api/registi/{regista.Id}", new RegistaDTO(regista));
		});
		//PUT /registi/{id}
		//modifica il regista con l'id specificato
		group.MapPut("/registi/{id}", async (FilmDbContext db, int id, RegistaInputDTO input) =>
		{
			//verifico che il regista esista
			Regista? regista = await db.Registi.FindAsync(id);
			if (regista is null)
			{
				return Results.NotFound();
			}
			//aggiorno i campi del regista
			regista.Nome = input.Nome;
			regista.Cognome = input.Cognome;
			regista.Nazionalità = input.Nazionalità;
			// Check if director with same TmdbId already exists
			if (input.TmdbId.HasValue)
			{
				var existingRegista = await db.Registi
					.FirstOrDefaultAsync(r => r.TmdbId == input.TmdbId && r.Id != id);
				if (existingRegista != null)
				{
					return Results.Conflict($"Director with TmdbId {input.TmdbId} already exists");
				}
			}
			regista.TmdbId = input.TmdbId;
			//salvo le modifiche
			await db.SaveChangesAsync();
			return Results.NoContent();
		});

		//DELETE /registi/{id}
		//elimina il regista con l'id specificato
		group.MapDelete("/registi/{id}", async (FilmDbContext db, int id) =>
		{
			//verifico che il regista esista
			Regista? regista = await db.Registi.FindAsync(id);
			if (regista is null)
			{
				return Results.NotFound();
			}
			//rimuovo il regista
			db.Registi.Remove(regista);
			//effettuo le modifiche nel database
			await db.SaveChangesAsync();
			//restituisco il codice di 
			return Results.NoContent();
		});

		return group;
	}

}
