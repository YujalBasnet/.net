# Gradebook for Windows | Open your SQLite file

1. Extract the ZIP into a new local folder. Keep your existing project and database. Close any running Coursework windows.
2. Double-click **Start-Gradebook.cmd**. The first build needs .NET 10, the MAUI Windows workload and NuGet access. The launcher builds into bin/SQLite to avoid the previous bin/Debug lock. It does not stop other programs.
3. On **Connect to your gradebook**, choose the path displayed in DB Browser's title bar. Your screenshot showed the first file below. The uploaded project previously used the second. If both appear, pick the file with your records. Use Browse to select another local file.
   
   - `%LOCALAPPDATA%\User Name\com.companyname.coursework\Data\grades.db`
   - `%LOCALAPPDATA%\grades.db`

4. Sign in with your existing teacher account. If you expect a saved account but see **Create teacher account**, close the app and check the other file before registering. Only choose **Create new gradebook** for an intentionally empty database.
5. After sign-in, select **Database**. The displayed path comes from SQLite. **Open in DB Browser** requests read-only mode from DB Browser for SQLite in its standard installation folder. If your version does not support this, use **Show in folder** or open the displayed path manually with Ctrl+Shift+O in DB Browser. Close the viewer separately after use.
6. To verify the connection, save a fictional student with student number TEST-21 in a test gradebook. In DB Browser refresh **Browse Data > Student**. Restart the application, select the same file and check the row again. Optional read-only queries are in Check-Gradebook.sql.

The selection screen appears on each start. It remembers the last successful location. Opening an existing file uses read/write mode without creating a missing file. The app checks schema version 1, the four tables and required columns before showing login. No files are merged or migrated. A startup failure before the selection screen is a separate Windows runtime issue. Use the terminal output and Windows Application event log for diagnosis.

## Original project setup and development commands


Windows desktop, .NET 10 MAUI Blazor Hybrid. Use Windows 10 19041+ or 11 with WebView2, the .NET 10 SDK, MAUI workload and Windows build tools. Verified environment: x64 SDK 10.0.404, MAUI 10.0.110. The existing project targets Windows only. No Android SDK, server or network login required.

From the repository root in PowerShell:

```powershell
dotnet restore Coursework/Coursework.csproj
dotnet restore Tests/Tests.csproj
dotnet build Coursework/Coursework.csproj -f net10.0-windows10.0.19041.0 --no-restore
dotnet test Tests/Tests.csproj --no-restore
dotnet run --project Coursework/Coursework.csproj -f net10.0-windows10.0.19041.0
dotnet list Coursework/Coursework.csproj package --vulnerable --include-transitive --no-restore
```

The [tests](Tests/GradebookTests.cs) use temporary SQLite files and need no MAUI workload. SkiaSharp native assets here target Windows; other test hosts may require additional native packages.

## First use and privacy

Create one teacher (3–50 letters, digits, dots, underscores or hyphens; password 12–256 characters). Store the one-time recovery code offline before acknowledging it. Sign in. Lock or sign out before leaving. Change password in Account, then sign in again. Forgot password requires username and the current recovery code. Save the replacement immediately; the old password and code stop working. Five failures block verification for one minute, including after restart. Losing both password and recovery code leaves no in-app recovery.

The selected SQLite file holds the data. Schema v1 creates Teacher, Student, Subject and Assessment. Photos are database blobs, not linked files. Back up only with the app closed; protect backups like the original. Passwords and recovery codes are hashed; the SQLite file itself is **not encrypted**. Use a protected Windows account and disk encryption. This is a local single-teacher app, not designed for concurrent sessions. Photos: JPEG/PNG, 2 MiB, 16 megapixels. Enter decimal marks and percentages using a dot. Removing a subject deletes its assessment definitions. No enrolment, mark history, analytics or PDF features in this milestone.

## Dependencies

- [MAUI Blazor](https://learn.microsoft.com/aspnet/core/blazor/hybrid/tutorials/maui) Controls and WebView follow the installed MauiVersion. Logging.Debug 10.0.0 and Validation 10.0.16 are existing dependencies; the latter includes the [security fix](https://github.com/advisories/GHSA-rqwp-67g9-2w53).
- [Microsoft.Data.Sqlite](https://learn.microsoft.com/dotnet/standard/data/sqlite/) 10.0.16 for embedded transactions and [Dapper](https://github.com/DapperLib/Dapper) 2.1.66 for parameter binding and row mapping.
- [Microsoft.Extensions.Identity.Core](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.identity.passwordhasher-1) 10.0.16 for salted password and recovery hashes. [SkiaSharp](https://learn.microsoft.com/dotnet/api/skiasharp.skcodec) 3.119.4 for content decoding.
- [xUnit](https://xunit.net/) 2.9.3, xunit.runner.visualstudio 3.1.5 and Microsoft.NET.Test.Sdk 17.14.1 for VSTest discovery and execution.

See [verification and demonstration](docs/Milestone1-Verification.md).
