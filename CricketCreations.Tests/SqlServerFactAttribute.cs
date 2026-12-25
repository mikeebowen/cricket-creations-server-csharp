using System;
using Xunit;

namespace CricketCreations.Tests
{
    public class SqlServerFactAttribute : FactAttribute
    {
        public SqlServerFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CRICKET_TEST_SQL_SERVER")))
            {
                Skip = "Set CRICKET_TEST_SQL_SERVER to an isolated SQL Server instance to run this test.";
            }
        }
    }
}
