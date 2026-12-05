namespace VetKlinik.Web.Models.DTOs;

public class VeterinerUygunlukDto
{
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public string UzmanlikAlani { get; set; } = string.Empty;
    public string KlinikAd { get; set; } = string.Empty;
    public int HizmetId { get; set; }
    public string HizmetAd { get; set; } = string.Empty;
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public List<string> BosSaatler { get; set; } = new();
}
