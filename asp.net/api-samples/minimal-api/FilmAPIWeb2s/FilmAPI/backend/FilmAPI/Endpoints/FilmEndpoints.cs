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
			//salvo il film modificato
			await db.SaveChangesAsync();
			//restituisco la risposta
			return Results.NoContent();
		});
		
		//POST /films
		//crea un nuovo film
		group.MapPost("/films", async (FilmDbContext db, FilmInputDTO input)=>
		{
			//creo un nuovo film
			Film film = new()
			{
				Titolo = input.Titolo,
				RegistaId = input.RegistaId,
				Durata = input.Durata,
				DataProduzione = input.DataProduzione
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
