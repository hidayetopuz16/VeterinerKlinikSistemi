using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models.Entities;

public class VeterinerMusaitlik
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Range(0, 6)]
    public DayOfWeek Gun { get; set; }

    public TimeSpan BaslangicSaati { get; set; }
    public TimeSpan BitisSaati { get; set; }
}
