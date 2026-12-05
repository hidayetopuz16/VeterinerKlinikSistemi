namespace VetKlinik.Web.Models.DTOs;

public class AsiKaydiOzetDto
{
    public int Id { get; set; }
    public string AsiAdi { get; set; } = string.Empty;
    public DateTime YapildigiTarih { get; set; }
    public DateTime? SonrakiDozTarihi { get; set; }
    public string? Notlar { get; set; }
    public string Durum { get; set; } = string.Empty;
}

public class AsiTakvimiDto
{
    public int EvcilHayvanId { get; set; }
    public string HayvanAdi { get; set; } = string.Empty;
    public string Tur { get; set; } = string.Empty;
    public List<AsiKaydiOzetDto> GecmisAsilar { get; set; } = new();
    public List<AsiKaydiOzetDto> YaklasanAsilar { get; set; } = new();
}
