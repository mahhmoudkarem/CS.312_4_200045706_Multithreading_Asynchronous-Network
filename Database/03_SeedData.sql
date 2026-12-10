/* =====================================================================
   Script 3 of 3: initial data + sample data
   Safe to run more than once (every insert is guarded).

   Accounts created by this script
     Admin   : username  admin       password  Admin@12345
     Students: Student ID 202600001 .. 202600008   password  Student@123
   (passwords are stored as BCrypt hashes, never as plain text)
   ===================================================================== */
USE [StudentManagementSystemDb];
GO

DECLARE @AdminHash   NVARCHAR(100) = N'$2a$10$7cpULQfYZwM7o99PukV9o.v2rXmXt3rEK.Uw6G/Amh8Nny5k.7wyy';
DECLARE @StudentHash NVARCHAR(100) = N'$2a$10$IAPWBBbSFb1q4MGP.0fME.cbdWXnjHJI7I.hMs8R1A54QFGmUlWD6';

-- Roles
INSERT INTO dbo.Roles (Name)
SELECT v.Name FROM (VALUES (N'Admin'), (N'Student')) AS v(Name)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Roles r WHERE r.Name = v.Name);

-- Default faculty
INSERT INTO dbo.Faculties (Name, Code)
SELECT N'Faculty of Computers and Information', N'FCI'
WHERE NOT EXISTS (SELECT 1 FROM dbo.Faculties WHERE Code = N'FCI');

DECLARE @FacultyId INT = (SELECT Id FROM dbo.Faculties WHERE Code = N'FCI');

-- Departments (the General Department is a normal department)
INSERT INTO dbo.Departments (Name, Code, FacultyId, Description)
SELECT v.Name, v.Code, @FacultyId, v.Description
FROM (VALUES
    (N'Computer Science',       N'CS',  N'Computer Science department'),
    (N'Information Systems',    N'IS',  N'Information Systems department'),
    (N'Information Technology', N'IT',  N'Information Technology department'),
    (N'General Department',     N'GEN', N'General (preparatory) department')
) AS v(Name, Code, Description)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Departments d WHERE d.FacultyId = @FacultyId AND d.Code = v.Code);

-- Admin account
INSERT INTO dbo.Users (Username, PasswordHash, RoleId)
SELECT N'admin', @AdminHash, r.Id
FROM dbo.Roles r
WHERE r.Name = N'Admin' AND NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'admin');

-- ------------------------------------------------------------------ sample data
-- Sample student accounts
INSERT INTO dbo.Users (Username, PasswordHash, RoleId)
SELECT v.Code, @StudentHash, r.Id
FROM (VALUES (N'202600001'), (N'202600002'), (N'202600003'), (N'202600004'),
             (N'202600005'), (N'202600006'), (N'202600007'), (N'202600008')) AS v(Code)
CROSS JOIN dbo.Roles r
WHERE r.Name = N'Student' AND NOT EXISTS (SELECT 1 FROM dbo.Users u WHERE u.Username = v.Code);

-- Sample students
INSERT INTO dbo.Students (StudentId, FullName, NationalId, DateOfBirth, Gender, PhoneNumber, Email, Address,
                          FacultyId, DepartmentId, AcademicYear, Status, UserId)
SELECT v.Code, v.FullName, v.NationalId, v.Dob, v.Gender, v.Phone, v.Email, v.Address,
       @FacultyId, d.Id, v.AcademicYear, 1, u.Id
FROM (VALUES
    (N'202600001', N'Ahmed Mohamed Ali',      N'30201011234561', CAST('2002-01-01' AS DATE), 1, N'01001234561', N'ahmed.ali@example.com',     N'12 Nile St, Cairo',        N'CS',  1),
    (N'202600002', N'Sara Mahmoud Hassan',    N'30305121234562', CAST('2003-05-12' AS DATE), 2, N'01001234562', N'sara.hassan@example.com',   N'5 Tahrir Sq, Cairo',       N'CS',  1),
    (N'202600003', N'Omar Khaled Ibrahim',    N'30107221234563', CAST('2001-07-22' AS DATE), 1, N'01001234563', N'omar.ibrahim@example.com',  N'8 Corniche St, Giza',      N'IS',  2),
    (N'202600004', N'Mona Samir Adel',        N'30409091234564', CAST('2004-09-09' AS DATE), 2, N'01001234564', N'mona.adel@example.com',     N'21 Faisal St, Giza',       N'IS',  1),
    (N'202600005', N'Youssef Hany Mostafa',   N'30312301234565', CAST('2003-12-30' AS DATE), 1, N'01001234565', N'youssef.m@example.com',     N'3 Maadi Rd, Cairo',        N'IT',  1),
    (N'202600006', N'Laila Nabil Fathy',      N'30402181234566', CAST('2004-02-18' AS DATE), 2, N'01001234566', N'laila.fathy@example.com',   N'9 Heliopolis Ave, Cairo',  N'GEN', 1),
    (N'202600007', N'محمد أحمد عبد الله',      N'30006061234567', CAST('2000-06-06' AS DATE), 1, N'01001234567', N'mohamed.abdalla@example.com', N'15 El-Haram St, Giza',    N'CS',  2),
    (N'202600008', N'نور الهدى سعيد',          N'30508151234568', CAST('2005-08-15' AS DATE), 2, N'01001234568', N'nour.saeed@example.com',    N'7 Zamalek St, Cairo',      N'GEN', 1)
) AS v(Code, FullName, NationalId, Dob, Gender, Phone, Email, Address, DeptCode, AcademicYear)
JOIN dbo.Departments d ON d.FacultyId = @FacultyId AND d.Code = v.DeptCode
JOIN dbo.Users u ON u.Username = v.Code
WHERE NOT EXISTS (SELECT 1 FROM dbo.Students s WHERE s.StudentId = v.Code);

-- Sample courses
INSERT INTO dbo.Courses (CourseCode, CourseName, Description, CreditHours, DepartmentId, AcademicYear, Semester, InstructorName)
SELECT v.Code, v.Name, v.Description, v.Credits, d.Id, v.AcademicYear, v.Semester, v.Instructor
FROM (VALUES
    (N'CS101',  N'Programming Fundamentals',        N'Introduction to programming',          3, N'CS',  1, 1, N'Dr. Ahmed Hassan'),
    (N'CS102',  N'Discrete Mathematics',            N'Logic, sets and graphs',               3, N'CS',  1, 1, N'Dr. Mona Samir'),
    (N'CS103',  N'Introduction to Computing',       N'Computing concepts',                   3, N'CS',  1, 2, N'Dr. Ahmed Hassan'),
    (N'CS201',  N'Data Structures',                 N'Lists, trees and graphs',              3, N'CS',  2, 1, N'Dr. Khaled Ibrahim'),
    (N'IS101',  N'Introduction to Information Systems', N'Information systems basics',      3, N'IS',  1, 1, N'Dr. Sara Adel'),
    (N'IS201',  N'Database Systems',                N'Relational model and SQL',             4, N'IS',  2, 1, N'Dr. Omar Fathy'),
    (N'IT101',  N'Computer Networks Basics',        N'Networking fundamentals',              3, N'IT',  1, 1, N'Dr. Hany Mostafa'),
    (N'GEN101', N'English Language',                N'Academic English',                     2, N'GEN', 1, 1, N'Dr. Laila Nabil'),
    (N'GEN102', N'Mathematics I',                   N'Calculus and algebra',                 3, N'GEN', 1, 1, N'Dr. Tamer Zaki')
) AS v(Code, Name, Description, Credits, DeptCode, AcademicYear, Semester, Instructor)
JOIN dbo.Departments d ON d.FacultyId = @FacultyId AND d.Code = v.DeptCode
WHERE NOT EXISTS (SELECT 1 FROM dbo.Courses c WHERE c.CourseCode = v.Code);

-- Sample weekly schedule (no room or instructor conflicts)
INSERT INTO dbo.Schedules (CourseId, DayOfWeek, StartTime, EndTime, Room, InstructorName)
SELECT c.Id, v.Day, v.StartTime, v.EndTime, v.Room, c.InstructorName
FROM (VALUES
    (N'CS101',  6, CAST('09:00' AS TIME(0)), CAST('10:30' AS TIME(0)), N'A101'),
    (N'CS101',  3, CAST('09:00' AS TIME(0)), CAST('10:30' AS TIME(0)), N'A101'),
    (N'CS102',  6, CAST('10:45' AS TIME(0)), CAST('12:15' AS TIME(0)), N'A101'),
    (N'CS201',  0, CAST('09:00' AS TIME(0)), CAST('10:30' AS TIME(0)), N'B201'),
    (N'IS101',  0, CAST('10:45' AS TIME(0)), CAST('12:15' AS TIME(0)), N'A102'),
    (N'IS201',  1, CAST('09:00' AS TIME(0)), CAST('11:00' AS TIME(0)), N'B202'),
    (N'IT101',  1, CAST('11:15' AS TIME(0)), CAST('12:45' AS TIME(0)), N'A103'),
    (N'GEN101', 2, CAST('09:00' AS TIME(0)), CAST('10:00' AS TIME(0)), N'C301'),
    (N'GEN102', 2, CAST('10:15' AS TIME(0)), CAST('11:45' AS TIME(0)), N'C301')
) AS v(Code, Day, StartTime, EndTime, Room)
JOIN dbo.Courses c ON c.CourseCode = v.Code
WHERE NOT EXISTS (SELECT 1 FROM dbo.Schedules s WHERE s.CourseId = c.Id AND s.DayOfWeek = v.Day AND s.StartTime = v.StartTime);

-- Sample enrollments: every sample student takes the first-semester courses of their department and year
INSERT INTO dbo.Enrollments (StudentId, CourseId)
SELECT s.Id, c.Id
FROM dbo.Students s
JOIN dbo.Courses c ON c.DepartmentId = s.DepartmentId AND c.AcademicYear = s.AcademicYear AND c.Semester = 1
WHERE s.StudentId LIKE N'2026000%'
  AND NOT EXISTS (SELECT 1 FROM dbo.Enrollments e WHERE e.StudentId = s.Id AND e.CourseId = c.Id);

-- A few sample grades
UPDATE e SET Grade = 88.50, Status = 2
FROM dbo.Enrollments e
JOIN dbo.Students s ON s.Id = e.StudentId
JOIN dbo.Courses c ON c.Id = e.CourseId
WHERE s.StudentId = N'202600001' AND c.CourseCode = N'CS101' AND e.Grade IS NULL;

UPDATE e SET Grade = 42.00, Status = 3
FROM dbo.Enrollments e
JOIN dbo.Students s ON s.Id = e.StudentId
JOIN dbo.Courses c ON c.Id = e.CourseId
WHERE s.StudentId = N'202600002' AND c.CourseCode = N'CS102' AND e.Grade IS NULL;
GO
