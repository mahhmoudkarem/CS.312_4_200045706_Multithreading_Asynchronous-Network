# CS312 requirements -> where they are implemented

| # | Requirement | Implementation |
|---|---|---|
| 1 | Database design | `Database/02_CreateTables.sql` (8 tables, PK/FK/UNIQUE/CHECK, indexes), `Database/03_SeedData.sql` (initial + sample data) |
| 2 | ADO.NET connectivity | `Infrastructure/Data/SqlDb.cs` (`SqlConnection` in `using` blocks, `SqlCommand`), connection string in `WinForms/appsettings.json`, connection errors: `Data/DatabaseInitializer.cs`, `WinForms/Helpers/SqlErrorTranslator.cs` |
| 3 | Reading data | `SqlDb.QueryAsync` (`ExecuteReader` / `SqlDataReader`), `SqlDb.ExecuteScalarAsync` / `ExecuteCountAsync` (`ExecuteScalar`), NULL handling in `Data/Sql.cs` (`Rd.*` use `IsDBNull`) |
| 4 | CRUD | `Infrastructure/Repositories/*Repository.cs` (INSERT / SELECT / UPDATE / DELETE with `ExecuteNonQuery`, WHERE on primary key) called from `Services/*Service.cs` |
| 5 | Parameterized SQL | every repository method; typed parameters from `Data/Sql.cs` (`Sql.Int`, `Sql.NVar`, `Sql.Date`, ...). LIKE wildcards are escaped by `Sql.Like` |
| 6 | Search / filtering | `StudentRepository.SearchAsync` (name, Student ID, department, year, status); also courses, enrollments, schedules, departments, reports |
| 7 | Disconnected access | `SqlDb.FillTableAsync` / `FillDataSetAsync` (`SqlDataAdapter.Fill`): `StudentRepository.SearchTableAsync` (DataTable), `StudentRepository.GetAcademicDataSetAsync` (DataSet with 2 tables), `ReportRepository` (DataTable) |
| 8 | Data binding | `WinForms/Forms/StudentsForm.cs` and `ReportsForm.cs` (DataTable -> `BindingSource` -> DataGridView); `Helpers/Ui.Bind` (BindingSource for all other grids) |
| 9 | DataGridView | `Helpers/Ui.StyleGrid`, all list forms (`StudentsForm`, `CoursesForm`, `DepartmentsForm`, `EnrollmentsForm`, `SchedulesForm`, `ReportsForm`) |
| 10 | Refresh / reload | every form calls `LoadAsync()` after add / edit / delete |
| 11 | Select + edit | grid selection -> `Add/Edit*Form` loads the record by primary key (`GetForEditAsync`), update / delete by primary key |
| 12 | Input validation | `Services/Validation/*Validator.cs`, UI checks + `ErrorProvider` (`Helpers/BaseForm.ApplyResult`) |
| 13 | Exception handling | `BaseForm.SafeAsync`, `App.HandleException`, `SqlErrorTranslator` (2601/2627/547/515/...), unique / FK handling in services via `IUnitOfWork` |
| 14 | Transactions | `SqlDb.BeginTransactionAsync / CommitAsync / RollbackAsync`; used in `StudentService.CreateCoreAsync` (Users + Students), `UpdateAsync` (student + password), `DeleteAsync` (student + user) - same connection and transaction for all commands |
| 15 | Reports / statistics | `Infrastructure/Repositories/DashboardRepository.cs`, `ReportRepository.cs` (COUNT, SUM, GROUP BY, percentages), `Services/ReportService.cs`, charts in `WinForms/Controls/AdminHomeView.cs` |
