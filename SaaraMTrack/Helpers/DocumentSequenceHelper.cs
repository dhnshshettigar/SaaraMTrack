using SaaraMTrack.DAL;
using System;
using System.Data.SqlClient;

namespace SaaraMTrack.Helpers
{
    public static class DocumentSequenceHelper
    {
        public static string GetNextDocumentNumber(string documentType, DateTime transactionDate)
        {
            if (string.IsNullOrWhiteSpace(documentType))
            {
                documentType = "RECEIPT_VOUCHER";
            }

            string fiscalYear = GetFiscalYear(transactionDate);
            string prefix = documentType == "TAX_INVOICE" ? "INV" : "RV";

            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                con.Open();
                using (SqlTransaction tran = con.BeginTransaction())
                {
                    string selectQuery = @"
                        SELECT NextNumber
                        FROM DocumentSequences WITH (UPDLOCK, HOLDLOCK)
                        WHERE DocumentType = @DocumentType AND FiscalYear = @FiscalYear";

                    SqlCommand selectCmd = new SqlCommand(selectQuery, con, tran);
                    selectCmd.Parameters.Add("@DocumentType", System.Data.SqlDbType.NVarChar, 20).Value = documentType;
                    selectCmd.Parameters.Add("@FiscalYear", System.Data.SqlDbType.NVarChar, 10).Value = fiscalYear;

                    object result = selectCmd.ExecuteScalar();
                    int nextNumber;

                    if (result == null || result == DBNull.Value)
                    {
                        nextNumber = 1;
                        string insertQuery = @"
                            INSERT INTO DocumentSequences (DocumentType, FiscalYear, NextNumber)
                            VALUES (@DocumentType, @FiscalYear, @NextNumber)";
                        SqlCommand insertCmd = new SqlCommand(insertQuery, con, tran);
                        insertCmd.Parameters.Add("@DocumentType", System.Data.SqlDbType.NVarChar, 20).Value = documentType;
                        insertCmd.Parameters.Add("@FiscalYear", System.Data.SqlDbType.NVarChar, 10).Value = fiscalYear;
                        insertCmd.Parameters.Add("@NextNumber", System.Data.SqlDbType.Int).Value = nextNumber + 1;
                        insertCmd.ExecuteNonQuery();
                    }
                    else
                    {
                        nextNumber = Convert.ToInt32(result);
                        string updateQuery = @"
                            UPDATE DocumentSequences
                            SET NextNumber = @NextNumber
                            WHERE DocumentType = @DocumentType AND FiscalYear = @FiscalYear";
                        SqlCommand updateCmd = new SqlCommand(updateQuery, con, tran);
                        updateCmd.Parameters.Add("@NextNumber", System.Data.SqlDbType.Int).Value = nextNumber + 1;
                        updateCmd.Parameters.Add("@DocumentType", System.Data.SqlDbType.NVarChar, 20).Value = documentType;
                        updateCmd.Parameters.Add("@FiscalYear", System.Data.SqlDbType.NVarChar, 10).Value = fiscalYear;
                        updateCmd.ExecuteNonQuery();
                    }

                    tran.Commit();
                    return $"{fiscalYear}/{prefix}/{nextNumber:D3}";
                }
            }
        }

        private static string GetFiscalYear(DateTime date)
        {
            int year = date.Year;
            if (date.Month < 4)
            {
                int prev = year - 1;
                return $"{prev}-{year % 100:D2}";
            }

            int next = year + 1;
            return $"{year}-{next % 100:D2}";
        }
    }
}
