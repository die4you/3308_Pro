namespace MebKoordinatorluk.Core.Entities;

/// <summary>
/// Resmî tatil, dinî bayram veya idari izin günlerini temsil eder.
/// </summary>
public class PublicHoliday
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = "Resmî Tatil";
}
