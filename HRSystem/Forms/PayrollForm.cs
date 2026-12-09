using System.Data;
using System.Globalization;
using System.Text;
using Microsoft.Data.SqlClient;
using HRSystem.Data;

namespace HRSystem.Forms
{
    public class PayrollForm : Form
    {
        private record EmpData(int Id, string Name, string Department, decimal Salary);
        private record PayrollRow(int Id, string Name, string Department,
                                  decimal Gross, decimal Tax, decimal Insurance, decimal Net);
        private record ProgressInfo(int Percent, string Message);

        // وقت معالجة كل موظف (بنبطّأ العملية عشان تلاحق تشوف التقدم وتجرب الإلغاء)
        private const int DelayPerEmployeeMs = 2500;

        // ===== الأدوات =====
        private readonly Label lblTitle = new(), lblClock = new(), lblStatus = new(), lblTotal = new();
        private readonly Button btnStart = new(), btnCancel = new();
        private readonly ProgressBar progressBar = new();
        private readonly DataGridView dgvResult = new();
        private readonly ListBox lstLog = new();

        // ===== مورد مشترك بين الـ Tasks (محمي بـ lock) =====
        private readonly object syncLock = new();
        private readonly List<PayrollRow> results = new();
        private int processed;
        private decimal totalNet;

        private CancellationTokenSource? cts;
        private Thread? clockThread;
        private volatile bool clockRunning;

        public PayrollForm()
        {
            BuildUI();
            Theme.Apply(this);
            Theme.AddHeader(this, "Payroll Report", "Background processing with progress, cancellation and thread-safe updates");
            lblTitle.Visible = false;
            SetState(false, "Ready");

            Load += (s, e) => StartClock();
            FormClosing += PayrollForm_FormClosing;
        }

        private void BuildUI()
        {
            Text = "Payroll Report";
            ClientSize = new Size(1000, 600);
            StartPosition = FormStartPosition.CenterScreen;

            lblTitle.Text = "Payroll Report (background processing)";
            lblTitle.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(20, 15);

            lblClock.Text = "Clock: --:--:--";
            lblClock.AutoSize = true;
            lblClock.Location = new Point(800, 22);
            lblClock.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            btnStart.Text = "Start Report";
            btnStart.SetBounds(20, 60, 180, 38);
            btnCancel.Text = "Cancel";
            btnCancel.SetBounds(210, 60, 120, 38);

            progressBar.Minimum = 0;
            progressBar.Maximum = 100;
            progressBar.SetBounds(20, 110, 960, 24);
            progressBar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(20, 142);

            dgvResult.SetBounds(20, 175, 640, 375);
            dgvResult.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            dgvResult.ReadOnly = true;
            dgvResult.AllowUserToAddRows = false;
            dgvResult.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            lstLog.SetBounds(680, 175, 300, 375);
            lstLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right;
            lstLog.HorizontalScrollbar = true;

            lblTotal.Text = "Total net payroll: -";
            lblTotal.AutoSize = true;
            lblTotal.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            lblTotal.Location = new Point(20, 562);
            lblTotal.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

            Controls.AddRange(new Control[] {
                lblTitle, lblClock, btnStart, btnCancel, progressBar,
                lblStatus, dgvResult, lstLog, lblTotal });

            btnStart.Click += btnStart_Click;
            btnCancel.Click += btnCancel_Click;
        }

        // ===== Worker Thread عادي: ساعة بتتحدث كل نص ثانية =====
        private void StartClock()
        {
            clockRunning = true;
            clockThread = new Thread(() =>
            {
                while (clockRunning)
                {
                    try
                    {
                        SetLabelText(lblClock, "Clock: " + DateTime.Now.ToString("HH:mm:ss"));
                    }
                    catch (ObjectDisposedException) { clockRunning = false; }
                    catch (InvalidOperationException) { clockRunning = false; }

                    Thread.Sleep(500); // آمن لأنه على Thread خلفي مش على الـ UI
                }
            });
            clockThread.IsBackground = true;
            clockThread.Start();
        }

        // ===== تحديث آمن للـ GUI من أي Thread =====
        private void SetLabelText(Label label, string text)
        {
            if (IsDisposed || !IsHandleCreated) return;

            if (label.InvokeRequired)
                label.Invoke(new Action(() => label.Text = text));
            else
                label.Text = text;
        }

        private void Log(string message)
        {
            if (IsDisposed || !IsHandleCreated) return;

            if (lstLog.InvokeRequired)
            {
                lstLog.BeginInvoke(new Action<string>(Log), message);
                return;
            }
            lstLog.Items.Add($"[{DateTime.Now:HH:mm:ss}] {message}");
            lstLog.TopIndex = lstLog.Items.Count - 1;
        }

        private void SetState(bool running, string status)
        {
            btnStart.Enabled = !running;
            btnCancel.Enabled = running;
            lblStatus.Text = "Status: " + status;
        }

        // ===== زرار Start (async: الفورم مش بيتجمد) =====
        private async void btnStart_Click(object? sender, EventArgs e)
        {
            string path;
            using (var dialog = new SaveFileDialog { Filter = "CSV file|*.csv", FileName = "PayrollReport.csv" })
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;
                path = dialog.FileName;
            }

            lock (syncLock)
            {
                results.Clear();
                processed = 0;
                totalNet = 0;
            }
            dgvResult.DataSource = null;
            lstLog.Items.Clear();
            progressBar.Value = 0;
            lblTotal.Text = "Total net payroll: -";

            cts = new CancellationTokenSource();
            CancellationToken token = cts.Token;

            // Progress<T> بيتعمل على الـ UI Thread فبيرجّع التحديثات للـ UI تلقائياً
            var progress = new Progress<ProgressInfo>(info =>
            {
                progressBar.Value = Math.Min(info.Percent, 100);
                lblStatus.Text = $"Status: {info.Message} ({info.Percent}%)";
            });

            string finalStatus = "Failed";
            SetState(true, "Processing");

            try
            {
                var employees = await LoadEmployeesAsync(token);
                if (employees.Count == 0)
                {
                    finalStatus = "Completed";
                    MessageBox.Show("No employees found.");
                    return;
                }
                Log($"Loaded {employees.Count} employees from the database.");

                await ProcessPayrollAsync(employees, progress, token);

                List<PayrollRow> snapshot;
                decimal sum;
                lock (syncLock)
                {
                    snapshot = results.OrderBy(r => r.Id).ToList();
                    sum = totalNet;
                }

                await WriteCsvAsync(path, snapshot, token);
                ShowResults(snapshot);
                lblTotal.Text = $"Total net payroll: {sum:N2}";
                progressBar.Value = 100;
                Log("Report saved to: " + path);

                finalStatus = "Completed";
                MessageBox.Show("Payroll report completed and saved.");
            }
            catch (OperationCanceledException)
            {
                finalStatus = "Cancelled";
                progressBar.Value = 0;
                Log("Operation cancelled by the user.");
            }
            catch (SqlException ex)
            {
                Log("Database error: " + ex.Message);
                MessageBox.Show("Database error: " + ex.Message, "Error",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (IOException ex)
            {
                Log("File error: " + ex.Message);
                MessageBox.Show("Could not write the file: " + ex.Message, "Error",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                Log("Unexpected error: " + ex.Message);
                MessageBox.Show("Unexpected error: " + ex.Message, "Error",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                cts?.Dispose();
                cts = null;
                if (!IsDisposed) SetState(false, finalStatus);
            }
        }

        private void btnCancel_Click(object? sender, EventArgs e)
        {
            if (cts == null) return;

            cts.Cancel();
            btnCancel.Enabled = false;
            lblStatus.Text = "Status: Cancelling...";
            Log("Cancel requested...");
        }

        // ===== قراءة الموظفين بشكل Async من القاعدة =====
        private async Task<List<EmpData>> LoadEmployeesAsync(CancellationToken token)
        {
            const string sql = @"SELECT e.EmployeeId, e.FullName, d.Name, e.Salary
                                 FROM Employees e
                                 JOIN Departments d ON e.DepartmentId = d.DepartmentId
                                 ORDER BY e.EmployeeId";
            var list = new List<EmpData>();

            using (var conn = Db.GetConnection())
            using (var cmd = new SqlCommand(sql, conn))
            {
                await conn.OpenAsync(token);
                using (SqlDataReader reader = await cmd.ExecuteReaderAsync(token))
                {
                    while (await reader.ReadAsync(token))
                    {
                        list.Add(new EmpData(reader.GetInt32(0), reader.GetString(1),
                                             reader.GetString(2), reader.GetDecimal(3)));
                    }
                }
            }
            return list;
        }

        // ===== معالجة المرتبات: Taskين (Workers) بيقسموا الموظفين، ونتايجهم مشتركة =====
        private async Task ProcessPayrollAsync(List<EmpData> employees,
                                               IProgress<ProgressInfo> progress,
                                               CancellationToken token)
        {
            int total = employees.Count;
            const int workers = 2;

            var tasks = Enumerable.Range(0, workers)
                .Select(w => Task.Run(() =>
                {
                    // كل worker بياخد موظف كل مرتين (0,2,4 والتاني 1,3,5)
                    for (int i = w; i < total; i += workers)
                    {
                        var emp = employees[i];
                        token.ThrowIfCancellationRequested();

                        // مدة المعالجة (بتصحى فوراً لو حصل Cancel)
                        if (token.WaitHandle.WaitOne(DelayPerEmployeeMs))
                            token.ThrowIfCancellationRequested();

                        decimal tax = emp.Salary > 12000 ? emp.Salary * 0.15m : emp.Salary * 0.10m;
                        decimal insurance = emp.Salary * 0.11m;
                        decimal net = emp.Salary - tax - insurance;
                        var row = new PayrollRow(emp.Id, emp.Name, emp.Department,
                                                 emp.Salary, tax, insurance, net);

                        // الـ Taskين بيعدّلوا نفس المتغيرات، فلازم lock
                        int percent;
                        lock (syncLock)
                        {
                            results.Add(row);
                            processed++;
                            totalNet += net;
                            percent = processed * 100 / total;
                        }

                        progress.Report(new ProgressInfo(percent, "Processed " + emp.Name));
                        Log($"{emp.Name} ({emp.Department}) -> net {net:N2}");
                    }
                }, token))
                .ToList();

            await Task.WhenAll(tasks);
        }

        // ===== كتابة ملف CSV بشكل Async =====
        private static async Task WriteCsvAsync(string path, List<PayrollRow> rows, CancellationToken token)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Id,Name,Department,Gross,Tax,Insurance,Net");

            foreach (var r in rows)
            {
                sb.AppendLine(string.Join(",",
                    r.Id,
                    Quote(r.Name),
                    Quote(r.Department),
                    r.Gross.ToString("0.00", CultureInfo.InvariantCulture),
                    r.Tax.ToString("0.00", CultureInfo.InvariantCulture),
                    r.Insurance.ToString("0.00", CultureInfo.InvariantCulture),
                    r.Net.ToString("0.00", CultureInfo.InvariantCulture)));
            }

            await File.WriteAllTextAsync(path, sb.ToString(), Encoding.UTF8, token);
        }

        private static string Quote(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";

        // ===== عرض النتايج في الجدول (على الـ UI Thread) =====
        private void ShowResults(List<PayrollRow> rows)
        {
            var dt = new DataTable();
            dt.Columns.Add("ID", typeof(int));
            dt.Columns.Add("Name", typeof(string));
            dt.Columns.Add("Department", typeof(string));
            dt.Columns.Add("Gross", typeof(decimal));
            dt.Columns.Add("Tax", typeof(decimal));
            dt.Columns.Add("Insurance", typeof(decimal));
            dt.Columns.Add("Net", typeof(decimal));

            foreach (var r in rows)
                dt.Rows.Add(r.Id, r.Name, r.Department, r.Gross, r.Tax, r.Insurance, r.Net);

            dgvResult.DataSource = dt;
            foreach (var col in new[] { "Gross", "Tax", "Insurance", "Net" })
                dgvResult.Columns[col]!.DefaultCellStyle.Format = "N2";
        }

        private void PayrollForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            clockRunning = false;   // نوقف خيط الساعة
            cts?.Cancel();          // نلغي أي عملية شغالة
        }
    }
}