# Student Management System - CS312 (ADO.NET + Multithreading + Network)

Windows Forms desktop application (C#, .NET 8, SQL Server) with three programs in one solution:

| Program | Project | Purpose |
|---|---|---|
| **Main application** | `StudentManagementSystem.WinForms` | Admin / student desktop app (CRUD, reports, background tasks) |
| **Administration server** | `StudentManagementSystem.Server` | TCP server that answers student requests using the same database |
| **Student client** | `StudentManagementSystem.Client` | TCP client used by students (login, courses, enrollment requests, messages) |

Shared projects: `Core` (DTOs, interfaces), `Infrastructure` (ADO.NET data access), `Services` (business rules),
`Network` (TCP protocol, `AsyncTcpServer`, `AsyncTcpClientConnection`).
All data access uses ADO.NET (`Microsoft.Data.SqlClient`) - no ORM.

## Requirements
- Visual Studio 2022 (17.8+) with the **.NET desktop development** workload (or the .NET 8 SDK)
- SQL Server LocalDB (installed with Visual Studio), SQL Server Express or any SQL Server instance
- Internet access for the first NuGet restore

## 1. Database setup
The database is created automatically on the first run by the scripts in `Database/`
(only when the database / tables are missing). To create it manually in SSMS, run in order:
1. `Database/01_CreateDatabase.sql`
2. `Database/02_CreateTables.sql`
3. `Database/03_SeedData.sql` (roles, faculty, departments, admin, sample students / courses / schedules / enrollments)

Connection string: `appsettings.json` of the **WinForms** and **Server** projects -> `ConnectionStrings:DefaultConnection`
(default: LocalDB + Windows authentication, no password in the repository). Both programs must use the same database.
For SQL Server Express: `Server=.\\SQLEXPRESS;Database=StudentManagementSystemDb;Trusted_Connection=True;TrustServerCertificate=True`.

| Role | Login | Password |
|---|---|---|
| Admin | `admin` | `Admin@12345` |
| Student | `202600001` ... `202600008` | `Student@123` |

## 2. Build and run the main application
Open `StudentManagementSystem.sln`, set **StudentManagementSystem.WinForms** as startup project, press **F5**
(or run `Run.bat`).

## 3. Run the network application (server + clients)
**Option A - Visual Studio:** right-click the solution -> *Configure Startup Projects* -> *Multiple startup projects* ->
set **StudentManagementSystem.Server** and **StudentManagementSystem.Client** to *Start*, then F5.
Start a second client with *right-click the Client project -> Debug -> Start New Instance*.

**Option B - script:** run `RunNetworkDemo.bat` (builds once, starts the server and two clients).

1. In the **Server** window keep port **5050** (or choose another one) and press **Start Server**.
2. In each **Client** window: server address `127.0.0.1` (use the server PC's IP address when the clients run on other
   computers in the same network), port `5050`, press **Connect**.
3. Log in with a student account (for example `202600001` / `Student@123`) and use the tabs:
   *My enrollments*, *Available courses* (select a course and **Send enrollment request**), *Timetable*, *Messages*.
4. In the **Server** window: watch the connected clients and the log, **Broadcast to all**, **Send to selected**,
   **Disconnect selected**, read the students' messages. **Stop Server** closes every connection; the server can be
   started again and the clients can reconnect.

Required configuration: IP address `127.0.0.1` (loopback) on the same PC, TCP port `5050` (any free port 1-65535).
If the clients run on other computers, allow the server program through the Windows firewall for that port.

## Multithreading and asynchronous programming (main application -> *Background Tasks* page)
- **Import students from CSV** (`Database/sample_students_import.csv`, 40 students): runs with `Task.Run`, reports real progress with
  `IProgress<T>/Progress<T>` (progress bar, percentage, state label: Ready / Processing / Completed / Cancelled / Failed),
  supports **cancellation** (`CancellationTokenSource`, `ThrowIfCancellationRequested`), restores the controls in `finally`.
- **Export students to CSV**: streaming `async` file writing, cancellable, a cancelled/failed export deletes the partial file.
- **Generate all reports**: creates PDF + Excel files; the per-student reports run in parallel (`Parallel.ForEachAsync`, 3 at a time)
  with `Interlocked` counters and a `lock`-protected statistics object (race condition prevention).
- **Live statistics monitor**: an explicit worker `Thread` that reads the database every 3 seconds and updates the window with
  `BeginInvoke` (`UiThread.Post`), stopped with a cancellation token.
- Thread-safe GUI updates: `Helpers/UiThread.cs` (`InvokeRequired`, `BeginInvoke`, `Invoke`); cross-thread checks are never disabled.
- The whole application uses `async/await` for database access, so the window never freezes.

## Network application features
- TCP client/server with `TcpListener`, `AcceptTcpClientAsync`, `TcpClient`, `ConnectAsync`, `NetworkStream`, `ReadAsync`, `WriteAsync`.
- Messages are JSON encoded as UTF-8 with a 4-byte length prefix (message framing over the TCP byte stream).
- Student requests / administration notifications: login, courses, timetable, **enrollment requests** (processed by the normal
  enrollment business rules and the SQL Server database), messages to the administration, private messages, **broadcast announcements**,
  echo test, server notifications.
- Multi-client server: one receive `Task` per client, connected-client list protected by a `lock`, per-client write lock so messages are never interleaved.
- Continuous communication on one connection, remote disconnection detection, graceful stop / disconnect, reconnect, input validation,
  `SocketException` / `IOException` handling (server not running, wrong address or port, port in use, connection lost, server shutdown).

See `docs/CS312_Requirements_Map.md` (ADO.NET), `docs/CS312_Multithreading_Network_Map.md` (this module) and the test checklists
`docs/TESTING.md` and `docs/TESTING_NETWORK.md`.

## Solution structure
`src/` - `Core`, `Infrastructure`, `Services`, `Network`, `WinForms`, `Server`, `Client`; `Database/` - SQL scripts and the sample CSV; `docs/` - documentation.
Logs of the main application are written to `logs/` (no passwords or national IDs are logged). PDF export uses QuestPDF (Community license).
