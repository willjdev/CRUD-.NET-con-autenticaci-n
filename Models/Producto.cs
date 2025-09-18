using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using MiPrimerProyecto.Models;

public class Producto
{
    public int Id { get; set; }


    [Required(ErrorMessage = "El nombre es obligatorio")]
    public string? Name { get; set; }

    [Range(0.01, 9999.99, ErrorMessage = "El precio debe ser mayor a 0")]
    public decimal Precio { get; set; }

    public string? UsuarioId { get; set; } 

    [ValidateNever]
    public ApplicationUser Usuario { get; set; }
    
    public DateTime FechaCreacion { get; set; } = DateTime.Now;
}