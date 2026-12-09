using System;
using FilmAPI.Data;
using FilmAPI.Model;
using FilmAPI.ModelDTO;
using Microsoft.EntityFrameworkCore;

namespace FilmAPI.Endpoints;

public static class FilmEndpoints
{
	public static RouteGroupBuilder MapFilmEndpoints(this RouteGroupBuilder group)
	{
		//GET /films/tmdb/{tmdbId}
		//restituisce il film con il TmdbId specificato
		group.MapGet("/films/tmdb/{tmdbId}", async (FilmDbContext db, int tmdbId) =>
		{
			var film = await db.Films.FirstOrDefaultAsync(f => f.TmdbId == tmdbId);
			if (film is null)
			{
				return Results.NotFound();
			}
			return Results.Ok(new FilmDTO(film));
		});
		
		//GET /films
		//restituisce tutti i film
		group.MapGet("/films", async (FilmDbContext db)=> Results.Ok(await db.Films.Select(f =>new FilmDTO(f)).AsNoTracking().ToListAsync()));

		//GET /films/{id}
		//restituisce il film con l'id specificato
		group.MapGet("/films/{id}", async (FilmDbContext db, int id)=>
		{
			Film? film = await db.Films.FindAsync(id);
			if(film is null)
			{
				return Results.NotFound();
			}
			return Results.Ok(new FilmDTO(film));
		});

		//PUT /films/{id} 
		//modifica il film con l'id specificato
		group.MapPut("/films/{id}", async (FilmDbContext db, int id, FilmInputDTO input)=>
		{
			//verifico che il film con l'id specificato esista
			Film? film = await db.Films.FindAsync(id);
			if(film is null)
			{
				return Results.NotFound();
			}
			//modifico il film
			film.Titolo = input.Titolo;
			film.RegistaId = input.RegistaId;
			film.Durata = input.Durata;
			film.DataProduzione = input.DataProduzione;
			if(input.TmdbId.HasValue)
			{
				// Check if film with same TmdbId already exists
				var existingFilm = await db.Films
					.FirstOrDefaultAsync(f => f.TmdbId == input.TmdbId && f.Id != id);
				if (existingFilm != null)
				{
					return Results.Conflict($"Film with TmdbId {input.TmdbId} already exists in the database");
				}
			}
			film.TmdbId = input.TmdbId;
			//salvo il film modificato
			await db.SaveChangesAsync();
			//restituisco la risposta
			return Results.NoContent();
		});
		
		//POST /films
		//crea un nuovo film
		group.MapPost("/films", async (FilmDbContext db, FilmInputDTO input)=>
		{
			// Check if film with same TmdbId already exists
			if (input.TmdbId.HasValue)
			{
				var existingFilm = await db.Films
					.FirstOrDefaultAsync(f => f.TmdbId == input.TmdbId);
				if (existingFilm != null)
				{
					return Results.Conflict($"Film with TmdbId {input.TmdbId} already exists in the database");
				}
			}
		
			//creo un nuovo film
			Film film = new()
			{
				Titolo = input.Titolo,
				RegistaId = input.RegistaId,
				Durata = input.Durata,
				DataProduzione = input.DataProduzione,
				TmdbId = input.TmdbId
			};
			//aggiungo il film al database
			db.Films.Add(film);
			await db.SaveChangesAsync();
			//restituisco la risposta
			return Results.Created($"/api/films/{film.Id}", new FilmDTO(film));
		});

		//DELETE /films/{id}
		//elimina il film con l'id specificato
		group.MapDelete("/films/{id}", async (FilmDbContext db, int id) => 
		{
			//verifico che il film con l'id specificato esista
			Film? film = await db.Films.FindAsync(id);
			if( film is null)
			{
				return Results.NotFound();
			}
			//elimino il film
			db.Remove(film);
			await db.SaveChangesAsync();
			//restituisco la risposta
			return Results.NoContent();
		});
		
		return group;
	}

}
