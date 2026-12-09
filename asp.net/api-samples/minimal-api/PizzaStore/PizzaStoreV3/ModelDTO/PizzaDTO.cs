using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace PizzaStoreV3.ModelDTO;

public sealed record PizzaDTO(
    [property: Required, Description("The unique identifier for the pizza")] int Id,
    [property: MaxLength(120), Description("The name of the pizza")] string? Name,
    [property: Description("Description of the pizza")] string? Description);
