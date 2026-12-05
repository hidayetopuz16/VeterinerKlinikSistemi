using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Web.Models.Entities;

public class ApplicationUser : IdentityUser
{
    public string AdSoyad { get; set; } = string.Empty;
    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
}
