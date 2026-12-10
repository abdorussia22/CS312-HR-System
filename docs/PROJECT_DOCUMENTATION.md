# TEAM 41
# CS312 – HR Management System
## Project Technical Documentation

### 1. Project Introduction

The HR Management System is a desktop application developed using C# and Windows Forms on .NET 10. It is designed to manage employee records, leave requests, reports, and network communication between HR administrators and employees.

### 2. Project Objectives

- Simplify employee information management.
- Organize employee leave requests and approvals.
- Provide statistical reports and visualizations.
- Demonstrate multithreading and asynchronous programming.
- Implement TCP client-server communication.
- Apply database connectivity and transaction management.

### 3. Technologies and Tools

| Technology | Usage |
|---|---|
| C# | Main programming language |
| .NET 10 | Application framework |
| Windows Forms | Graphical user interface |
| SQL Server LocalDB | Database |
| ADO.NET | Database connectivity |
| GDI+ | Charts and visualization |
| TCP/IP | Network communication |

### 4. System Requirements

- Windows operating system.
- Visual Studio 2022 or later.
- .NET Desktop Development workload.
- SQL Server Express LocalDB.

### 5. System Modules

#### 5.1 Employee Management

This module manages employee records and provides:

- Create employee records.
- Update employee information.
- Delete employee records.
- Search employees.
- Filter employees by department.
- Display employee statistics.

#### 5.2 Leave Management

This module handles employee leave requests.

Main operations:
- Submit leave requests.
- Review and approve requests.
- Update leave information.
- Use database transactions with Commit and Rollback.

#### 5.3 Statistics and Reports

The system provides graphical reports using GDI+.

- Bar charts.
- Pie charts.
- Statistics generated from database records.

#### 5.4 Payroll Processing

The payroll module calculates net salaries in background tasks and exports payroll results to CSV.

It supports:
- Background processing.
- Progress reporting.
- Task cancellation.
- Exception handling.

### 6. Database Design

The application uses SQL Server LocalDB.

**Database Name:** HRSystemDB

**Database Script:** `HRSystem/Database/HRSystemDB.sql`

**Connection String:**

`Server=(localdb)\MSSQLLocalDB;Database=HRSystemDB;Trusted_Connection=True`

The application uses ADO.NET for database operations, parameterized queries, DataTables, and DataAdapters.

### 7. Multithreading and Asynchronous Programming

The project demonstrates several concurrency concepts:

- Task.Run for background execution.
- async/await for asynchronous operations.
- Thread for background clock updates.
- CancellationTokenSource for cancellation.
- Progress<T> for reporting task progress.
- lock for shared data protection.
- SemaphoreSlim for controlling concurrent writes.
- Invoke and BeginInvoke for thread-safe UI updates.

### 8. Network Communication (TCP)

The system includes a TCP Client/Server module.

**Server Components:**
- TcpListener.
- AcceptTcpClientAsync.
- Client connection management.
- Server logging.
- HR broadcast functionality.

**Client Components:**
- TcpClient.
- ConnectAsync.
- NetworkStream.
- Leave request submission.
- Leave balance checking.
- Messaging.

**Network Protocol:**

The application uses UTF-8 messages with a 4-byte length prefix for message framing.

### 9. Running the Application

1. Open `HRSystem.slnx` in Visual Studio.
2. Ensure the required .NET workload is installed.
3. Execute the database script `HRSystemDB.sql`.
4. Verify the database connection string in `Data/Db.cs`.
5. Build the solution.
6. Press F5 to run the application.

### 10. Network Demo Setup

1. Open the Network Server module.
2. Keep the default port 5000.
3. Click Start Server.
4. Open two Network Client windows.
5. Enter `127.0.0.1` as the server IP when testing on the same PC.
6. Use Employee IDs 1 and 2.
7. Connect and test leave requests, balance checking, and messaging.
8. Test HR broadcast from the server.

### 11. Testing

The following functions should be tested:

- Employee CRUD operations.
- Employee searching and filtering.
- Leave request submission and approval.
- Database transaction handling.
- Payroll calculations.
- CSV export.
- Task cancellation.
- TCP client connections.
- Multiple-client communication.
- Server shutdown and client disconnection.

### 12. Conclusion

The HR Management System demonstrates the practical application of desktop application development, database management, multithreading, asynchronous programming, and TCP network communication.

**TEAM 41 – CS312**
