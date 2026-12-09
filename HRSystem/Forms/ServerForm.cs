using System.Data;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using Microsoft.Data.SqlClient;
using HRSystem.Data;
using HRSystem.Network;

namespace HRSystem.Forms
{
    public class ServerForm : Form
    {
        // ===== بيانات كل عميل متصل =====
        private sealed class ClientSession
        {
            private readonly SemaphoreSlim writeLock = new(1, 1);

            public int Id { get; }
            public TcpClient Tcp { get; }
            public NetworkStream Stream { get; }
            public string Endpoint { get; }
            public int EmployeeId { get; set; }
            public string EmployeeName { get; set; } = "";

            public ClientSession(TcpClient tcp, int id)
            {
                Tcp = tcp;
                Id = id;
                Stream = tcp.GetStream();
                Endpoint = tcp.Client.RemoteEndPoint?.ToString() ?? "unknown";
            }

            public string Label => EmployeeId == 0
                ? $"Client #{Id} [{Endpoint}]"
                : $"{EmployeeName} [{Endpoint}]";

            // أكتر من Task ممكن يبعتوا لنفس العميل (رد + Broadcast)،
            // فالـ SemaphoreSlim بيمنع إن رسايلهم تتداخل في الـ Stream
            public async Task SendAsync(string message, CancellationToken token)
            {
                await writeLock.WaitAsync(token);
                try { await NetProtocol.WriteMessageAsync(Stream, message, token); }
                finally { writeLock.Release(); }
            }

            public void Close() => Tcp.Dispose();
        }

        // ===== الأدوات =====
        private readonly Label lblTitle = new(), lblIp = new(), lblStatus = new(), lblClients = new();
        private readonly TextBox txtPort = new(), txtBroadcast = new();
        private readonly Button btnStart = new(), btnStop = new(), btnBroadcast = new();
        private readonly ListBox lstClients = new(), lstLog = new();

        // ===== حالة السيرفر =====
        private TcpListener? listener;
        private CancellationTokenSource? serverCts;
        private readonly object clientsLock = new();
        private readonly List<ClientSession> clients = new();
        private int nextClientId = 0;

        public ServerForm()
        {
            BuildUI();
            Theme.Apply(this);
            Theme.AddHeader(this, "HR Server", "TCP server: multi-client handling, database access and broadcast");
            lblTitle.Visible = false;
            SetRunning(false);
            FormClosing += (s, e) => StopServer();
        }

        private void AddLabel(string text, int x, int y)
        {
            Controls.Add(new Label { Text = text, Left = x, Top = y, AutoSize = true });
        }

        private void BuildUI()
        {
            Text = "HR Server";
            ClientSize = new Size(1000, 600);
            StartPosition = FormStartPosition.CenterScreen;

            lblTitle.Text = "HR Server (TCP)";
            lblTitle.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(20, 15);

            AddLabel("Port:", 20, 70);
            txtPort.SetBounds(70, 66, 90, 28);
            txtPort.Text = "5000";
            btnStart.Text = "Start Server";
            btnStart.SetBounds(180, 62, 150, 36);
            btnStop.Text = "Stop Server";
            btnStop.SetBounds(340, 62, 150, 36);

            lblIp.Text = "Server IP: " + GetLocalIPv4();
            lblIp.AutoSize = true;
            lblIp.Location = new Point(510, 70);

            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(20, 108);

            lblClients.Text = "Connected clients: 0";
            lblClients.AutoSize = true;
            lblClients.Location = new Point(20, 140);
            lstClients.SetBounds(20, 168, 300, 320);
            lstClients.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;

            AddLabel("Server log:", 340, 140);
            lstLog.SetBounds(340, 168, 640, 320);
            lstLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lstLog.HorizontalScrollbar = true;

            txtBroadcast.SetBounds(20, 510, 700, 28);
            txtBroadcast.MaxLength = 500;
            txtBroadcast.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            btnBroadcast.Text = "Broadcast to All";
            btnBroadcast.SetBounds(730, 506, 250, 36);
            btnBroadcast.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;

            Controls.AddRange(new Control[] {
                lblTitle, txtPort, btnStart, btnStop, lblIp, lblStatus,
                lblClients, lstClients, lstLog, txtBroadcast, btnBroadcast });

            btnStart.Click += btnStart_Click;
            btnStop.Click += btnStop_Click;
            btnBroadcast.Click += btnBroadcast_Click;
        }

        private static string GetLocalIPv4()
        {
            try
            {
                foreach (var ip in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
                    if (ip.AddressFamily == AddressFamily.InterNetwork)
                        return ip.ToString();
            }
            catch (SocketException)
            {
                return "unknown";
            }
            return "127.0.0.1";
        }

        // ===== تحديث آمن للـ GUI من أي Thread =====
        private void UiInvoke(Action action)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                if (InvokeRequired) BeginInvoke(action);
                else action();
            }
            catch (ObjectDisposedException ex) { System.Diagnostics.Debug.WriteLine(ex.Message); }
            catch (InvalidOperationException ex) { System.Diagnostics.Debug.WriteLine(ex.Message); }
        }

        private void Log(string message)
        {
            UiInvoke(() =>
            {
                lstLog.Items.Add($"[{DateTime.Now:HH:mm:ss}] {message}");
                if (lstLog.Items.Count > 500) lstLog.Items.RemoveAt(0);
                lstLog.TopIndex = lstLog.Items.Count - 1;
            });
        }

        private void RefreshClientList()
        {
            string[] labels;
            lock (clientsLock)
            {
                labels = clients.Select(c => c.Label).ToArray();
            }

            UiInvoke(() =>
            {
                lstClients.Items.Clear();
                lstClients.Items.AddRange(labels);
                lblClients.Text = "Connected clients: " + labels.Length;
            });
        }

        private void SetRunning(bool running)
        {
            txtPort.Enabled = !running;
            btnStart.Enabled = !running;
            btnStop.Enabled = running;
            txtBroadcast.Enabled = running;
            btnBroadcast.Enabled = running;
            lblStatus.Text = running ? "Status: Listening on port " + txtPort.Text : "Status: Stopped";
        }

        // ===== Start / Stop =====
        private void btnStart_Click(object? sender, EventArgs e)
        {
            if (listener != null)
            {
                MessageBox.Show("The server is already running.");
                return;
            }
            if (!int.TryParse(txtPort.Text.Trim(), out int port) || port < 1 || port > 65535)
            {
                MessageBox.Show("Port must be a number between 1 and 65535.");
                return;
            }

            TcpListener l;
            try
            {
                l = new TcpListener(IPAddress.Any, port);
                l.Start();
            }
            catch (SocketException ex)
            {
                Log("Cannot start server: " + ex.Message);
                MessageBox.Show(
                    ex.SocketErrorCode == SocketError.AddressAlreadyInUse
                        ? "This port is already in use. Choose another port."
                        : "Cannot start the server: " + ex.Message,
                    "Network Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            listener = l;
            serverCts = new CancellationTokenSource();
            CancellationToken token = serverCts.Token;

            SetRunning(true);
            Log($"Server started. Listening on port {port}.");

            _ = Task.Run(() => AcceptLoopAsync(l, token));
        }

        private void btnStop_Click(object? sender, EventArgs e)
        {
            StopServer();
        }

        private void StopServer()
        {
            if (listener == null) return;

            serverCts?.Cancel();   // يوقف حلقات الاستقبال
            listener.Stop();       // يوقف استقبال اتصالات جديدة
            listener = null;

            List<ClientSession> snapshot;
            lock (clientsLock)
            {
                snapshot = clients.ToList();
                clients.Clear();
            }
            foreach (var c in snapshot) c.Close();

            serverCts?.Dispose();
            serverCts = null;

            RefreshClientList();
            SetRunning(false);
            Log("Server stopped. All connections closed.");
        }

        // ===== استقبال اتصالات العملاء (Async) =====
        private async Task AcceptLoopAsync(TcpListener l, CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    TcpClient tcp = await l.AcceptTcpClientAsync(token);
                    var session = new ClientSession(tcp, Interlocked.Increment(ref nextClientId));

                    lock (clientsLock)
                    {
                        clients.Add(session);
                    }
                    Log("Client connected: " + session.Label);
                    RefreshClientList();

                    // كل عميل بياخد Task مستقل
                    _ = Task.Run(() => HandleClientAsync(session, token));
                }
            }
            catch (OperationCanceledException) { Log("Accept loop ended."); }
            catch (ObjectDisposedException) { Log("Listener closed."); }
            catch (SocketException ex)
            {
                if (!token.IsCancellationRequested) Log("Accept error: " + ex.Message);
            }
        }

        // ===== التعامل مع عميل واحد (حلقة استقبال مستمرة) =====
        private async Task HandleClientAsync(ClientSession s, CancellationToken token)
        {
            string reason = "disconnected";
            try
            {
                while (!token.IsCancellationRequested)
                {
                    string? msg = await NetProtocol.ReadMessageAsync(s.Stream, token);
                    if (msg == null) { reason = "closed the connection"; break; }

                    Log($"Received from {s.Label}: {msg}");
                    string reply = await ProcessCommandAsync(s, msg);

                    await s.SendAsync(reply, token);
                    Log($"Sent to {s.Label}: {reply}");
                }
            }
            catch (OperationCanceledException) { reason = "server stopped"; }
            catch (IOException ex) { reason = "connection lost (" + ex.Message + ")"; }
            catch (InvalidDataException ex) { reason = "protocol error (" + ex.Message + ")"; }
            catch (ObjectDisposedException) { reason = "connection closed"; }
            finally
            {
                RemoveClient(s, reason);
            }
        }

        private void RemoveClient(ClientSession s, string reason)
        {
            bool removed;
            lock (clientsLock)
            {
                removed = clients.Remove(s);
            }
            s.Close();

            if (removed)
            {
                Log($"Client disconnected: {s.Label} - {reason}");
                RefreshClientList();
            }
        }

        // ===== تنفيذ أوامر العميل =====
        private async Task<string> ProcessCommandAsync(ClientSession s, string msg)
        {
            string[] p = msg.Split('|', 5);
            string cmd = p[0].ToUpperInvariant();

            try
            {
                switch (cmd)
                {
                    case "HELLO":
                        {
                            if (p.Length < 2 || !int.TryParse(p[1], out int empId) || empId <= 0)
                                return "ERROR|Invalid employee id.";

                            string? name = await GetEmployeeNameAsync(empId);
                            if (name == null) return "ERROR|Employee not found.";

                            s.EmployeeId = empId;
                            s.EmployeeName = name;
                            RefreshClientList();
                            return "WELCOME|" + name;
                        }

                    case "BALANCE":
                        {
                            if (s.EmployeeId == 0) return "ERROR|Send HELLO first.";
                            int? balance = await GetBalanceAsync(s.EmployeeId);
                            return balance == null ? "ERROR|No leave balance found." : "BALANCE|" + balance;
                        }

                    case "LEAVE":
                        {
                            if (s.EmployeeId == 0) return "ERROR|Send HELLO first.";
                            if (p.Length < 4) return "ERROR|Invalid leave request format.";

                            string type = p[1];
                            if (type != "Annual" && type != "Sick" && type != "Casual")
                                return "ERROR|Invalid leave type.";

                            if (!DateTime.TryParseExact(p[2], "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                                        DateTimeStyles.None, out DateTime start) ||
                                !DateTime.TryParseExact(p[3], "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                                        DateTimeStyles.None, out DateTime end))
                                return "ERROR|Invalid date format.";

                            if (end < start) return "ERROR|End date is before start date.";

                            string reason = p.Length >= 5 ? p[4] : "";
                            int days = (end - start).Days + 1;

                            int id = await InsertLeaveAsync(s.EmployeeId, type, start, end, days, reason);
                            Log($"Leave request #{id} saved to the database for {s.EmployeeName} ({days} days).");
                            return $"OK|Leave request #{id} submitted ({days} days). Status: Pending";
                        }

                    case "MSG":
                        {
                            if (s.EmployeeId == 0) return "ERROR|Send HELLO first.";
                            string text = p.Length >= 2 ? msg.Substring(4) : "";
                            Log($"Message from {s.EmployeeName}: {text}");
                            return "ACK|Message received by HR.";
                        }

                    default:
                        return "ERROR|Unknown command.";
                }
            }
            catch (SqlException ex)
            {
                Log("Database error: " + ex.Message);
                return "ERROR|Database error on the server.";
            }
        }

        // ===== عمليات قاعدة البيانات (Async + Parameters) =====
        private static async Task<string?> GetEmployeeNameAsync(int empId)
        {
            using var conn = Db.GetConnection();
            using var cmd = new SqlCommand("SELECT FullName FROM Employees WHERE EmployeeId=@id", conn);
            cmd.Parameters.Add("@id", SqlDbType.Int).Value = empId;
            await conn.OpenAsync();
            object? result = await cmd.ExecuteScalarAsync();
            return result == null || result == DBNull.Value ? null : result.ToString();
        }

        private static async Task<int?> GetBalanceAsync(int empId)
        {
            using var conn = Db.GetConnection();
            using var cmd = new SqlCommand("SELECT RemainingDays FROM LeaveBalances WHERE EmployeeId=@id", conn);
            cmd.Parameters.Add("@id", SqlDbType.Int).Value = empId;
            await conn.OpenAsync();
            object? result = await cmd.ExecuteScalarAsync();
            return result == null || result == DBNull.Value ? null : Convert.ToInt32(result);
        }

        private static async Task<int> InsertLeaveAsync(int empId, string type, DateTime start,
                                                        DateTime end, int days, string reason)
        {
            const string sql = @"INSERT INTO LeaveRequests (EmployeeId, LeaveType, StartDate, EndDate, Days, Reason, Status)
                                 OUTPUT INSERTED.LeaveId
                                 VALUES (@emp, @type, @start, @end, @days, @reason, 'Pending')";
            using var conn = Db.GetConnection();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@emp", SqlDbType.Int).Value = empId;
            cmd.Parameters.Add("@type", SqlDbType.NVarChar, 30).Value = type;
            cmd.Parameters.Add("@start", SqlDbType.Date).Value = start.Date;
            cmd.Parameters.Add("@end", SqlDbType.Date).Value = end.Date;
            cmd.Parameters.Add("@days", SqlDbType.Int).Value = days;
            cmd.Parameters.Add("@reason", SqlDbType.NVarChar, 200).Value =
                string.IsNullOrWhiteSpace(reason) ? DBNull.Value : reason.Trim();
            await conn.OpenAsync();
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        // ===== Broadcast لكل العملاء المتصلين =====
        private async void btnBroadcast_Click(object? sender, EventArgs e)
        {
            if (listener == null)
            {
                MessageBox.Show("The server is not running.");
                return;
            }

            string text = txtBroadcast.Text.Trim();
            if (text.Length == 0)
            {
                MessageBox.Show("Please enter a message to broadcast.");
                return;
            }

            List<ClientSession> snapshot;
            lock (clientsLock)
            {
                snapshot = clients.ToList();
            }
            if (snapshot.Count == 0)
            {
                MessageBox.Show("No clients are connected.");
                return;
            }

            CancellationToken token = serverCts?.Token ?? CancellationToken.None;
            int sent = 0;

            foreach (var c in snapshot)
            {
                try
                {
                    await c.SendAsync("BROADCAST|" + text, token);
                    sent++;
                }
                catch (IOException ex) { Log($"Broadcast to {c.Label} failed: {ex.Message}"); }
                catch (ObjectDisposedException) { Log($"Broadcast to {c.Label} failed: connection closed."); }
                catch (OperationCanceledException) { Log("Broadcast cancelled."); break; }
            }

            Log($"Broadcast sent to {sent} client(s): {text}");
            txtBroadcast.Clear();
        }
    }
}