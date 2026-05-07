-- Add PaymentReferenceNumber column to Transactions table
-- This field stores payment reference based on payment mode:
-- - Cheque Number (for Cheque payments)
-- - UPI Transaction ID (for UPI payments)
-- - Bank Reference Number (for Bank Transfer payments)

USE [SaaraMTrack]
GO

-- Add new column
ALTER TABLE Transactions
ADD PaymentReferenceNumber NVARCHAR(100) NULL;
GO

-- Add index for faster searching
CREATE NONCLUSTERED INDEX IX_Transactions_PaymentReferenceNumber
ON Transactions(PaymentReferenceNumber)
WHERE PaymentReferenceNumber IS NOT NULL;
GO

PRINT 'PaymentReferenceNumber column added successfully to Transactions table';
GO
