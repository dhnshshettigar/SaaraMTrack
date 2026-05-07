using SaaraMTrack.DAL;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace SaaraMTrack.Helpers
{
    public static class LeadDeliveryHelper
    {
        public static string GetOrCreateSerial(int leadId, int productId)
        {
            using (SqlConnection con = DbHelper.GetConnectionString())
            {
                con.Open();
                using (SqlTransaction tran = con.BeginTransaction())
                {
                    string selectQuery = @"SELECT SerialNumber FROM LeadDelivery WHERE LeadId=@LeadId AND ProductId=@ProductId";
                    SqlCommand selectCmd = new SqlCommand(selectQuery, con, tran);
                    selectCmd.Parameters.AddWithValue("@LeadId", leadId);
                    selectCmd.Parameters.AddWithValue("@ProductId", productId);
                    object result = selectCmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        tran.Commit();
                        return result.ToString();
                    }

                    string serial = Guid.NewGuid().ToString("N");
                    string insertQuery = @"
                        INSERT INTO LeadDelivery (LeadId, ProductId, SerialNumber, GeneratedOn)
                        VALUES (@LeadId, @ProductId, @SerialNumber, GETDATE())";
                    SqlCommand insertCmd = new SqlCommand(insertQuery, con, tran);
                    insertCmd.Parameters.AddWithValue("@LeadId", leadId);
                    insertCmd.Parameters.AddWithValue("@ProductId", productId);
                    insertCmd.Parameters.AddWithValue("@SerialNumber", serial);
                    insertCmd.ExecuteNonQuery();

                    tran.Commit();
                    return serial;
                }
            }
        }
    }

    public static class OllamaAiHelper
    {
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
        private static readonly object CacheLock = new object();
        private static readonly Dictionary<string, CacheEntry> PromptCache = new Dictionary<string, CacheEntry>();

        public static string Suggest(string prompt)
        {
            if (string.IsNullOrWhiteSpace(prompt))
            {
                return "Prompt is empty.";
            }

            string cacheKey = "ollama:suggest:" + ComputeSha256(prompt.Trim());

            int cacheMinutes;
            if (!int.TryParse(ConfigurationManager.AppSettings["OllamaCacheMinutes"], out cacheMinutes))
            {
                cacheMinutes = 1440; // 24h
            }

            string cachedText;
            if (TryGetCached(cacheKey, out cachedText))
            {
                return cachedText;
            }

            var baseUrl = ConfigurationManager.AppSettings["OllamaBaseUrl"] ?? "http://localhost:11434";
            var model = ConfigurationManager.AppSettings["OllamaModel"] ?? "phi3:mini";

            int timeoutSeconds;
            if (!int.TryParse(ConfigurationManager.AppSettings["OllamaTimeoutSeconds"], out timeoutSeconds))
            {
                timeoutSeconds = 60;
            }

            var body = Json.Serialize(new
            {
                model = model,
                prompt = prompt,
                stream = false
            });

            try
            {
                var request = (HttpWebRequest)WebRequest.Create(baseUrl.TrimEnd('/') + "/api/generate");
                request.Method = "POST";
                request.ContentType = "application/json";
                request.Timeout = timeoutSeconds * 1000;

                byte[] bytes = Encoding.UTF8.GetBytes(body);
                using (var requestStream = request.GetRequestStream())
                {
                    requestStream.Write(bytes, 0, bytes.Length);
                }

                using (var response = (HttpWebResponse)request.GetResponse())
                using (var responseStream = response.GetResponseStream())
                using (var reader = new StreamReader(responseStream))
                {
                    string content = reader.ReadToEnd();
                    var data = Json.Deserialize<Dictionary<string, object>>(content);

                    string text;
                    if (data != null && data.ContainsKey("response") && data["response"] != null)
                    {
                        text = data["response"].ToString().Trim();
                    }
                    else
                    {
                        text = "AI service returned an empty response.";
                    }

                    SetCached(cacheKey, text, DateTime.UtcNow.AddMinutes(cacheMinutes));
                    return text;
                }
            }
            catch (WebException ex)
            {
                if (ex.Response != null)
                {
                    using (var stream = ex.Response.GetResponseStream())
                    using (var reader = new StreamReader(stream))
                    {
                        return "AI service error: " + reader.ReadToEnd();
                    }
                }

                return "AI service unavailable: " + ex.Message;
            }
            catch (Exception ex)
            {
                return "AI service unavailable: " + ex.Message;
            }
        }

        private static bool TryGetCached(string key, out string value)
        {
            lock (CacheLock)
            {
                CacheEntry entry;
                if (PromptCache.TryGetValue(key, out entry))
                {
                    if (entry.ExpiresAtUtc > DateTime.UtcNow)
                    {
                        value = entry.Value;
                        return true;
                    }

                    PromptCache.Remove(key);
                }
            }

            value = null;
            return false;
        }

        private static void SetCached(string key, string value, DateTime expiresAtUtc)
        {
            lock (CacheLock)
            {
                PromptCache[key] = new CacheEntry
                {
                    Value = value,
                    ExpiresAtUtc = expiresAtUtc
                };
            }
        }

        private static string ComputeSha256(string input)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = Encoding.UTF8.GetBytes(input ?? "");
                var hash = sha.ComputeHash(bytes);
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                {
                    sb.Append(hash[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }

        private class CacheEntry
        {
            public string Value { get; set; }
            public DateTime ExpiresAtUtc { get; set; }
        }
    }
}
