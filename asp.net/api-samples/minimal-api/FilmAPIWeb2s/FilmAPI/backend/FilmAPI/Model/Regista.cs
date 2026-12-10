using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FilmAPI.Model;

public class Regista
{
	//REGISTA(Id, Nome, Cognome, Nazionalità) 
	public int Id { get; set; }
	[MaxLength(100)]
	public string Nome { get; set; } = null!;
	[MaxLength(100)]
	public string Cognome { get; set; } = null!;
	[MaxLength(50)]
	public string Nazionalità { get; set; } = null!;
	//collection property
	//1 regista ---> n film
	public List<Film> Films { get; set; } = [];
}
