using System.Data;
using Microsoft.Data.SqlClient;
using HRSystem.Data;

namespace HRSystem.Forms
{
    public partial class EmployeesForm : Form
    {
        private int selectedId = 0;
        private readonly DataTable employeesTable = new DataTable();
        private readonly BindingSource bs = new BindingSource();
        private bool loading = false;

        public EmployeesForm()
        {
            InitializeComponent();
            Theme.Apply(this);
        }

        private void EmployeesForm_Load(object sender, EventArgs e)
        {
            ArrangeLayout();

            dgvEmployees.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvEmployees.MultiSelect = false;
            dgvEmployees.ReadOnly = true;
            dgvEmployees.AllowUserToAddRows = false;
            dgvEmployees.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            LoadDepartments();
            LoadEmployees();

            // Data Binding: الجدول -> BindingSource -> DataGridView
            bs.DataSource = employeesTable;
            dgvEmployees.DataSource = bs;

            if (dgvEmployees.Columns.Contains("DepartmentId"))
                dgvEmployees.Columns["DepartmentId"]!.Visible = false;
            if (dgvEmployees.Columns.Contains("EmployeeId"))
            {
                dgvEmployees.Columns["EmployeeId"]!.HeaderText = "ID";
                dgvEmployees.Columns["EmployeeId"]!.FillWeight = 40;
            }
            if (dgvEmployees.Columns.Contains("FullName"))
                dgvEmployees.Columns["FullName"]!.HeaderText = "Name";
            FormatGridColumns();
        }

        // ===== ترتيب شكل الفورم بالكود ====
        private void ArrangeLayout()
        {
            Theme.AddHeader(this, "Employee Management", "Add, edit, delete, search and filter employee records");
            ClientSize = new Size(1150, 680);
            MinimumSize = new Size(1166, 719);

            // كارت أبيض للحقول
            var card = new Panel
            {
                BackColor = Color.White,
                Bounds = new Rectangle(20, 90, 360, 565),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left
            };
            Controls.Add(card);
            card.Controls.Add(new Label
            {
                Text = "Employee Details",
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = Theme.Primary,
                AutoSize = true,
                Location = new Point(20, 14)
            });

            var labelY = new Dictionary<string, int>
            {
                ["Full Name:"] = 64,
                ["Department:"] = 119,
                ["Job Title:"] = 174,
                ["Email:"] = 229,
                ["Phone:"] = 284,
                ["Salary:"] = 339,
                ["Hire Date:"] = 394
            };

            foreach (Label lbl in Controls.OfType<Label>().ToList())
            {
                string t = lbl.Text.Trim();
                if (t == "Employee Management") { lbl.Visible = false; continue; }

                if (labelY.TryGetValue(t, out int ly))
                {
                    card.Controls.Add(lbl);
                    lbl.AutoSize = true;
                    lbl.Location = new Point(20, ly);
                }
                else if (t == "Search:")
                {
                    lbl.AutoSize = true;
                    lbl.Location = new Point(400, 104);
                }
            }

            void Put(Control c, int y)
            {
                card.Controls.Add(c);
                c.SetBounds(130, y, 210, 30);
            }
            Put(txtName, 60);
            Put(cmbDepartment, 115);
            Put(txtJobTitle, 170);
            Put(txtEmail, 225);
            Put(txtPhone, 280);
            Put(txtSalary, 335);
            Put(dtpHireDate, 390);

            void PutBtn(Button b, int x, int y)
            {
                card.Controls.Add(b);
                b.SetBounds(x, y, 150, 42);
            }
            PutBtn(btnAdd, 20, 460);
            PutBtn(btnUpdate, 190, 460);
            PutBtn(btnClear, 20, 512);
            PutBtn(btnDelete, 190, 512);

            // البحث والجدول
            txtSearch.SetBounds(480, 100, 260, 30);
            cmbFilter.SetBounds(760, 100, 200, 30);

            dgvEmployees.SetBounds(400, 145, 730, 470);
            dgvEmployees.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            lblStats.AutoSize = true;
            lblStats.Location = new Point(400, 628);
            lblStats.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        }

        // ===== تنسيق أعمدة الجدول =====
        private void FormatGridColumns()
        {
            void Col(string name, string header, float weight, string? format = null)
            {
                if (!dgvEmployees.Columns.Contains(name)) return;
                var c = dgvEmployees.Columns[name]!;
                c.HeaderText = header;
                c.FillWeight = weight;
                if (format != null) c.DefaultCellStyle.Format = format;
            }

            Col("EmployeeId", "ID", 35);
            Col("FullName", "Name", 120);
            Col("Department", "Department", 90);
            Col("JobTitle", "Job Title", 110);
            Col("Email", "Email", 150);
            Col("Phone", "Phone", 95);
            Col("Salary", "Salary", 75, "N2");
            Col("HireDate", "Hire Date", 85, "yyyy-MM-dd");
        }

        // ===== قراءة الأقسام بـ SqlDataReader (ExecuteReader) =====
        private void LoadDepartments()
        {
            try
            {
                var dt = new DataTable();
                using (var conn = Db.GetConnection())
                using (var cmd = new SqlCommand("SELECT DepartmentId, Name FROM Departments ORDER BY Name", conn))
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        dt.Load(reader);
                    }
                }

                // نسخة للفلتر فيها اختيار "All"
                var dtFilter = dt.Copy();
                var allRow = dtFilter.NewRow();
                allRow["DepartmentId"] = 0;
                allRow["Name"] = "All";
                dtFilter.Rows.InsertAt(allRow, 0);

                loading = true;
                cmbDepartment.DataSource = dt;
                cmbDepartment.DisplayMember = "Name";
                cmbDepartment.ValueMember = "DepartmentId";
                cmbDepartment.SelectedIndex = -1;

                cmbFilter.DataSource = dtFilter;
                cmbFilter.DisplayMember = "Name";
                cmbFilter.ValueMember = "DepartmentId";
                cmbFilter.SelectedIndex = 0;
                loading = false;
            }
            catch (SqlException ex)
            {
                loading = false;
                ShowDbError(ex);
            }
        }

        // ===== تحميل الموظفين بـ SqlDataAdapter.Fill (Disconnected) مع بحث وفلتر =====
        private void LoadEmployees()
        {
            const string sql = @"
                SELECT e.EmployeeId, e.FullName, d.Name AS Department, e.DepartmentId,
                       e.JobTitle, e.Email, e.Phone, e.Salary, e.HireDate
                FROM Employees e
                JOIN Departments d ON e.DepartmentId = d.DepartmentId
                WHERE (e.FullName LIKE @search OR e.JobTitle LIKE @search)
                  AND (@dept = 0 OR e.DepartmentId = @dept)
                ORDER BY e.EmployeeId";

            try
            {
                int dept = cmbFilter.SelectedValue is int d ? d : 0;

                using (var conn = Db.GetConnection())
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.Add("@search", SqlDbType.NVarChar, 100).Value = "%" + txtSearch.Text.Trim() + "%";
                    cmd.Parameters.Add("@dept", SqlDbType.Int).Value = dept;

                    var adapter = new SqlDataAdapter(cmd);
                    employeesTable.Clear();
                    adapter.Fill(employeesTable);
                }

                LoadStats();
            }
            catch (SqlException ex)
            {
                ShowDbError(ex);
            }
        }

        // ===== إحصائيات بـ ExecuteScalar (مع التعامل مع NULL) =====
        private void LoadStats()
        {
            using (var conn = Db.GetConnection())
            {
                conn.Open();

                int count;
                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Employees", conn))
                    count = (int)cmd.ExecuteScalar()!;

                decimal avg = 0;
                using (var cmd = new SqlCommand("SELECT AVG(Salary) FROM Employees", conn))
                {
                    object? result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                        avg = Convert.ToDecimal(result);
                }

                lblStats.Text = $"Total employees: {count}   |   Average salary: {avg:N2}";
            }
        }

        // ===== Validation =====
        private bool ValidateInput(out decimal salary)
        {
            salary = 0;

            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show("Please enter the employee name.");
                return false;
            }
            if (cmbDepartment.SelectedValue == null)
            {
                MessageBox.Show("Please select a department.");
                return false;
            }
            if (!txtEmail.Text.Contains('@') || !txtEmail.Text.Contains('.'))
            {
                MessageBox.Show("Please enter a valid email.");
                return false;
            }
            if (!decimal.TryParse(txtSalary.Text, out salary) || salary <= 0)
            {
                MessageBox.Show("Salary must be a number greater than 0.");
                return false;
            }
            if (dtpHireDate.Value.Date > DateTime.Today)
            {
                MessageBox.Show("Hire date cannot be in the future.");
                return false;
            }
            return true;
        }

        // ===== Parameters مشتركة بين Insert و Update =====
        private void AddEmployeeParameters(SqlCommand cmd, decimal salary)
        {
            cmd.Parameters.Add("@FullName", SqlDbType.NVarChar, 100).Value = txtName.Text.Trim();
            cmd.Parameters.Add("@DepartmentId", SqlDbType.Int).Value = (int)cmbDepartment.SelectedValue!;
            cmd.Parameters.Add("@JobTitle", SqlDbType.NVarChar, 80).Value =
                string.IsNullOrWhiteSpace(txtJobTitle.Text) ? DBNull.Value : txtJobTitle.Text.Trim();
            cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = txtEmail.Text.Trim();
            cmd.Parameters.Add("@Phone", SqlDbType.NVarChar, 20).Value =
                string.IsNullOrWhiteSpace(txtPhone.Text) ? DBNull.Value : txtPhone.Text.Trim();

            var p = cmd.Parameters.Add("@Salary", SqlDbType.Decimal);
            p.Precision = 10;
            p.Scale = 2;
            p.Value = salary;

            cmd.Parameters.Add("@HireDate", SqlDbType.Date).Value = dtpHireDate.Value.Date;
        }

        // ===== رسائل أخطاء قاعدة البيانات =====
        private void ShowDbError(SqlException ex)
        {
            string msg = ex.Number switch
            {
                2627 or 2601 => "This record already exists (duplicate value).",
                547 => "Operation violates a database constraint (related data or invalid value).",
                _ => "Database error: " + ex.Message
            };
            MessageBox.Show(msg, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void ClearFields()
        {
            txtName.Clear();
            txtJobTitle.Clear();
            txtEmail.Clear();
            txtPhone.Clear();
            txtSalary.Clear();
            cmbDepartment.SelectedIndex = -1;
            dtpHireDate.Value = DateTime.Today;
            selectedId = 0;
            dgvEmployees.ClearSelection();
        }

        // ===== Create =====
        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (!ValidateInput(out decimal salary)) return;

            const string sql = @"INSERT INTO Employees (FullName, DepartmentId, JobTitle, Email, Phone, Salary, HireDate)
                                 VALUES (@FullName, @DepartmentId, @JobTitle, @Email, @Phone, @Salary, @HireDate)";
            try
            {
                using (var conn = Db.GetConnection())
                using (var cmd = new SqlCommand(sql, conn))
                {
                    AddEmployeeParameters(cmd, salary);
                    conn.Open();
                    int rows = cmd.ExecuteNonQuery();
                    MessageBox.Show(rows + " employee added.");
                }

                CreateLeaveBalanceForNewEmployees();

                LoadEmployees();
                ClearFields();
            }
            catch (SqlException ex)
            {
                ShowDbError(ex);
            }
        }

        // يضمن إن كل موظف جديد ليه رصيد إجازات (21 يوم)
        private void CreateLeaveBalanceForNewEmployees()
        {
            const string sql = @"INSERT INTO LeaveBalances (EmployeeId, RemainingDays)
                                 SELECT EmployeeId, 21 FROM Employees
                                 WHERE EmployeeId NOT IN (SELECT EmployeeId FROM LeaveBalances)";
            using (var conn = Db.GetConnection())
            using (var cmd = new SqlCommand(sql, conn))
            {
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        // ===== Update =====
        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (selectedId == 0)
            {
                MessageBox.Show("Select an employee from the table first.");
                return;
            }
            if (!ValidateInput(out decimal salary)) return;

            const string sql = @"UPDATE Employees
                                 SET FullName=@FullName, DepartmentId=@DepartmentId, JobTitle=@JobTitle,
                                     Email=@Email, Phone=@Phone, Salary=@Salary, HireDate=@HireDate
                                 WHERE EmployeeId=@EmployeeId";
            try
            {
                using (var conn = Db.GetConnection())
                using (var cmd = new SqlCommand(sql, conn))
                {
                    AddEmployeeParameters(cmd, salary);
                    cmd.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = selectedId;
                    conn.Open();
                    int rows = cmd.ExecuteNonQuery();
                    MessageBox.Show(rows > 0 ? "Employee updated." : "No record was updated.");
                }

                LoadEmployees();
                ClearFields();
            }
            catch (SqlException ex)
            {
                ShowDbError(ex);
            }
        }

        // ===== Delete =====
        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (selectedId == 0)
            {
                MessageBox.Show("Select an employee from the table first.");
                return;
            }

            var confirm = MessageBox.Show("Are you sure you want to delete this employee?",
                                          "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            try
            {
                using (var conn = Db.GetConnection())
                using (var cmd = new SqlCommand("DELETE FROM Employees WHERE EmployeeId=@id", conn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = selectedId;
                    conn.Open();
                    int rows = cmd.ExecuteNonQuery();
                    MessageBox.Show(rows > 0 ? "Employee deleted." : "No record was deleted.");
                }

                LoadEmployees();
                ClearFields();
            }
            catch (SqlException ex)
            {
                ShowDbError(ex);
            }
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            ClearFields();
        }

        // ===== Search / Filter =====
        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            LoadEmployees();
        }

        private void cmbFilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (loading) return;
            LoadEmployees();
        }

        // ===== اختيار موظف من الجدول لتحميل بياناته في الحقول =====
        private void dgvEmployees_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var row = ((DataRowView)dgvEmployees.Rows[e.RowIndex].DataBoundItem!).Row;
            selectedId = (int)row["EmployeeId"];
            txtName.Text = row["FullName"].ToString();
            cmbDepartment.SelectedValue = row["DepartmentId"];
            txtJobTitle.Text = row["JobTitle"].ToString();
            txtEmail.Text = row["Email"].ToString();
            txtPhone.Text = row["Phone"].ToString();
            txtSalary.Text = Convert.ToDecimal(row["Salary"]).ToString("0.##");
            dtpHireDate.Value = Convert.ToDateTime(row["HireDate"]);
        }

        private void dgvEmployees_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
        }
    }
}