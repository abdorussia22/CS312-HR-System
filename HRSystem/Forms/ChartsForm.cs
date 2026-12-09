using System.Drawing.Drawing2D;
using Microsoft.Data.SqlClient;
using HRSystem.Data;

namespace HRSystem.Forms
{
    public partial class ChartsForm : Form
    {
        private readonly Color[] palette =
        {
            Color.SteelBlue, Color.SeaGreen, Color.Orange,
            Color.IndianRed, Color.MediumPurple, Color.Goldenrod
        };

        // البيانات اللي بتتقرا من القاعدة (بيتم رسمها في Paint)
        private readonly List<(string Name, int Count)> countData = new();
        private readonly List<(string Name, decimal Total)> salaryData = new();

        public ChartsForm()
        {
            InitializeComponent();
            Theme.Apply(this);
        }

        private void ChartsForm_Load(object sender, EventArgs e)
        {
            Theme.AddHeader(this, "Statistics", "Live charts drawn with GDI+ from database data");
            LoadChartData();
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            LoadChartData();
        }

        // ===== قراءة البيانات من SQL Server (ExecuteReader + GROUP BY) =====
        private void LoadChartData()
        {
            countData.Clear();
            salaryData.Clear();

            const string sql = @"
                SELECT d.Name, COUNT(e.EmployeeId) AS EmpCount, ISNULL(SUM(e.Salary), 0) AS TotalSalary
                FROM Departments d
                LEFT JOIN Employees e ON e.DepartmentId = d.DepartmentId
                GROUP BY d.Name
                ORDER BY d.Name";
            try
            {
                using (var conn = Db.GetConnection())
                using (var cmd = new SqlCommand(sql, conn))
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string name = reader.GetString(0);
                            int count = reader.GetInt32(1);
                            decimal total = reader.GetDecimal(2);

                            countData.Add((name, count));
                            if (total > 0)
                                salaryData.Add((name, total));
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error: " + ex.Message, "Error",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            pnlBar.Invalidate();
            pnlPie.Invalidate();
        }

        // ===== Bar Chart: عدد الموظفين في كل قسم =====
        private void pnlBar_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using var titleFont = new Font("Segoe UI", 12, FontStyle.Bold);
            using var textFont = new Font("Segoe UI", 9);

            g.DrawString("Employees per Department", titleFont, Brushes.Black, 10, 8);

            if (countData.Count == 0 || countData.All(d => d.Count == 0))
            {
                g.DrawString("No data yet", textFont, Brushes.Gray, 10, 50);
                return;
            }

            int w = pnlBar.Width, h = pnlBar.Height;
            int left = 30, right = 20, top = 50, bottom = 40;
            int chartH = h - top - bottom;
            int slot = (w - left - right) / countData.Count;
            int barW = Math.Max(slot - 20, 10);
            int max = countData.Max(d => d.Count);

            g.DrawLine(Pens.Black, left, h - bottom, w - right, h - bottom);

            using var gridPen = new Pen(Color.FromArgb(230, 233, 240));
            for (int step = 1; step <= 4; step++)
            {
                int gy = h - bottom - chartH * step / 4;
                g.DrawLine(gridPen, left, gy, w - right, gy);
            }

            for (int i = 0; i < countData.Count; i++)
            {
                int barH = (int)(chartH * (double)countData[i].Count / max);
                int x = left + i * slot + 10;
                int y = h - bottom - barH;

                using var brush = new SolidBrush(palette[i % palette.Length]);
                g.FillRectangle(brush, x, y, barW, barH);

                g.DrawString(countData[i].Count.ToString(), textFont, Brushes.Black, x + barW / 2 - 6, y - 18);
                g.DrawString(countData[i].Name, textFont, Brushes.Black, x, h - bottom + 5);
            }
        }

        // ===== Pie Chart: إجمالي المرتبات لكل قسم =====
        private void pnlPie_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using var titleFont = new Font("Segoe UI", 12, FontStyle.Bold);
            using var textFont = new Font("Segoe UI", 9);

            g.DrawString("Salary Share per Department", titleFont, Brushes.Black, 10, 8);

            decimal total = salaryData.Sum(d => d.Total);
            if (total == 0)
            {
                g.DrawString("No data yet", textFont, Brushes.Gray, 10, 50);
                return;
            }

            var rect = new Rectangle(20, 60, 260, 260);
            float start = -90;

            for (int i = 0; i < salaryData.Count; i++)
            {
                float sweep = 360f * (float)(salaryData[i].Total / total);
                using var brush = new SolidBrush(palette[i % palette.Length]);
                g.FillPie(brush, rect, start, sweep);
                g.DrawPie(Pens.White, rect, start, sweep);
                start += sweep;

                int ly = 70 + i * 28;
                g.FillRectangle(brush, 300, ly, 16, 16);
                int percent = (int)Math.Round(salaryData[i].Total / total * 100);
                g.DrawString($"{salaryData[i].Name} ({percent}%)", textFont, Brushes.Black, 322, ly);
            }
        }
    }
}