-- SQL Script to add ContactEmail and PhoneNumber to CompanySettings table
-- Run this script on your database in SQL Server Management Studio

USE [SaaraMTrack] -- Replace with your actual database name if different
GO

-- Add ContactEmail column
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[CompanySettings]') AND name = 'ContactEmail')
BEGIN
    ALTER TABLE [dbo].[CompanySettings] ADD [ContactEmail] NVARCHAR(100) NULL;
    PRINT 'ContactEmail column added successfully.';
END
GO

-- Add PhoneNumber column
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[CompanySettings]') AND name = 'PhoneNumber')
BEGIN
    ALTER TABLE [dbo].[CompanySettings] ADD [PhoneNumber] NVARCHAR(20) NULL;
    PRINT 'PhoneNumber column added successfully.';
END
GO

-- Seed an initial record if the table is completely empty
IF NOT EXISTS (SELECT 1 FROM [dbo].[CompanySettings])
BEGIN
    INSERT INTO [dbo].[CompanySettings] (CompanyName, GSTIN, State, UpdatedAt) 
    VALUES ('Saara Software', '-', 'Not Set', GETDATE());
    PRINT 'Default CompanySettings record seeded.';
END
GO