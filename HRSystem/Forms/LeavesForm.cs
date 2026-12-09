using System.Data;
using Microsoft.Data.SqlClient;
using HRSystem.Data;

namespace HRSystem.Forms
{
    public partial class LeavesForm : Form
    {
        private int selectedLeaveId = 0;
        private int selectedEmployeeId = 0;
        private int selectedDays = 0;
        private readonly DataTable leavesTable = new DataTable();
        private readonly BindingSource bs = new BindingSource();
        private bool loading = false;

        private ComboBox cmbEmployee = new(), cmbType = new(), cmbStatusFilter = new();
        private Label lblBalance = new();
        private DateTimePicker dtpStart = new(), dtpEnd = new();
        private TextBox txtReason = new();
        private Button btnRequest = new(), btnApprove = new(), btnReject = new(), btnDeleteLeave = new();
        private DataGridView dgvLeaves = new();

        public LeavesForm()
        {
            BuildUI();
            Theme.Apply(this);
            Theme.AddHeader(this, "Leave Management", "Submit, approve and track leave requests (transaction-based approval)");
        }

        private void AddLabel(string text, int x, int y)
        {
            Controls.Add(new Label { Text = text, Left = x, Top = y, AutoSize = true });
        }

        private void BuildUI()
        {
            Text = "Leave Management";
            ClientSize = new Size(1000, 560);
            StartPosition = FormStartPosition.CenterScreen;

            AddLabel("Employee:", 20, 20);
            cmbEmployee.SetBounds(20, 45, 230, 28);
            cmbEmployee.DropDownStyle = ComboBoxStyle.DropDownList;

            lblBalance.SetBounds(20, 80, 230, 24);
            lblBalance.Text = "Balance:";

            AddLabel("Type:", 20, 110);
            cmbType.SetBounds(20, 135, 230, 28);
            cmbType.DropDownStyle = ComboBoxStyle.DropDownList;

            AddLabel("Start date:", 20, 170);
            dtpStart.SetBounds(20, 195, 230, 28);

            AddLabel("End date:", 20, 230);
            dtpEnd.SetBounds(20, 255, 230, 28);

            AddLabel("Reason:", 20, 290);
            txtReason.SetBounds(20, 315, 230, 28);

            btnRequest.SetBounds(20, 360, 230, 34);
            btnRequest.Text = "Submit Request";
            btnApprove.SetBounds(20, 405, 110, 34);
            btnApprove.Text = "Approve";
            btnReject.SetBounds(140, 405, 110, 34);
            btnReject.Text = "Reject";
            btnDeleteLeave.SetBounds(20, 450, 230, 34);
            btnDeleteLeave.Text = "Delete";

            AddLabel("Filter by status:", 280, 20);
            cmbStatusFilter.SetBounds(280, 45, 200, 28);
            cmbStatusFilter.DropDownStyle = ComboBoxStyle.DropDownList;

            dgvLeaves.SetBounds(280, 90, 700, 440);
            dgvLeaves.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            Controls.AddRange(new Control[] {
                cmbEmployee, lblBalance, cmbType, dtpStart, dtpEnd, txtReason,
                btnRequest, btnApprove, btnReject, btnDeleteLeave, cmbStatusFilter, dgvLeaves });

            Load += LeavesForm_Load;
            btnRequest.Click += btnRequest_Click;
            btnApprove.Click += btnApprove_Click;
            btnReject.Click += btnReject_Click;
            btnDeleteLeave.Click += btnDeleteLeave_Click;
            cmbEmployee.SelectedIndexChanged += cmbEmployee_SelectedIndexChanged;
            cmbStatusFilter.SelectedIndexChanged += cmbStatusFilter_SelectedIndexChanged;
            dgvLeaves.CellClick += dgvLeaves_CellClick;
        }

        private void LeavesForm_Load(object? sender, EventArgs e)
        {
            dgvLeaves.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvLeaves.MultiSelect = false;
            dgvLeaves.ReadOnly = true;
            dgvLeaves.AllowUserToAddRows = false;
            dgvLeaves.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            loading = true;
            cmbType.Items.AddRange(new object[] { "Annual", "Sick", "Casual" });
            cmbType.SelectedIndex = 0;
            cmbStatusFilter.Items.AddRange(new object[] { "All", "Pending", "Approved", "Rejected" });
            cmbStatusFilter.SelectedIndex = 0;
            loading = false;

            LoadEmployees();
            LoadLeaves();

            bs.DataSource = leavesTable;
            dgvLeaves.DataSource = bs;
            if (dgvLeaves.Columns.Contains("EmployeeId"))
                dgvLeaves.Columns["EmployeeId"]!.Visible = false;
        }

        // ===== الموظفين في الـ ComboBox (ExecuteReader) =====
        private void LoadEmployees()
        {
            try
            {
                var dt = new DataTable();
                using (var conn = Db.GetConnection())
                using (var cmd = new SqlCommand("SELECT EmployeeId, FullName FROM Employees ORDER BY FullName", conn))
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                        dt.Load(reader);
                }

                loading = true;
                cmbEmployee.DataSource = dt;
                cmbEmployee.DisplayMember = "FullName";
                cmbEmployee.ValueMember = "EmployeeId";
                cmbEmployee.SelectedIndex = -1;
                loading = false;
            }
            catch (SqlException ex)
            {
                loading = false;
                ShowDbError(ex);
            }
        }

        // ===== الإجازات (SqlDataAdapter.Fill) مع فلتر بالحالة =====
        private void LoadLeaves()
        {
            const string sql = @"
                SELECT l.LeaveId, l.EmployeeId, e.FullName AS Employee, l.LeaveType,
                       l.StartDate, l.EndDate, l.Days, l.Reason, l.Status
                FROM LeaveRequests l
                JOIN Employees e ON l.EmployeeId = e.EmployeeId
                WHERE (@status = 'All' OR l.Status = @status)
                ORDER BY l.LeaveId DESC";
            try
            {
                string status = cmbStatusFilter.SelectedItem?.ToString() ?? "All";

                using (var conn = Db.GetConnection())
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.Add("@status", SqlDbType.NVarChar, 20).Value = status;
                    var adapter = new SqlDataAdapter(cmd);
                    leavesTable.Clear();
                    adapter.Fill(leavesTable);
                }
            }
            catch (SqlException ex)
            {
                ShowDbError(ex);
            }
        }

        // ===== رصيد الإجازات (ExecuteScalar) =====
        private void ShowBalance()
        {
            if (cmbEmployee.SelectedValue is not int empId)
            {
                lblBalance.Text = "Balance:";
                return;
            }
            try
            {
                using (var conn = Db.GetConnection())
                using (var cmd = new SqlCommand("SELECT RemainingDays FROM LeaveBalances WHERE EmployeeId=@emp", conn))
                {
                    cmd.Parameters.Add("@emp", SqlDbType.Int).Value = empId;
                    conn.Open();
                    object? result = cmd.ExecuteScalar();
                    lblBalance.Text = (result == null || result == DBNull.Value)
                        ? "Balance: not set"
                        : "Balance: " + result + " days";
                }
            }
            catch (SqlException ex)
            {
                ShowDbError(ex);
            }
        }

        private void ShowDbError(SqlException ex)
        {
            string msg = ex.Number switch
            {
                2627 or 2601 => "This record already exists (duplicate value).",
                547 => "Operation violates a database constraint.",
                _ => "Database error: " + ex.Message
            };
            MessageBox.Show(msg, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void ClearSelection()
        {
            selectedLeaveId = 0;
            selectedEmployeeId = 0;
            selectedDays = 0;
            txtReason.Clear();
            dgvLeaves.ClearSelection();
        }

        // ===== Create: طلب إجازة جديد =====
        private void btnRequest_Click(object? sender, EventArgs e)
        {
            if (cmbEmployee.SelectedValue is not int empId)
            {
                MessageBox.Show("Please select an employee.");
                return;
            }
            if (cmbType.SelectedItem == null)
            {
                MessageBox.Show("Please select the leave type.");
                return;
            }
            if (dtpEnd.Value.Date < dtpStart.Value.Date)
            {
                MessageBox.Show("End date cannot be before start date.");
                return;
            }

            int days = (dtpEnd.Value.Date - dtpStart.Value.Date).Days + 1;

            const string sql = @"INSERT INTO LeaveRequests (EmployeeId, LeaveType, StartDate, EndDate, Days, Reason, Status)
                                 VALUES (@emp, @type, @start, @end, @days, @reason, 'Pending')";
            try
            {
                using (var conn = Db.GetConnection())
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.Add("@emp", SqlDbType.Int).Value = empId;
                    cmd.Parameters.Add("@type", SqlDbType.NVarChar, 30).Value = cmbType.SelectedItem.ToString()!;
                    cmd.Parameters.Add("@start", SqlDbType.Date).Value = dtpStart.Value.Date;
                    cmd.Parameters.Add("@end", SqlDbType.Date).Value = dtpEnd.Value.Date;
                    cmd.Parameters.Add("@days", SqlDbType.Int).Value = days;
                    cmd.Parameters.Add("@reason", SqlDbType.NVarChar, 200).Value =
                        string.IsNullOrWhiteSpace(txtReason.Text) ? DBNull.Value : txtReason.Text.Trim();
                    conn.Open();
                    int rows = cmd.ExecuteNonQuery();
                    MessageBox.Show(rows + " leave request submitted (" + days + " days).");
                }

                LoadLeaves();
                ClearSelection();
            }
            catch (SqlException ex)
            {
                ShowDbError(ex);
            }
        }

        // ===== Transaction: الموافقة على الإجازة =====
        private void btnApprove_Click(object? sender, EventArgs e)
        {
            if (selectedLeaveId == 0)
            {
                MessageBox.Show("Select a leave request from the table first.");
                return;
            }

            try
            {
                using (var conn = Db.GetConnection())
                {
                    conn.Open();
                    using (SqlTransaction tx = conn.BeginTransaction())
                    {
                        try
                        {
                            // العملية 1: تغيير الحالة إلى Approved
                            using (var cmd1 = new SqlCommand(
                                "UPDATE LeaveRequests SET Status='Approved' WHERE LeaveId=@id AND Status='Pending'",
                                conn, tx))
                            {
                                cmd1.Parameters.Add("@id", SqlDbType.Int).Value = selectedLeaveId;
                                if (cmd1.ExecuteNonQuery() == 0)
                                    throw new InvalidOperationException("This request is not pending.");
                            }

                            // العملية 2: خصم الأيام من الرصيد (CHECK في القاعدة بيمنع السالب)
                            using (var cmd2 = new SqlCommand(
                                "UPDATE LeaveBalances SET RemainingDays = RemainingDays - @days WHERE EmployeeId=@emp",
                                conn, tx))
                            {
                                cmd2.Parameters.Add("@days", SqlDbType.Int).Value = selectedDays;
                                cmd2.Parameters.Add("@emp", SqlDbType.Int).Value = selectedEmployeeId;
                                if (cmd2.ExecuteNonQuery() == 0)
                                    throw new InvalidOperationException("This employee has no leave balance record.");
                            }

                            tx.Commit();
                            MessageBox.Show("Leave approved and balance updated.");
                        }
                        catch
                        {
                            tx.Rollback();
                            throw;
                        }
                    }
                }

                LoadLeaves();
                ShowBalance();
                ClearSelection();
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                MessageBox.Show("Not enough leave balance. The approval was rolled back.",
                                "Transaction Rolled Back", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                LoadLeaves();
            }
            catch (SqlException ex)
            {
                ShowDbError(ex);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message + " The operation was rolled back.");
            }
        }

        // ===== Update: رفض الإجازة =====
        private void btnReject_Click(object? sender, EventArgs e)
        {
            if (selectedLeaveId == 0)
            {
                MessageBox.Show("Select a leave request from the table first.");
                return;
            }
            try
            {
                using (var conn = Db.GetConnection())
                using (var cmd = new SqlCommand(
                    "UPDATE LeaveRequests SET Status='Rejected' WHERE LeaveId=@id AND Status='Pending'", conn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = selectedLeaveId;
                    conn.Open();
                    int rows = cmd.ExecuteNonQuery();
                    MessageBox.Show(rows > 0 ? "Leave rejected." : "Only pending requests can be rejected.");
                }
                LoadLeaves();
                ClearSelection();
            }
            catch (SqlException ex)
            {
                ShowDbError(ex);
            }
        }

        // ===== Delete: حذف طلب غير موافق عليه =====
        private void btnDeleteLeave_Click(object? sender, EventArgs e)
        {
            if (selectedLeaveId == 0)
            {
                MessageBox.Show("Select a leave request from the table first.");
                return;
            }
            var confirm = MessageBox.Show("Delete this leave request?", "Confirm",
                                          MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            try
            {
                using (var conn = Db.GetConnection())
                using (var cmd = new SqlCommand(
                    "DELETE FROM LeaveRequests WHERE LeaveId=@id AND Status<>'Approved'", conn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = selectedLeaveId;
                    conn.Open();
                    int rows = cmd.ExecuteNonQuery();
                    MessageBox.Show(rows > 0 ? "Request deleted." : "Approved requests cannot be deleted.");
                }
                LoadLeaves();
                ClearSelection();
            }
            catch (SqlException ex)
            {
                ShowDbError(ex);
            }
        }

        private void cmbEmployee_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (loading) return;
            ShowBalance();
        }

        private void cmbStatusFilter_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (loading) return;
            LoadLeaves();
        }

        private void dgvLeaves_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var row = ((DataRowView)dgvLeaves.Rows[e.RowIndex].DataBoundItem!).Row;
            selectedLeaveId = (int)row["LeaveId"];
            selectedEmployeeId = (int)row["EmployeeId"];
            selectedDays = (int)row["Days"];
        }
    }
}