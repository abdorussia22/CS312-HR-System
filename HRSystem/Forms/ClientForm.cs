using System.Globalization;
using System.Net.Sockets;
using HRSystem.Network;

namespace HRSystem.Forms
{
    public class ClientForm : Form
    {
        // ===== الأدوات =====
        private readonly Label lblTitle = new(), lblStatus = new(), lblBalance = new();
        private readonly TextBox txtServer = new(), txtPort = new(), txtEmpId = new(),
                                 txtReason = new(), txtMessage = new();
        private readonly ComboBox cmbType = new();
        private readonly DateTimePicker dtpStart = new(), dtpEnd = new();
        private readonly Button btnConnect = new(), btnDisconnect = new(), btnSendLeave = new(),
                                btnBalance = new(), btnSendMsg = new();
        private readonly ListBox lstLog = new();

        // ===== حالة الاتصال =====
        private TcpClient? client;
        private NetworkStream? stream;
        private CancellationTokenSource? cts;
        private readonly SemaphoreSlim sendLock = new(1, 1);
        private bool registered;

        public ClientForm()
        {
            BuildUI();
            Theme.Apply(this);
            Theme.AddHeader(this, "Employee Client", "Connect to the HR server, send leave requests and receive broadcasts");
            lblTitle.Visible = false;
            SetState(false);
            FormClosing += (s, e) => { if (client != null) Disconnect("Form closed."); };
        }

        private void AddLabel(string text, int x, int y)
        {
            Controls.Add(new Label { Text = text, Left = x, Top = y, AutoSize = true });
        }

        private void BuildUI()
        {
            Text = "Employee Client";
            ClientSize = new Size(1000, 600);
            StartPosition = FormStartPosition.CenterScreen;

            lblTitle.Text = "Employee Client (TCP)";
            lblTitle.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(20, 15);

            AddLabel("Server IP:", 20, 72);
            txtServer.SetBounds(105, 68, 140, 28);
            txtServer.Text = "127.0.0.1";
            AddLabel("Port:", 265, 72);
            txtPort.SetBounds(315, 68, 80, 28);
            txtPort.Text = "5000";
            AddLabel("Employee ID:", 415, 72);
            txtEmpId.SetBounds(520, 68, 80, 28);
            txtEmpId.Text = "1";

            btnConnect.Text = "Connect";
            btnConnect.SetBounds(620, 64, 150, 36);
            btnDisconnect.Text = "Disconnect";
            btnDisconnect.SetBounds(780, 64, 150, 36);

            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(20, 110);

            AddLabel("Leave type:", 20, 148);
            cmbType.SetBounds(20, 173, 200, 28);
            cmbType.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbType.Items.AddRange(new object[] { "Annual", "Sick", "Casual" });
            cmbType.SelectedIndex = 0;

            AddLabel("Start date:", 240, 148);
            dtpStart.SetBounds(240, 173, 200, 28);
            AddLabel("End date:", 460, 148);
            dtpEnd.SetBounds(460, 173, 200, 28);

            AddLabel("Reason:", 680, 148);
            txtReason.SetBounds(680, 173, 300, 28);
            txtReason.MaxLength = 200;

            btnSendLeave.Text = "Send Leave Request";
            btnSendLeave.SetBounds(20, 218, 220, 38);
            btnBalance.Text = "Check Balance";
            btnBalance.SetBounds(250, 218, 180, 38);
            lblBalance.Text = "Balance: -";
            lblBalance.AutoSize = true;
            lblBalance.Location = new Point(450, 228);

            txtMessage.SetBounds(20, 275, 640, 28);
            txtMessage.MaxLength = 500;
            btnSendMsg.Text = "Send Message";
            btnSendMsg.SetBounds(670, 271, 200, 36);

            lstLog.SetBounds(20, 320, 960, 260);
            lstLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lstLog.HorizontalScrollbar = true;

            Controls.AddRange(new Control[] {
                lblTitle, txtServer, txtPort, txtEmpId, btnConnect, btnDisconnect, lblStatus,
                cmbType, dtpStart, dtpEnd, txtReason, btnSendLeave, btnBalance, lblBalance,
                txtMessage, btnSendMsg, lstLog });

            btnConnect.Click += btnConnect_Click;
            btnDisconnect.Click += btnDisconnect_Click;
            btnSendLeave.Click += btnSendLeave_Click;
            btnBalance.Click += btnBalance_Click;
            btnSendMsg.Click += btnSendMsg_Click;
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

        // تفعيل وتعطيل الأدوات حسب حالة الاتصال
        private void SetState(bool connected)
        {
            txtServer.Enabled = !connected;
            txtPort.Enabled = !connected;
            txtEmpId.Enabled = !connected;
            btnConnect.Enabled = !connected;

            btnDisconnect.Enabled = connected;
            cmbType.Enabled = connected;
            dtpStart.Enabled = connected;
            dtpEnd.Enabled = connected;
            txtReason.Enabled = connected;
            btnSendLeave.Enabled = connected;
            btnBalance.Enabled = connected;
            txtMessage.Enabled = connected;
            btnSendMsg.Enabled = connected;

            lblStatus.Text = connected
                ? $"Status: Connected to {txtServer.Text}:{txtPort.Text}"
                : "Status: Disconnected";
            if (!connected)
            {
                lblBalance.Text = "Balance: -";
                registered = false;
            }
        }

        // ===== Connect (Async) =====
        private async void btnConnect_Click(object? sender, EventArgs e)
        {
            if (client != null)
            {
                MessageBox.Show("Already connected.");
                return;
            }

            string host = txtServer.Text.Trim();
            if (host.Length == 0)
            {
                MessageBox.Show("Please enter the server address.");
                return;
            }
            if (!int.TryParse(txtPort.Text.Trim(), out int port) || port < 1 || port > 65535)
            {
                MessageBox.Show("Port must be a number between 1 and 65535.");
                return;
            }
            if (!int.TryParse(txtEmpId.Text.Trim(), out int empId) || empId <= 0)
            {
                MessageBox.Show("Employee ID must be a positive number.");
                return;
            }

            btnConnect.Enabled = false;
            lblStatus.Text = "Status: Connecting...";

            var tcp = new TcpClient();
            var localCts = new CancellationTokenSource();
            try
            {
                // مهلة 5 ثواني للاتصال
                using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(localCts.Token))
                {
                    timeout.CancelAfter(TimeSpan.FromSeconds(5));
                    await tcp.ConnectAsync(host, port, timeout.Token);
                }

                client = tcp;
                stream = tcp.GetStream();
                cts = localCts;
                SetState(true);
                Log($"Connected to {host}:{port}");

                NetworkStream s = stream;
                CancellationToken token = localCts.Token;
                _ = Task.Run(() => ReceiveLoopAsync(tcp, s, token));

                await SendAsync("HELLO|" + empId);
            }
            catch (OperationCanceledException)
            {
                tcp.Dispose();
                localCts.Dispose();
                Log("Connection timed out.");
                SetState(false);
            }
            catch (SocketException ex)
            {
                tcp.Dispose();
                localCts.Dispose();
                Log("Connection failed: " + ex.Message);
                MessageBox.Show(
                    "Could not connect. Make sure the server is running and the IP and port are correct.\n\n" + ex.Message,
                    "Network Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                SetState(false);
            }
        }

        // ===== حلقة استقبال مستمرة في الخلفية =====
        private async Task ReceiveLoopAsync(TcpClient tcp, NetworkStream s, CancellationToken token)
        {
            string reason = "Disconnected.";
            try
            {
                while (!token.IsCancellationRequested)
                {
                    string? msg = await NetProtocol.ReadMessageAsync(s, token);
                    if (msg == null)
                    {
                        reason = "The server closed the connection.";
                        break;
                    }
                    UiInvoke(() => HandleServerMessage(msg));
                }
            }
            catch (OperationCanceledException) { return; }   // إحنا اللي قفلنا الاتصال
            catch (ObjectDisposedException) { return; }
            catch (IOException ex) { reason = "Connection lost: " + ex.Message; }
            catch (InvalidDataException ex) { reason = "Protocol error: " + ex.Message; }

            // انقطاع من ناحية السيرفر
            UiInvoke(() =>
            {
                if (client == tcp) Disconnect(reason);
            });
        }

        // ===== معالجة رسايل السيرفر (بتتنفذ على الـ UI Thread) =====
        private void HandleServerMessage(string msg)
        {
            string[] p = msg.Split('|', 2);
            string cmd = p[0];
            string body = p.Length > 1 ? p[1] : "";

            switch (cmd)
            {
                case "WELCOME":
                    registered = true;
                    lblStatus.Text = "Status: Connected as " + body;
                    Log("Server: welcome, " + body);
                    break;

                case "BROADCAST":
                    System.Media.SystemSounds.Asterisk.Play();
                    Log("BROADCAST from HR: " + body);
                    break;

                case "OK":
                case "ACK":
                    Log("Server: " + body);
                    break;

                case "BALANCE":
                    lblBalance.Text = $"Balance: {body} days";
                    Log("Leave balance: " + body + " days");
                    break;

                case "ERROR":
                    Log("Server error: " + body);
                    if (!registered)
                    {
                        Disconnect("Registration failed: " + body);
                        MessageBox.Show("Registration failed: " + body, "Error",
                                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                    break;

                default:
                    Log("Unknown message from server: " + msg);
                    break;
            }
        }

        // ===== إرسال رسالة (Async) =====
        private async Task<bool> SendAsync(string message)
        {
            if (client == null || stream == null || cts == null)
            {
                MessageBox.Show("You are not connected to the server.");
                return false;
            }

            NetworkStream s = stream;
            CancellationToken token = cts.Token;

            try
            {
                await sendLock.WaitAsync(token);
                try { await NetProtocol.WriteMessageAsync(s, message, token); }
                finally { sendLock.Release(); }

                Log("Sent: " + message);
                return true;
            }
            catch (OperationCanceledException) { return false; }
            catch (IOException ex)
            {
                Log("Send failed: " + ex.Message);
                Disconnect("Connection lost.");
                return false;
            }
            catch (ObjectDisposedException)
            {
                Log("Send failed: the connection is closed.");
                return false;
            }
        }

        private bool EnsureReady()
        {
            if (client == null || !registered)
            {
                MessageBox.Show("Please connect first and wait for the welcome message.");
                return false;
            }
            return true;
        }

        private async void btnSendLeave_Click(object? sender, EventArgs e)
        {
            if (!EnsureReady()) return;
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

            string start = dtpStart.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string end = dtpEnd.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            await SendAsync($"LEAVE|{cmbType.SelectedItem}|{start}|{end}|{txtReason.Text.Trim()}");
            txtReason.Clear();
        }

        private async void btnBalance_Click(object? sender, EventArgs e)
        {
            if (!EnsureReady()) return;
            await SendAsync("BALANCE");
        }

        private async void btnSendMsg_Click(object? sender, EventArgs e)
        {
            if (!EnsureReady()) return;

            string text = txtMessage.Text.Trim();
            if (text.Length == 0)
            {
                MessageBox.Show("Please enter a message.");
                return;
            }
            if (await SendAsync("MSG|" + text)) txtMessage.Clear();
        }

        private void btnDisconnect_Click(object? sender, EventArgs e)
        {
            if (client == null)
            {
                MessageBox.Show("You are not connected.");
                return;
            }
            Disconnect("Disconnected from the server.");
        }

        // ===== قفل الاتصال بأمان وإرجاع الواجهة لحالتها =====
        private void Disconnect(string reason)
        {
            if (client == null) return;

            cts?.Cancel();
            client.Dispose();   // بيقفل الـ NetworkStream كمان
            client = null;
            stream = null;
            cts?.Dispose();
            cts = null;

            SetState(false);
            Log(reason);
        }
    }
}