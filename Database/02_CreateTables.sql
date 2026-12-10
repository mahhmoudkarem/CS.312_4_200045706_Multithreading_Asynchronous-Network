/* =====================================================================
   Script 2 of 3: tables, primary keys, foreign keys, constraints, indexes
   Safe to run more than once (each table is created only if missing).
   ===================================================================== */
USE [StudentManagementSystemDb];
GO

IF OBJECT_ID(N'dbo.Faculties', N'U') IS NULL
CREATE TABLE dbo.Faculties
(
    Id        INT IDENTITY(1,1) NOT NULL,
    Name      NVARCHAR(150)     NOT NULL,
    Code      NVARCHAR(10)      NOT NULL,
    CreatedAt DATETIME2         NOT NULL CONSTRAINT DF_Faculties_CreatedAt DEFAULT SYSDATETIME(),
    CONSTRAINT PK_Faculties PRIMARY KEY (Id),
    CONSTRAINT UQ_Faculties_Code UNIQUE (Code)
);
GO

IF OBJECT_ID(N'dbo.Roles', N'U') IS NULL
CREATE TABLE dbo.Roles
(
    Id   INT IDENTITY(1,1) NOT NULL,
    Name NVARCHAR(50)      NOT NULL,
    CONSTRAINT PK_Roles PRIMARY KEY (Id),
    CONSTRAINT UQ_Roles_Name UNIQUE (Name)
);
GO

IF OBJECT_ID(N'dbo.Departments', N'U') IS NULL
CREATE TABLE dbo.Departments
(
    Id          INT IDENTITY(1,1) NOT NULL,
    Name        NVARCHAR(100)     NOT NULL,
    Code        NVARCHAR(10)      NOT NULL,
    FacultyId   INT               NOT NULL,
    Description NVARCHAR(500)     NULL,
    CreatedAt   DATETIME2         NOT NULL CONSTRAINT DF_Departments_CreatedAt DEFAULT SYSDATETIME(),
    CONSTRAINT PK_Departments PRIMARY KEY (Id),
    CONSTRAINT FK_Departments_Faculties FOREIGN KEY (FacultyId) REFERENCES dbo.Faculties (Id),
    CONSTRAINT UQ_Departments_Faculty_Code UNIQUE (FacultyId, Code),
    CONSTRAINT UQ_Departments_Faculty_Name UNIQUE (FacultyId, Name)
);
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
CREATE TABLE dbo.Users
(
    Id           INT IDENTITY(1,1) NOT NULL,
    Username     NVARCHAR(50)      NOT NULL,
    PasswordHash NVARCHAR(100)     NOT NULL,
    RoleId       INT               NOT NULL,
    IsActive     BIT               NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT 1,
    CreatedAt    DATETIME2         NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSDATETIME(),
    LastLoginAt  DATETIME2         NULL,
    CONSTRAINT PK_Users PRIMARY KEY (Id),
    CONSTRAINT UQ_Users_Username UNIQUE (Username),
    CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles (Id)
);
GO

IF OBJECT_ID(N'dbo.Students', N'U') IS NULL
CREATE TABLE dbo.Students
(
    Id             INT IDENTITY(1,1) NOT NULL,
    StudentId      NVARCHAR(20)      NOT NULL,   -- generated Student ID (e.g. 202600001)
    FullName       NVARCHAR(150)     NOT NULL,
    NationalId     NVARCHAR(14)      NOT NULL,
    DateOfBirth    DATE              NOT NULL,
    Gender         INT               NOT NULL,   -- 1 = Male, 2 = Female
    PhoneNumber    NVARCHAR(20)      NOT NULL,
    Email          NVARCHAR(150)     NOT NULL,
    Address        NVARCHAR(250)     NOT NULL,
    FacultyId      INT               NOT NULL,
    DepartmentId   INT               NOT NULL,
    AcademicYear   INT               NOT NULL,
    EnrollmentDate DATETIME2         NOT NULL CONSTRAINT DF_Students_EnrollmentDate DEFAULT SYSDATETIME(),
    Status         INT               NOT NULL CONSTRAINT DF_Students_Status DEFAULT 1,  -- 1 Active, 2 Graduated, 3 Suspended
    UserId         INT               NOT NULL,
    CreatedAt      DATETIME2         NOT NULL CONSTRAINT DF_Students_CreatedAt DEFAULT SYSDATETIME(),
    UpdatedAt      DATETIME2         NOT NULL CONSTRAINT DF_Students_UpdatedAt DEFAULT SYSDATETIME(),
    CONSTRAINT PK_Students PRIMARY KEY (Id),
    CONSTRAINT UQ_Students_StudentId UNIQUE (StudentId),
    CONSTRAINT UQ_Students_NationalId UNIQUE (NationalId),
    CONSTRAINT UQ_Students_UserId UNIQUE (UserId),
    CONSTRAINT FK_Students_Faculties FOREIGN KEY (FacultyId) REFERENCES dbo.Faculties (Id),
    CONSTRAINT FK_Students_Departments FOREIGN KEY (DepartmentId) REFERENCES dbo.Departments (Id),
    CONSTRAINT FK_Students_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (Id),
    CONSTRAINT CK_Students_Gender CHECK (Gender IN (1, 2)),
    CONSTRAINT CK_Students_Status CHECK (Status IN (1, 2, 3)),
    CONSTRAINT CK_Students_AcademicYear CHECK (AcademicYear BETWEEN 1 AND 6)
);
GO

IF OBJECT_ID(N'dbo.Courses', N'U') IS NULL
CREATE TABLE dbo.Courses
(
    Id             INT IDENTITY(1,1) NOT NULL,
    CourseCode     NVARCHAR(20)      NOT NULL,
    CourseName     NVARCHAR(150)     NOT NULL,
    Description    NVARCHAR(500)     NULL,
    CreditHours    INT               NOT NULL,
    DepartmentId   INT               NOT NULL,
    AcademicYear   INT               NOT NULL,
    Semester       INT               NOT NULL,   -- 1 = First, 2 = Second
    InstructorName NVARCHAR(100)     NULL,
    CreatedAt      DATETIME2         NOT NULL CONSTRAINT DF_Courses_CreatedAt DEFAULT SYSDATETIME(),
    UpdatedAt      DATETIME2         NOT NULL CONSTRAINT DF_Courses_UpdatedAt DEFAULT SYSDATETIME(),
    CONSTRAINT PK_Courses PRIMARY KEY (Id),
    CONSTRAINT UQ_Courses_CourseCode UNIQUE (CourseCode),
    CONSTRAINT FK_Courses_Departments FOREIGN KEY (DepartmentId) REFERENCES dbo.Departments (Id),
    CONSTRAINT CK_Courses_CreditHours CHECK (CreditHours BETWEEN 1 AND 6),
    CONSTRAINT CK_Courses_AcademicYear CHECK (AcademicYear BETWEEN 1 AND 6),
    CONSTRAINT CK_Courses_Semester CHECK (Semester IN (1, 2))
);
GO

IF OBJECT_ID(N'dbo.Enrollments', N'U') IS NULL
CREATE TABLE dbo.Enrollments
(
    Id             INT IDENTITY(1,1) NOT NULL,
    StudentId      INT               NOT NULL,   -- references Students.Id
    CourseId       INT               NOT NULL,
    EnrollmentDate DATETIME2         NOT NULL CONSTRAINT DF_Enrollments_Date DEFAULT SYSDATETIME(),
    Grade          DECIMAL(5,2)      NULL,
    Status         INT               NOT NULL CONSTRAINT DF_Enrollments_Status DEFAULT 1,  -- 1 Enrolled, 2 Completed, 3 Failed
    CONSTRAINT PK_Enrollments PRIMARY KEY (Id),
    CONSTRAINT UQ_Enrollments_Student_Course UNIQUE (StudentId, CourseId),   -- no duplicate enrollment
    CONSTRAINT FK_Enrollments_Students FOREIGN KEY (StudentId) REFERENCES dbo.Students (Id),
    CONSTRAINT FK_Enrollments_Courses FOREIGN KEY (CourseId) REFERENCES dbo.Courses (Id),
    CONSTRAINT CK_Enrollments_Grade CHECK (Grade IS NULL OR (Grade >= 0 AND Grade <= 100)),
    CONSTRAINT CK_Enrollments_Status CHECK (Status IN (1, 2, 3))
);
GO

IF OBJECT_ID(N'dbo.Schedules', N'U') IS NULL
CREATE TABLE dbo.Schedules
(
    Id             INT IDENTITY(1,1) NOT NULL,
    CourseId       INT               NOT NULL,
    DayOfWeek      INT               NOT NULL,   -- 0 = Sunday ... 6 = Saturday
    StartTime      TIME(0)           NOT NULL,
    EndTime        TIME(0)           NOT NULL,
    Room           NVARCHAR(30)      NOT NULL,
    InstructorName NVARCHAR(100)     NOT NULL,
    CONSTRAINT PK_Schedules PRIMARY KEY (Id),
    CONSTRAINT FK_Schedules_Courses FOREIGN KEY (CourseId) REFERENCES dbo.Courses (Id) ON DELETE CASCADE,
    CONSTRAINT CK_Schedules_Day CHECK (DayOfWeek BETWEEN 0 AND 6),
    CONSTRAINT CK_Schedules_Time CHECK (EndTime > StartTime)
);
GO

-- Indexes used by search / filtering / reports
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Students_FullName' AND object_id = OBJECT_ID(N'dbo.Students'))
    CREATE INDEX IX_Students_FullName ON dbo.Students (FullName);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Students_Department' AND object_id = OBJECT_ID(N'dbo.Students'))
    CREATE INDEX IX_Students_Department ON dbo.Students (DepartmentId, AcademicYear);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Courses_Dept_Year_Semester' AND object_id = OBJECT_ID(N'dbo.Courses'))
    CREATE INDEX IX_Courses_Dept_Year_Semester ON dbo.Courses (DepartmentId, AcademicYear, Semester);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Enrollments_CourseId' AND object_id = OBJECT_ID(N'dbo.Enrollments'))
    CREATE INDEX IX_Enrollments_CourseId ON dbo.Enrollments (CourseId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Schedules_Day_Room' AND object_id = OBJECT_ID(N'dbo.Schedules'))
    CREATE INDEX IX_Schedules_Day_Room ON dbo.Schedules (DayOfWeek, Room);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Schedules_Day_Instructor' AND object_id = OBJECT_ID(N'dbo.Schedules'))
    CREATE INDEX IX_Schedules_Day_Instructor ON dbo.Schedules (DayOfWeek, InstructorName);
GO
