using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations.Schema;

namespace FilmAPI.Model;

public class Cinema
{
	//CINEMA(Id, Nome, Indirizzo, Città)
	public int Id { get; set; }
	[MaxLength(100)]
	public string Nome { get; set; } = null!;
	[MaxLength(200)]
	public string Indirizzo { get; set; } = null!;
	[MaxLength(100)]
	public string Città { get; set; } = null!;
	public List<Proiezione> Proiezioni { get; set; } = [];
	public List<Film> Films { get; set; } = [];

}
