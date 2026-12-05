using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models.Entities;

public class Klinik
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Ad { get; set; } = string.Empty;

    [Required, StringLength(250)]
    public string Adres { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string CalismaSaatleri { get; set; } = "09:00 - 18:00";

    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}
