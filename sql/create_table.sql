
IF OBJECT_ID('dbo.TennisAnalysis','U') IS NULL
BEGIN
CREATE TABLE dbo.TennisAnalysis (
    Id INT IDENTITY PRIMARY KEY,
    JobId NVARCHAR(64) NOT NULL,
    Second INT NOT NULL,
    TotalShots INT NOT NULL,
    Forehand INT NOT NULL,
    Backhand INT NOT NULL,
    BallX FLOAT NULL,
    BallY FLOAT NULL,
    BallSpeed FLOAT NULL,
    RacketHand NVARCHAR(16) NULL,
    ModelFps FLOAT NULL,
    CreatedAt DATE NULL,
    Name NVARCHAR(150) NULL,
    DOB DATE NULL,
    Age INT NULL
);
CREATE INDEX IX_TennisAnalysis_JobId_Second ON dbo.TennisAnalysis(JobId, Second);
END
