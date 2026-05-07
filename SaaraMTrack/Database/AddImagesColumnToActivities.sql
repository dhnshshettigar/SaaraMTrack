-- SQL Script to add Images column to Activities table
-- Run this script on your database to enable image upload functionality

USE [YourDatabaseName]
GO

-- Add Images column to Activities table if it doesn't exist
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Activities]') AND name = 'Images')
BEGIN
    ALTER TABLE [dbo].[Activities]
    ADD [Images] NVARCHAR(MAX) NULL;
    
    PRINT 'Images column added successfully to Activities table.';
END
ELSE
BEGIN
    PRINT 'Images column already exists in Activities table.';
END
GO
