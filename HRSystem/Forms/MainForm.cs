namespace HRSystem.Forms
{
    public class MainForm : Form
    {
        public MainForm()
        {
            Text = "HR Management System";
            ClientSize = new Size(760, 630);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = Theme.Background;
            Font = new Font("Segoe UI", 10F);

            var header = new Panel { Dock = DockStyle.Top, Height = 110, BackColor = Theme.Primary };
            header.Controls.Add(new Label
            {
                Text = "HR Management System",
                Font = new Font("Segoe UI", 26F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(28, 14)
            });
            header.Controls.Add(new Label
            {
                Text = "CS312 - Windows Forms, ADO.NET, Multithreading and TCP networking",
                ForeColor = Color.FromArgb(190, 200, 220),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(32, 74)
            });
            Controls.Add(header);

            Color teal = Color.FromArgb(0, 150, 136);

            AddSection("DATA MANAGEMENT", 130);
            AddCard("Employees", 30, 158, Theme.Accent, () => new EmployeesForm().ShowDialog());
            AddCard("Leaves", 390, 158, Theme.Accent, () => new LeavesForm().ShowDialog());

            AddSection("ANALYTICS AND BACKGROUND PROCESSING", 262);
            AddCard("Statistics", 30, 290, Theme.Purple, () => new ChartsForm().ShowDialog());
            AddCard("Payroll Report", 390, 290, Theme.Purple, () => new PayrollForm().ShowDialog());

            AddSection("NETWORK (TCP SERVER AND CLIENT)", 394);
            // Show مش ShowDialog عشان تفتح السيرفر وأكتر من عميل مع بعض
            AddCard("Network Server", 30, 422, teal, () => new ServerForm().Show());
            AddCard("Network Client", 390, 422, teal, () => new ClientForm().Show());

            AddCard("Exit", 30, 535, Theme.Danger, () => Application.Exit(), 700, 48);

            Controls.Add(new Label
            {
                Text = "Database: (localdb)\\MSSQLLocalDB  >  HRSystemDB",
                ForeColor = Theme.Muted,
                AutoSize = true,
                Location = new Point(30, 598)
            });
        }

        private void AddSection(string text, int y)
        {
            Controls.Add(new Label
            {
                Text = text,
                ForeColor = Theme.Muted,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(32, y)
            });
        }

        private void AddCard(string text, int x, int y, Color color, Action onClick, int w = 340, int h = 90)
        {
            var b = new Button
            {
                Text = text,
                Bounds = new Rectangle(x, y, w, h),
                FlatStyle = FlatStyle.Flat,
                BackColor = color,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = ControlPaint.Light(color, 0.15f);
            b.Click += (s, e) => onClick();
            Controls.Add(b);
        }
    }
}