-- DB Browser > Execute SQL. These statements only read the selected file.
PRAGMA database_list;
PRAGMA user_version;
SELECT 'Student' AS table_name, COUNT(*) AS records FROM Student
UNION ALL SELECT 'Subject', COUNT(*) FROM Subject
UNION ALL SELECT 'Assessment', COUNT(*) FROM Assessment
UNION ALL SELECT 'Teacher', COUNT(*) FROM Teacher;
SELECT StudentNo, Programme, Semester, ClassName FROM Student WHERE StudentNo='TEST-21';
