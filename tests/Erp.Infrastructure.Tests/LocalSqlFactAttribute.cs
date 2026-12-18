namespace Erp.Infrastructure.Tests;

public sealed class LocalSqlFactAttribute : FactAttribute
{
    public LocalSqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ERP_NUMBERING_TEST_CONNECTION")))
            Skip = "Requires explicitly opted-in local SQL Server; creates and drops isolated ERP_Numbering_Test_* database.";
    }
}
