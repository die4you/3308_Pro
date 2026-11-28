using MebKoordinatorluk.Core.Entities;

namespace MebKoordinatorluk.Core.Interfaces;

public interface IHolidayRepository
{
    Task<IEnumerable<PublicHoliday>> GetAllAsync();
    Task<int> AddAsync(PublicHoliday holiday);
    Task<bool> DeleteAsync(int id);
    Task<int> SeedDefaultOfficialHolidaysAsync(int academicStartYear);
}
