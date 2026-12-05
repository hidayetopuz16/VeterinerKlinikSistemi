using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models.Entities;

public class AsiKaydi
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required, StringLength(120)]
    public string AsiAdi { get; set; } = string.Empty;

    public DateTime YapildigiTarih { get; set; }
    public DateTime? SonrakiDozTarihi { get; set; }

    [StringLength(300)]
    public string? Notlar { get; set; }
}
