using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace PizzaStoreV3.ModelDTO;

public class PizzaInputDTO
{
    [MaxLength(120)]
    [Description("The name of the pizza")]
    public string? Name { get; set; }
    [Description("Description of the pizza")]
    public string? Description { get; set; }
}
