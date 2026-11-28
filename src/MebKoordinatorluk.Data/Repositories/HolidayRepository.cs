using System.Globalization;
using Dapper;
using MebKoordinatorluk.Core.Entities;
using MebKoordinatorluk.Core.Interfaces;
using MebKoordinatorluk.Data.Database;

namespace MebKoordinatorluk.Data.Repositories;

public class HolidayRepository : IHolidayRepository
{
    private readonly ISqliteConnectionFactory _connectionFactory;

    public HolidayRepository(ISqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IEnumerable<PublicHoliday>> GetAllAsync()
    {
        using var conn = _connectionFactory.CreateConnection();
        var rows = await conn.QueryAsync<dynamic>("SELECT Id, Date, Name, Category FROM PublicHolidays ORDER BY Date ASC");
        var list = new List<PublicHoliday>();
        foreach (var r in rows)
        {
            if (DateTime.TryParseExact((string)r.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt) ||
                DateTime.TryParse((string)r.Date, out dt))
            {
                list.Add(new PublicHoliday
                {
                    Id = (int)(long)r.Id,
                    Date = dt.Date,
                    Name = (string)(r.Name ?? ""),
                    Category = (string)(r.Category ?? "Resmî Tatil")
                });
            }
        }
        return list;
    }

    public async Task<int> AddAsync(PublicHoliday holiday)
    {
        using var conn = _connectionFactory.CreateConnection();
        var sql = @"
            INSERT OR REPLACE INTO PublicHolidays (Date, Name, Category)
            VALUES (@Date, @Name, @Category);
            SELECT last_insert_rowid();";
        var id = await conn.ExecuteScalarAsync<long>(sql, new
        {
            Date = holiday.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Name = holiday.Name.Trim(),
            Category = string.IsNullOrWhiteSpace(holiday.Category) ? "Resmî Tatil" : holiday.Category.Trim()
        });
        return (int)id;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var conn = _connectionFactory.CreateConnection();
        var affected = await conn.ExecuteAsync("DELETE FROM PublicHolidays WHERE Id = @Id", new { Id = id });
        return affected > 0;
    }

    public async Task<int> SeedDefaultOfficialHolidaysAsync(int academicStartYear)
    {
        var defaults = new (DateTime Date, string Name, string Category)[]
        {
            (new DateTime(academicStartYear, 10, 29), "29 Ekim Cumhuriyet Bayramı", "Resmî Tatil"),
            (new DateTime(academicStartYear + 1, 1, 1), "1 Ocak Yılbaşı", "Resmî Tatil"),
            (new DateTime(academicStartYear + 1, 4, 23), "23 Nisan Ulusal Egemenlik ve Çocuk Bayramı", "Resmî Tatil"),
            (new DateTime(academicStartYear + 1, 5, 1), "1 Mayıs Emek ve Dayanışma Günü", "Resmî Tatil"),
            (new DateTime(academicStartYear + 1, 5, 19), "19 Mayıs Atatürk'ü Anma, Gençlik ve Spor Bayramı", "Resmî Tatil"),
            (new DateTime(academicStartYear + 1, 7, 15), "15 Temmuz Demokrasi ve Millî Birlik Günü", "Resmî Tatil")
        };

        using var conn = _connectionFactory.CreateConnection();
        int inserted = 0;
        const string sql = @"
            INSERT OR IGNORE INTO PublicHolidays (Date, Name, Category)
            VALUES (@Date, @Name, @Category);";

        foreach (var item in defaults)
        {
            var rows = await conn.ExecuteAsync(sql, new
            {
                Date = item.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                Name = item.Name,
                Category = item.Category
            });
            inserted += rows;
        }
        return inserted;
    }
}
