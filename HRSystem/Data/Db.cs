using Microsoft.Data.SqlClient;

namespace HRSystem.Data
{
    public static class Db
    {
        // نص الاتصال بقاعدة البيانات
        public const string ConnectionString =
            @"Server=(localdb)\MSSQLLocalDB;Database=HRSystemDB;Trusted_Connection=True;TrustServerCertificate=True;";

        // يرجّع اتصال جديد (اللي بيستدعيه هو اللي يفتحه ويقفله بـ using)
        public static SqlConnection GetConnection()
        {
            return new SqlConnection(ConnectionString);
        }

        // يختبر الاتصال ويرجّع عدد الموظفين (ExecuteScalar)
        public static int CountEmployees()
        {
            using (var conn = GetConnection())
            {
                conn.Open();
                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Employees", conn))
                {
                    return (int)cmd.ExecuteScalar();
                }
            }
        }
    }
}