using VetKlinik.Web.Models.DTOs;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Services.Interfaces;

public interface IKlinikServisi
{
    Task<List<VeterinerUygunlukDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih);
    Task<IslemSonucuDto<AsiTakvimiDto>> AsiTakviminiGetirAsync(string hayvanAdi, string userId, bool isAdminOrVet);
    Task<IslemSonucuDto<Randevu>> RandevuOlusturAsync(RandevuOlusturDto dto, string userId, bool isAdminOrVet);
    Task<List<HizmetCiroRaporDto>> HizmetCiroRaporuGetirAsync(DateTime? baslangic = null, DateTime? bitis = null);
}
