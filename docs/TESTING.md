# Manual test checklist (run these on your machine and mark PASS / FAIL)

| # | Test | Expected result | Result |
|---|---|---|---|
| 1 | Delete the database, start the app | database + tables + sample data are created, login screen appears | |
| 2 | Start the app a second time | data is kept (no duplicate sample data) | |
| 3 | Login admin / Admin@12345 | admin dashboard shows counts > 0 | |
| 4 | Login with a wrong password | "Invalid credentials" message | |
| 5 | Students -> Add student (valid data) | student appears in the grid, Student ID shown | |
| 6 | Add student with a 13-digit National ID | red field + message, nothing saved | |
| 7 | Add student with an existing National ID | "already exists" message | |
| 8 | Edit a student, change the phone | grid refreshes with the new value | |
| 9 | Delete a student without enrollments | row disappears, the login account is deleted too | |
| 10 | Delete a student with enrollments | blocked with a clear message | |
| 11 | Search: type part of a name / Student ID | grid filters while typing | |
| 12 | Filter by department + year + status | combined filtering works | |
| 13 | Try the text `'; DROP TABLE Students;--` in the search box | no error, no rows, table still exists | |
| 14 | Courses: add / edit / delete, duplicate code | CRUD works, duplicate code rejected | |
| 15 | Enroll a student in a course of another year | rejected with a message | |
| 16 | Enroll the same student twice | rejected | |
| 17 | Schedules: overlapping room / instructor | rejected with the conflicting course shown | |
| 18 | Student login 202600001 / Student@123 | student dashboard, timetable, courses | |
| 19 | Transaction rollback: in SSMS run `ALTER TABLE Students ADD CONSTRAINT CK_RollbackTest CHECK (FullName <> N'Rollback Test')`, then register a new student named `Rollback Test` | registration fails, and `SELECT COUNT(*) FROM Users` is unchanged (the Users INSERT was rolled back). Afterwards run `ALTER TABLE Students DROP CONSTRAINT CK_RollbackTest` | |
| 20 | Reports: generate all 11, export PDF / Excel, print preview | data from the database, files created | |
| 21 | Close and reopen the app | all data still there | |
