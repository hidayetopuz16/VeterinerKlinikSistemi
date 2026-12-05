namespace VetKlinik.Web.Models.DTOs;

public class RandevuOlusturDto
{
    public int EvcilHayvanId { get; set; }
    public int VeterinerId { get; set; }
    public int HizmetId { get; set; }
    public DateTime BaslangicZamani { get; set; }
}

public class IslemSonucuDto<T>
{
    public bool Basarili { get; set; }
    public string Mesaj { get; set; } = string.Empty;
    public T? Veri { get; set; }

    public static IslemSonucuDto<T> Ok(T veri, string mesaj = "İşlem başarılı.") =>
        new() { Basarili = true, Mesaj = mesaj, Veri = veri };

    public static IslemSonucuDto<T> Hata(string mesaj) =>
        new() { Basarili = false, Mesaj = mesaj };
}
