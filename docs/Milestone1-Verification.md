> Historical results from the uploaded version. The new Windows build and ConnectionTests require a fresh Windows run.

# Milestone 1 verification — 29 December 2026

Windows 10 x64, SDK 10.0.404, MAUI 10.0.110. Commands in [README](../README.md).

- Both restores succeeded. Final NuGet audit of the application including transitive dependencies reported no vulnerable packages from nuget.org.
- Windows Debug build passed, zero warnings/errors. VS Code MAUI debug launch reported failure. A subsequent dotnet run rebuild reported PRI210 (resource file move failed while an app window existed). The earlier window was unresponsive on recheck. Rebuilt with the README build command plus `-p:BaseOutputPath=bin/verify/`: zero warnings/errors. Launched that executable directly and observed a responding Coursework window. This does not verify interactive workflows. Close running copies before rebuilding normally.
- VSTest: 5 passed, 0 failed, 0 skipped (16 s). Real production services, temporary databases. Covered singleton setup, login failures, lock/logout guards, password change, recovery rotation and reuse denial, persistent throttle, student update and photo round-trip, duplicate and inactive numbers, reactivation, subject and component CRUD, case/space collisions, invalid marks and precision, 60+41 rejection, 60+40 and 33.33+33.33+33.34 finalisation, rollback, draft transitions, cascade and reopen.

## Manual demonstration and screenshot checklist (pending)

Use an isolated Windows test profile. Never capture credentials, recovery codes, real student records, personal photos or file paths.

- [ ] Create a teacher, save and acknowledge the code offline. Sign in. Capture the empty directory.
- [ ] Add S-001 Asha Rai, Computing, semester 1, class A. Cancel a photo selection, try an invalid file and a file over 2 MiB, then preview a fictional portrait. Save, edit, replace/remove and reopen. Capture the fictional directory.
- [ ] Add eight more fictional students. Verify filters and both paging directions. Deactivate S-001, check Active vs All, reject a duplicate and reactivate.
- [ ] Add CS6004 Application Development. Add Coursework, 100 marks, 60%. Capture draft with 40% remaining. Try Practical exam, 50 marks, 41%; correct to 40%. Finalise and capture 100%.
- [ ] Restart, sign in and verify persistence. Edit to draft and finalise again. Cancel then confirm deletion on a disposable subject with components.
- [ ] Check keyboard focus, narrow window, lock, Back, unlock, sign out, password change and recovery. Verify old credentials fail and new code acknowledgement precedes fresh login. Capture only empty signed-out screens.
