namespace VetKlinik.Web.Models.DTOs;

public class HizmetCiroRaporDto
{
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public string KlinikAdi { get; set; } = string.Empty;
    public int ToplamRandevuSayisi { get; set; }
    public int OnayliVeyaTamamlananSayisi { get; set; }
    public decimal ToplamCiro { get; set; }
}
