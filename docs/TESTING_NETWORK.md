# Manual test checklist - multithreading and network (mark PASS / FAIL on your machine)

## A. Multithreading (main application -> Background Tasks)
| # | Test | Expected | Result |
|---|---|---|---|
| A1 | Import `Database/sample_students_import.csv` | progress bar moves, log shows every student, 40 students registered, state Completed; window can be moved meanwhile | |
| A2 | Start the import again with the same file | all rows fail (National ID already exists), state Completed with "0 imported, 40 failed" | |
| A3 | Start an import and press Cancel | state Cancelled, button Start enabled again, already imported students are kept | |
| A4 | Export students to CSV | file created, 100% progress, opens in Excel | |
| A5 | Export and press Cancel (use a large database) | no partial file is left | |
| A6 | Generate all reports into a folder | `Reports_<date>` folder with 9 PDF + 9 XLSX + one PDF per student, window stays responsive | |
| A7 | Press Cancel during report generation | state Cancelled, GUI restored | |
| A8 | Import with a wrong file (no header) | state Failed with a clear message, no crash | |
| A9 | Live monitor: Start, add a student in another window | numbers change within 3 seconds; Stop ends the thread | |
| A10 | Navigate to another page while a task runs / close the app | no crash, no cross-thread error | |

## B. Network (server + two clients)
| # | Test | Expected | Result |
|---|---|---|---|
| B1 | Start the server on port 5050 | status "Listening on port 5050", log shows "Server started" | |
| B2 | Start the server twice / a second server on the same port | message "already running" / "port in use", no crash | |
| B3 | Client 1 connects to 127.0.0.1:5050 | status Connected, server list shows client #1, log "Client #1 connected" | |
| B4 | Client 2 connects | both clients listed | |
| B5 | Client 1 logs in (202600001 / Student@123), Client 2 logs in (202600003 / Student@123) | each sees its own data | |
| B6 | Client 1: Available courses -> select a course -> Send enrollment request | success message + notification, course moves to My enrollments; server log shows the request; business rules still apply (wrong year / duplicate are rejected) | |
| B7 | Client 1: send a message to the administration | appears in the server's "Messages from students" list, client gets an acknowledgement | |
| B8 | Server: Broadcast to all | both clients show the announcement | |
| B9 | Server: select client 2, Send to selected | only client 2 receives it | |
| B10 | Client 1: Echo test | reply "Echo: ..." | |
| B11 | Client 1: Disconnect | client 2 keeps working, server list shows only client 2 | |
| B12 | Server: Disconnect selected | that client shows "Disconnected" | |
| B13 | Stop the server while clients are connected | clients show "server is shutting down" and become Disconnected, no crash | |
| B14 | Start the server again, reconnect the clients | works again | |
| B15 | Client: empty address / port 99999 / port abc | validation message | |
| B16 | Client: connect while the server is not running | clear message "connection refused", GUI usable again | |
| B17 | Client: wrong IP address (e.g. 10.255.255.1) | after ~5 seconds "did not answer in time"; the Cancel button cancels the attempt | |
| B18 | Kill the client process | the server removes the client and keeps running | |
| B19 | Close the server window while running | server stops cleanly, then the window closes | |
| B20 | Five wrong password attempts | the server disconnects the client | |
