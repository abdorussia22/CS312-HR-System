IF DB_ID('HRSystemDB') IS NULL
    CREATE DATABASE HRSystemDB;
GO

USE HRSystemDB;
GO

IF OBJECT_ID('Evaluations') IS NOT NULL DROP TABLE Evaluations;
IF OBJECT_ID('LeaveRequests') IS NOT NULL DROP TABLE LeaveRequests;
IF OBJECT_ID('LeaveBalances') IS NOT NULL DROP TABLE LeaveBalances;
IF OBJECT_ID('Employees') IS NOT NULL DROP TABLE Employees;
IF OBJECT_ID('Departments') IS NOT NULL DROP TABLE Departments;
GO

CREATE TABLE Departments (
    DepartmentId INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL UNIQUE
);

CREATE TABLE Employees (
    EmployeeId INT IDENTITY(1,1) PRIMARY KEY,
    FullName NVARCHAR(100) NOT NULL,
    DepartmentId INT NOT NULL,
    JobTitle NVARCHAR(80) NULL,
    Email NVARCHAR(100) NOT NULL,
    Phone NVARCHAR(20) NULL,
    Salary DECIMAL(10,2) NOT NULL CHECK (Salary > 0),
    HireDate DATE NOT NULL,
    CONSTRAINT FK_Employees_Departments
        FOREIGN KEY (DepartmentId) REFERENCES Departments(DepartmentId)
);

CREATE TABLE LeaveBalances (
    EmployeeId INT PRIMARY KEY,
    RemainingDays INT NOT NULL CHECK (RemainingDays >= 0),
    CONSTRAINT FK_LeaveBalances_Employees
        FOREIGN KEY (EmployeeId) REFERENCES Employees(EmployeeId) ON DELETE CASCADE
);

CREATE TABLE LeaveRequests (
    LeaveId INT IDENTITY(1,1) PRIMARY KEY,
    EmployeeId INT NOT NULL,
    LeaveType NVARCHAR(30) NOT NULL,
    StartDate DATE NOT NULL,
    EndDate DATE NOT NULL,
    Days INT NOT NULL CHECK (Days > 0),
    Reason NVARCHAR(200) NULL,
    Status NVARCHAR(20) NOT NULL DEFAULT 'Pending',
    CONSTRAINT FK_LeaveRequests_Employees
        FOREIGN KEY (EmployeeId) REFERENCES Employees(EmployeeId) ON DELETE CASCADE
);

CREATE TABLE Evaluations (
    EvaluationId INT IDENTITY(1,1) PRIMARY KEY,
    EmployeeId INT NOT NULL,
    EvalDate DATE NOT NULL,
    Score INT NOT NULL CHECK (Score BETWEEN 1 AND 10),
    Comments NVARCHAR(300) NULL,
    CONSTRAINT FK_Evaluations_Employees
        FOREIGN KEY (EmployeeId) REFERENCES Employees(EmployeeId) ON DELETE CASCADE
);
GO

-- بيانات أولية
INSERT INTO Departments (Name) VALUES ('HR'), ('IT'), ('Finance'), ('Sales'), ('Marketing');

INSERT INTO Employees (FullName, DepartmentId, JobTitle, Email, Phone, Salary, HireDate) VALUES
('Ahmed Hassan', 2, 'Developer', 'ahmed@company.com', '01012345678', 15000, '2023-03-01'),
('Mona Ali', 1, 'HR Specialist', 'mona@company.com', '01123456789', 12000, '2022-07-15'),
('Omar Khaled', 3, 'Accountant', 'omar@company.com', '01234567890', 13000, '2021-01-10'),
('Sara Mahmoud', 4, 'Sales Rep', 'sara@company.com', '01098765432', 9000, '2024-02-20'),
('Youssef Adel', 2, 'Network Engineer', 'youssef@company.com', '01511223344', 14000, '2022-11-05'),
('Nour Samir', 5, 'Designer', 'nour@company.com', '01055667788', 10000, '2023-09-12');

INSERT INTO LeaveBalances (EmployeeId, RemainingDays)
SELECT EmployeeId, 21 FROM Employees;

INSERT INTO LeaveRequests (EmployeeId, LeaveType, StartDate, EndDate, Days, Reason, Status) VALUES
(1, 'Annual', '2026-12-10', '2026-12-12', 3, 'Family trip', 'Pending'),
(4, 'Sick', '2026-11-20', '2026-11-21', 2, 'Flu', 'Approved');

INSERT INTO Evaluations (EmployeeId, EvalDate, Score, Comments) VALUES
(1, '2026-06-30', 8, 'Great work'),
(2, '2026-06-30', 9, 'Excellent'),
(3, '2026-06-30', 7, 'Good');
GO