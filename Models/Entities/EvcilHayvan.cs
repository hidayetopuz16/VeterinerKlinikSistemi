using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetKlinik.Web.Models.Entities;

public class EvcilHayvan
{
    public int Id { get; set; }

    [Required]
    public string SahipId { get; set; } = string.Empty;
    public ApplicationUser? Sahip { get; set; }

    [Required, StringLength(60)]
    public string Ad { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string Tur { get; set; } = string.Empty;

    [Required, StringLength(80)]
    public string Irk { get; set; } = string.Empty;

    public DateTime DogumTarihi { get; set; }

    [Column(TypeName = "decimal(6,2)")]
    [Range(0.1, 500)]
    public decimal Kilo { get; set; }

    [StringLength(300)]
    public string? FotografYolu { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
