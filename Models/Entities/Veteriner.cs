using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models.Entities;

public class Veteriner
{
    public int Id { get; set; }

    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    [Required, StringLength(120)]
    public string AdSoyad { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string UzmanlikAlani { get; set; } = string.Empty;

    public ICollection<VeterinerHizmet> VeterinerHizmetler { get; set; } = new List<VeterinerHizmet>();
    public ICollection<VeterinerMusaitlik> Musaitlikler { get; set; } = new List<VeterinerMusaitlik>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
