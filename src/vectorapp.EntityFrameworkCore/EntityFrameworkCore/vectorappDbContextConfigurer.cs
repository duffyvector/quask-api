using System.Data.Common;
using Microsoft.EntityFrameworkCore;

namespace vectorapp.EntityFrameworkCore;

public static class vectorappDbContextConfigurer
{
    public static void Configure(DbContextOptionsBuilder<vectorappDbContext> builder, string connectionString)
    {
        builder.UseSqlServer(connectionString);
    }

    public static void Configure(DbContextOptionsBuilder<vectorappDbContext> builder, DbConnection connection)
    {
        builder.UseSqlServer(connection);
    }
}

