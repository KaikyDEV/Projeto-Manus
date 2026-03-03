using Microsoft.AspNetCore.Identity;

namespace Fazenda_Paraiso.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string? NomeCompleto { get; set; }
    }
}
