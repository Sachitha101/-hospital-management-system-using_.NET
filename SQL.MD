-- Replace placeholders: <YYYY-MM-DD>, <patientId>, <entryId>, <doctorId>, <filter>
-- 1) Appointments today
SELECT *
FROM Appointments
WHERE CAST(StartsAt AS DATE) = CAST(GETDATE() AS DATE)
ORDER BY StartsAt;

-- 2) Patients search (contains name or condition)
-- Replace @filter with the search fragment, e.g. '%Smith%'
DECLARE @filter NVARCHAR(400) = '%<filter>%';
SELECT *
FROM Patients
WHERE Name LIKE @filter OR Condition LIKE @filter
ORDER BY Name;

-- 3) Pending diet reviews
SELECT *
FROM DietEntries
WHERE SubmittedToDoctor = 1
ORDER BY Date DESC;

-- 4) Diet queue with optional doctor filter and date range
DECLARE @from DATE = '<YYYY-MM-DD>';
DECLARE @to   DATE = '<YYYY-MM-DD>';
DECLARE @doctorId INT = NULL; -- set to an integer to filter by doctor

SELECT *
FROM DietEntries d
WHERE d.SubmittedToDoctor = 1
  AND d.Date BETWEEN @from AND @to
  AND (@doctorId IS NULL OR d.AssignedDoctorId IS NULL OR d.AssignedDoctorId = @doctorId)
ORDER BY d.Date DESC;

-- 5) Diet entry items for a specific entry
DECLARE @entryId INT = <entryId>;
SELECT *
FROM DietEntryItems
WHERE DietEntryId = @entryId
ORDER BY Id;

-- 6) Diet entry for specific patient & date (today)
DECLARE @patientId INT = <patientId>;
DECLARE @day DATE = '<YYYY-MM-DD>';
SELECT TOP (1) *
FROM DietEntries
WHERE PatientId = @patientId AND Date = @day AND SubmittedToDoctor = 1;

-- 7) Diet review logs for patient & day (newest first)
DECLARE @pid INT = <patientId>;
DECLARE @d DATE = '<YYYY-MM-DD>';
SELECT *
FROM DietReviewLogs
WHERE PatientId = @pid AND Date = @d
ORDER BY CreatedAt DESC;

-- 8) Latest unapplied diet review note for patient/day
SELECT TOP (1) *
FROM DietReviewLogs
WHERE PatientId = @pid AND Date = @d AND Applied = 0
ORDER BY CreatedAt DESC;

-- 9) Doctors list (join Users)
SELECT d.Id, u.Id AS UserId, u.Username, u.FullName
FROM Doctors d
JOIN Users u ON d.UserId = u.Id
ORDER BY u.Username;

-- 10) Snapshot counts (appointments today, pending diet reviews, meal plans today)
SELECT
  (SELECT COUNT(*) FROM Appointments WHERE CAST(StartsAt AS DATE) = CAST(GETDATE() AS DATE)) AS AppointmentsToday,
  (SELECT COUNT(*) FROM DietEntries WHERE SubmittedToDoctor = 1) AS PendingDietReviews,
  (SELECT COUNT(*) FROM MealPlans WHERE Date = CAST(GETDATE() AS DATE)) AS MealPlansToday;