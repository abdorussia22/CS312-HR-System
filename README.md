# CS312 - HR Management System

A Windows Forms (C#, .NET 10) application for managing employees and leave requests.
It uses SQL Server LocalDB with ADO.NET, GDI+ charts, multithreading, and a TCP client/server module.

## Requirements
- Visual Studio 2022 or later with the .NET desktop workload
- SQL Server Express LocalDB (installed with Visual Studio)

## Build and Run
1. Clone the repository and open the solution file (HRSystem.slnx, or HRSystem.csproj directly) in Visual Studio.
2. Set up the database (see below).
3. Press F5. The main window has buttons for every module.

## Database Setup
The script is in `HRSystem/Database/HRSystemDB.sql`. It creates the HRSystemDB database, tables, and sample data.

Option A: Open SQL Server Object Explorer, right-click (localdb)\MSSQLLocalDB, choose New Query, paste the script, and execute it.

Option B: From a command prompt:
`sqlcmd -S "(localdb)\MSSQLLocalDB" -i HRSystem\Database\HRSystemDB.sql`

Connection string: `Server=(localdb)\MSSQLLocalDB;Database=HRSystemDB;Trusted_Connection=True` (in `Data/Db.cs`). No passwords are used.

## Features
- **Employees**: CRUD, search, department filter, statistics (ADO.NET, parameterized queries, DataTable/DataAdapter, data binding).
- **Leaves**: leave requests and approval using a database transaction (commit/rollback).
- **Statistics**: bar and pie charts drawn with GDI+ from database data.

## Multithreading and Asynchronous Programming
- **Payroll Report** (Forms/PayrollForm.cs): computes net salaries in the background and exports a CSV file.
- `Task.Run`, `async/await`, and two worker tasks that share results protected by `lock`.
- Progress reporting with `Progress<T>` and a ProgressBar, plus cancellation with `CancellationTokenSource`.
- A background `Thread` updates a clock label.
- Thread-safe GUI updates with `InvokeRequired`, `Invoke`, and `BeginInvoke`.
- Exceptions are handled separately for cancellation, database, file, and unexpected errors.

## Network Application (TCP)
- **Server** (Forms/ServerForm.cs) and **Client** (Forms/ClientForm.cs), both opened from the main window.
- `TcpListener` with `AcceptTcpClientAsync`, `TcpClient` with `ConnectAsync`, and `NetworkStream` with `ReadAsync`/`WriteAsync`, using UTF-8.
- Message framing with a 4-byte length prefix (Network/NetProtocol.cs).
- Multi-client: each client is handled by its own Task; the connected-client list is protected by `lock`, and writes per client use `SemaphoreSlim`.
- Features: an employee client sends a leave request, the server saves it in the database and replies; balance check; messages; HR broadcast to all clients.
- Server log, connected-client list, validation, graceful disconnect and shutdown, and handling of SocketException and IOException.

### How to run the network demo
1. Open **Network Server**, keep port `5000` (default), and click **Start Server**. Allow the Windows Firewall prompt if it appears.
2. Open **Network Client** two times. Use Server IP `127.0.0.1` (the same PC) or the IP shown on the server window (another PC on the same network), port `5000`, and Employee ID `1` and `2`. Click **Connect**.
3. Send a leave request, check the balance, or send a message from a client.
4. From the server, type a message and click **Broadcast to All**.
5. Disconnect a client or stop the server to test disconnection handling.
