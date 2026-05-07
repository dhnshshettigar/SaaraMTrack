-- SQL Script to add My Profile columns to Users table
-- Run this script on your database in SQL Server Management Studio

USE [SaaraMTrack] -- Replace with your actual database name if different
GO

-- Add Email column
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Users]') AND name = 'Email')
BEGIN
    ALTER TABLE [dbo].[Users] ADD [Email] NVARCHAR(100) NULL;
    PRINT 'Email column added successfully.';
END
GO

-- Add Phone column
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Users]') AND name = 'Phone')
BEGIN
    ALTER TABLE [dbo].[Users] ADD [Phone] NVARCHAR(20) NULL;
    PRINT 'Phone column added successfully.';
END
GO

-- Add ProfilePicture column
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Users]') AND name = 'ProfilePicture')
BEGIN
    ALTER TABLE [dbo].[Users] ADD [ProfilePicture] NVARCHAR(255) NULL;
    PRINT 'ProfilePicture column added successfully.';
END
GO

-- Add LastLogin column
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Users]') AND name = 'LastLogin')
BEGIN
    ALTER TABLE [dbo].[Users] ADD [LastLogin] DATETIME NULL;
    PRINT 'LastLogin column added successfully.';
END
GO
