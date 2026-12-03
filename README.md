# CS312 - HR Management System

Windows Forms (C#, .NET 10) + SQL Server LocalDB + ADO.NET.

## Setup
1. Open SQL Server Object Explorer, connect to (localdb)\MSSQLLocalDB.
2. Run Database/HRSystemDB.sql (creates HRSystemDB with tables and sample data).
3. Open HRSystem.slnx (or HRSystem.csproj) in Visual Studio and run.

## Features
Employees CRUD, search and filter, leave requests with transaction (commit/rollback),
statistics charts drawn with GDI+ from database data.	