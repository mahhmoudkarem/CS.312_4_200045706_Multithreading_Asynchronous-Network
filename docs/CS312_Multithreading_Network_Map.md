# Multithreading, asynchronous programming and network requirements -> where they are implemented

## Part I - Multithreading and asynchronous programming
| # | Requirement | Implementation |
|---|---|---|
| 1 | Multithreading / background operations | `WinForms/Forms/BackgroundTasksForm.cs`: import CSV, export CSV, generate all reports (`Task.Run`), live monitor (explicit `Thread`, `MonitorLoop`) |
| 2 | async / await | whole data layer (`Infrastructure/Data/SqlDb.cs`), all forms, `AsyncTcpServer`, `AsyncTcpClientConnection` |
| 3 | Responsive GUI | work runs on worker threads; no `Thread.Sleep` / `.Wait()` / `.Result` on the UI thread (the monitor thread blocks only on its own worker thread) |
| 4 | Thread-safe GUI updates | `WinForms/Helpers/UiThread.cs` (`InvokeRequired`, `BeginInvoke`, `Invoke`), `Progress<T>` in `Controls/OperationPanel.cs`; used by `OperationPanel.AddLog`, the monitor, `ServerForm`, `ClientForm` |
| 5 | Progress reporting | `OperationPanel` (ProgressBar, percentage, state Ready / Processing / Completed / Cancelled / Failed), `IProgress<OperationProgress>` reports one value per processed row / report |
| 6 | Cancellation | `OperationPanel.RequestCancel` -> `CancellationTokenSource`; `ct.ThrowIfCancellationRequested()` in `ImportStudentsAsync`, `ExportStudentsAsync`, `GenerateReportsAsync`; `OperationCanceledException` handled separately; operations can be restarted |
| 7 | Synchronization | `ImportStats`, `ReportRunStats` (`lock`), `Interlocked` counters in `GenerateReportsAsync`, connected clients (`AsyncTcpServer._clientsLock`), per-client write lock (`SemaphoreSlim`) |
| 8 | Exceptions in background work | `OperationPanel.RunAsync` (`try / catch / finally`, cancellation separate from failures, GUI restored in `finally`), `MonitorLoop`, cleanup of partial files in `ExportStudentsAsync` |

## Part II - Network application
| # | Requirement | Implementation |
|---|---|---|
| 9 | Client/Server architecture | projects `StudentManagementSystem.Server` and `StudentManagementSystem.Client` + `StudentManagementSystem.Network` |
| 10 | TCP/IP | address + port fields in `ClientForm`, port in `ServerForm`, loopback 127.0.0.1 |
| 11 | TCP server | `Network/Server/AsyncTcpServer.cs` (`TcpListener.Start`, `AcceptTcpClientAsync`, `Stop`) |
| 12 | TCP client | `Network/Client/AsyncTcpClientConnection.cs` (`TcpClient`, `ConnectAsync`, `GetStream`, disconnect, reconnect) |
| 13 | NetworkStream / data | `Network/Protocol/MessageFramer.cs` (`ReadAsync`, `WriteAsync`, `Encoding.UTF8`), project data: enrollments, courses, timetable, requests |
| 14 | Bidirectional | requests and replies (`NetMessage`, `MessageTypes`), server push (announcement, private message, notification) |
| 15 | Continuous communication | receive loops (`ReceiveLoopAsync` on both sides), length-prefix framing, one connection for many messages, disconnection detection |
| 16 | Asynchronous networking | every network call is `async`; GUIs stay responsive |
| 17 | Multi-client server | one `Task` per client in `AsyncTcpServer.AcceptLoopAsync` / `ReceiveLoopAsync`; a disconnected client does not affect the others |
| 18 | Synchronization of clients | `lock (_clientsLock)` for add / remove / snapshot, `WriteLock` per client (no interleaved writes) |
| 19 | Echo / response / broadcast | `Echo`, `EnrollResult`, `Notification`, `Announcement` (`BroadcastAsync`), `AdminMessage` |
| 20 | GUIs | `Server/ServerForm.cs`, `Client/ClientForm.cs` |
| 21 | Thread-safe network GUI updates | all event handlers use `UiThread.Post(this, ...)` |
| 22 | Status and logging | log lists in both windows (started, connected, disconnected, sent, received, errors) |
| 23 | Cancellation / shutdown | `AsyncTcpServer.StopAsync` (cancel, notify clients, close, wait), `AsyncTcpClientConnection.DisconnectAsync`, `FormClosing` handlers, cancel of a pending connection |
| 24 | Input validation | `Network/NetworkValidator.cs`, `ClientForm` / `ServerForm` checks (empty address / port / message, not connected, already running / connected), buttons enabled by state (`UpdateUiState`) |
| 25 | Network exception handling | `SocketException`, `IOException`, `OperationCanceledException`, `TimeoutException` handled in `ClientForm.ConnectAsync`, `ServerForm.StartServer` (port in use), both receive loops |
