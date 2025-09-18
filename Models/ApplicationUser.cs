using Microsoft.AspNetCore.Identity;
using System;

namespace MiPrimerProyecto.Models
{
    public class ApplicationUser : IdentityUser
    {
        public DateTime FechaRegistro { get; set; } = DateTime.Now;
    }
}