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
        }

        // ===== ترتيب شكل الفورم بالكود =====
        private void ArrangeLayout()
        {
            ClientSize = new Size(1000, 600);
            MinimumSize = new Size(1016, 639);

            foreach (Label lbl in Controls.OfType<Label>())
            {
                switch (lbl.Text.Trim())
                {
                    case "Employee Management":
                        lbl.AutoSize = true;
                        lbl.Location = new Point(20, 12);
                        break;
                    case "Full Name:": lbl.Location = new Point(20, 94); break;
                    case "Department:": lbl.Location = new Point(20, 144); break;
                    case "Job Title:": lbl.Location = new Point(20, 194); break;
                    case "Email:": lbl.Location = new Point(20, 244); break;
                    case "Phone:": lbl.Location = new Point(20, 294); break;
                    case "Salary:": lbl.Location = new Point(20, 344); break;
                    case "Hire Date:": lbl.Location = new Point(20, 394); break;
                    case "Search:": lbl.Location = new Point(360, 58); break;
                }
            }

            txtName.SetBounds(120, 90, 220, 30);
            cmbDepartment.SetBounds(120, 140, 220, 30);
            txtJobTitle.SetBounds(120, 190, 220, 30);
            txtEmail.SetBounds(120, 240, 220, 30);
            txtPhone.SetBounds(120, 290, 220, 30);
            txtSalary.SetBounds(120, 340, 220, 30);
            dtpHireDate.SetBounds(120, 390, 220, 30);

            btnAdd.SetBounds(20, 450, 150, 36);
            btnUpdate.SetBounds(190, 450, 150, 36);
            btnClear.SetBounds(20, 500, 150, 36);
            btnDelete.SetBounds(190, 500, 150, 36);

            txtSearch.SetBounds(430, 54, 200, 30);
            cmbFilter.SetBounds(650, 54, 160, 30);

            dgvEmployees.SetBounds(360, 100, 620, 436);
            dgvEmployees.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            lblStats.AutoSize = true;
            lblStats.Location = new Point(360, 550);
            lblStats.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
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