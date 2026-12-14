using LinqToDB;
using LinqToDB.Data;
using LinqToDB.DataProvider.PostgreSQL;

namespace BoHolidayCalcRepo.repo.Repositories;

public sealed class HolidayCalcDataConnection : DataConnection
{
    public HolidayCalcDataConnection(string connectionString)
        : base(new DataOptions().UseConnectionString(
            PostgreSQLTools.GetDataProvider(PostgreSQLVersion.v15),
            connectionString))
    {
    }
}
