using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Linq;
using WindowsFormsApp1.Models;

namespace WindowsFormsApp1.Services
{
    public class DashboardRepository
    {
        private List<TaxpayerProfile> sharedTaxpayers;
        public event EventHandler TaxpayersChanged;

        private const string ConnectionString =
            "Server=localhost;Database=vaultify;User ID=root;Password=password;";

        private static readonly string[] DefaultGeneralFundCategories = new[]
        {
            "TAGPUAN SA SUBIC AY' REGISTRATION FEE",
            "LCR",
            "MAYORS CLEARANCE",
            "SECRETARIES FEE",
            "MARKET STALL FEE",
            "BUSINESS TAX",
            "BUSINESS PENALTY",
            "SANITATION FEE",
            "BUILDING PERMIT",
            "BUSINESS PLATE/ STICKER",
            "MAYORS PERMIT",
            "ZONING",
            "LOT RENTAL",
            "MAYORS WORKING PERMIT",
            "TRAFFIC VIOLATION",
            "TRICYCLE",
            "FISHING",
            "MED FEE",
            "PHIL. HEALTH INSURANCE CORP.",
            "PCSO",
            "PEDDLER",
            "GARBAGE FEE",
            "SOCIAL HYGIENE"
        };

        public List<string> GetGeneralFundCategories()
        {
            List<string> categories = new List<string>();
            try
            {
                using (MySqlConnection connection = new MySqlConnection(ConnectionString))
                {
                    connection.Open();
                    EnsureGeneralFundCategoriesTable(connection);

                    string query = @"
                        SELECT name
                        FROM general_fund_categories
                        WHERE is_active = 1
                        ORDER BY display_order ASC, category_id ASC;";

                    using (MySqlCommand cmd = new MySqlCommand(query, connection))
                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string name = reader["name"] != DBNull.Value ? reader["name"].ToString() : "";
                            if (!string.IsNullOrWhiteSpace(name))
                            {
                                categories.Add(name);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("GetGeneralFundCategories fallback: " + ex.Message);
            }

            if (categories.Count == 0)
            {
                categories.AddRange(DefaultGeneralFundCategories);
            }

            return categories;
        }

        private void EnsureGeneralFundCategoriesTable(MySqlConnection connection)
        {
            string createTable = @"
                CREATE TABLE IF NOT EXISTS general_fund_categories (
                    category_id INT AUTO_INCREMENT PRIMARY KEY,
                    name VARCHAR(150) NOT NULL UNIQUE,
                    display_order INT NOT NULL DEFAULT 0,
                    is_active TINYINT(1) NOT NULL DEFAULT 1,
                    created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
                );";

            using (MySqlCommand cmd = new MySqlCommand(createTable, connection))
            {
                cmd.ExecuteNonQuery();
            }

            using (MySqlCommand countCmd = new MySqlCommand("SELECT COUNT(*) FROM general_fund_categories;", connection))
            {
                long count = Convert.ToInt64(countCmd.ExecuteScalar());
                if (count == 0)
                {
                    for (int i = 0; i < DefaultGeneralFundCategories.Length; i++)
                    {
                        using (MySqlCommand insCmd = new MySqlCommand(
                            "INSERT IGNORE INTO general_fund_categories (name, display_order) VALUES (@name, @ord);",
                            connection))
                        {
                            insCmd.Parameters.AddWithValue("@name", DefaultGeneralFundCategories[i]);
                            insCmd.Parameters.AddWithValue("@ord", i + 1);
                            insCmd.ExecuteNonQuery();
                        }
                    }
                }
            }
        }

        private void EnsurePaymentsFeeCategoryColumn(MySqlConnection connection)
        {
            string checkQuery = @"
                SELECT COUNT(*)
                FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_SCHEMA = DATABASE()
                  AND TABLE_NAME = 'payments'
                  AND COLUMN_NAME = 'fee_category';";

            using (MySqlCommand checkCmd = new MySqlCommand(checkQuery, connection))
            {
                long exists = Convert.ToInt64(checkCmd.ExecuteScalar());
                if (exists == 0)
                {
                    using (MySqlCommand alterCmd = new MySqlCommand(
                        "ALTER TABLE payments ADD COLUMN fee_category VARCHAR(150) NULL AFTER bracket_id;",
                        connection))
                    {
                        alterCmd.ExecuteNonQuery();
                    }
                }
            }
        }

        public EmployeeSession GetEmployeeSession(int employeeId, bool isBiometricSession)
        {
            EmployeeSession session = new EmployeeSession
            {
                EmployeeId = employeeId,
                FullName = "Staff Officer",
                OfficialTitle = "",
                Username = "staff",
                Role = "COLLECTOR",
                IsBiometricSession = isBiometricSession,
                VerifiedAt = DateTime.Now,
                CounterLabel = "Counter 02"
            };

            try
            {
                using (MySqlConnection connection = new MySqlConnection(ConnectionString))
                {
                    connection.Open();
                    string query = @"
                        SELECT employee_id, full_name, official_title, username, role
                        FROM employees
                        WHERE employee_id = @employeeId
                        LIMIT 1;";

                    using (MySqlCommand cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@employeeId", employeeId);
                        using (MySqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                session.FullName = reader["full_name"] != DBNull.Value
                                    ? reader["full_name"].ToString()
                                    : "Staff Officer";
                                session.OfficialTitle = reader["official_title"] != DBNull.Value
                                    ? reader["official_title"].ToString()
                                    : "";
                                session.Username = reader["username"] != DBNull.Value
                                    ? reader["username"].ToString()
                                    : "staff";
                                session.Role = reader["role"] != DBNull.Value
                                    ? reader["role"].ToString().ToUpperInvariant()
                                    : "COLLECTOR";

                                if (!string.IsNullOrWhiteSpace(session.OfficialTitle) &&
                                    session.OfficialTitle.IndexOf("Counter", StringComparison.OrdinalIgnoreCase) >= 0)
                                {
                                    session.CounterLabel = session.OfficialTitle;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("GetEmployeeSession error: " + ex.Message);
            }

            return session;
        }

        public CollectorDashboardData LoadCollectorDashboard(EmployeeSession session)
        {
            try
            {
                using (MySqlConnection connection = new MySqlConnection(ConnectionString))
                {
                    connection.Open();

                    string countQuery = @"
                        SELECT COUNT(*)
                        FROM payments p
                        WHERE p.processed_by = @empId;";

                    long paymentCount = 0;
                    using (MySqlCommand cmd = new MySqlCommand(countQuery, connection))
                    {
                        cmd.Parameters.AddWithValue("@empId", session.EmployeeId);
                        paymentCount = Convert.ToInt64(cmd.ExecuteScalar());
                    }

                    if (paymentCount > 0)
                    {
                        return LoadLiveCollectorDashboard(connection, session);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("LoadCollectorDashboard fallback to sample: " + ex.Message);
            }

            return CreateSampleCollectorData(session);
        }

        private CollectorDashboardData LoadLiveCollectorDashboard(MySqlConnection connection, EmployeeSession session)
        {
            EnsurePaymentsFeeCategoryColumn(connection);

            CollectorDashboardData data = CreateSampleCollectorData(session);
            data.UsingSampleData = false;
            data.DisplayDate = DateTime.Today;
            data.Transactions = new List<CollectorTransactionItem>();
            data.CategoryBreakdown = new List<BreakdownItem>();

            string txQuery = @"
                SELECT
                    p.receipt_number,
                    COALESCE(
                        NULLIF(TRIM(t.full_name), ''),
                        NULLIF(TRIM(CONCAT(COALESCE(t.first_name, ''), ' ', COALESCE(t.last_name, ''))), ''),
                        t.business_name,
                        NULLIF(TRIM(SUBSTRING_INDEX(COALESCE(p.remarks, ''), ' - ', 1)), ''),
                        'Walk-in Taxpayer'
                    ) AS taxpayer_name,
                    COALESCE(tb.code, '') AS bracket_code,
                    COALESCE(tb.name, 'General Collection') AS category_name,
                    p.fee_category,
                    p.remarks,
                    p.amount_paid,
                    p.payment_date
                FROM payments p
                LEFT JOIN tax_records tr ON p.tax_record_id = tr.tax_record_id
                LEFT JOIN taxpayers t ON tr.taxpayer_id = t.taxpayer_id
                LEFT JOIN tax_brackets tb ON COALESCE(p.bracket_id, tr.bracket_id) = tb.bracket_id
                WHERE p.processed_by = @empId
                ORDER BY p.payment_date DESC
                LIMIT 50;";

            decimal todaySum = 0m;
            int todayCount = 0;
            Dictionary<string, decimal> categoryTotals = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, int> categoryCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            using (MySqlCommand cmd = new MySqlCommand(txQuery, connection))
            {
                cmd.Parameters.AddWithValue("@empId", session.EmployeeId);
                using (MySqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        decimal amount = r.GetDecimal("amount_paid");
                        DateTime dt = r.GetDateTime("payment_date");
                        string bracketCode = r["bracket_code"].ToString();
                        string bracketName = r["category_name"].ToString();
                        string remarks = r["remarks"] != DBNull.Value ? r["remarks"].ToString() : null;
                        string cat = ResolveDisplayFundCategory(bracketCode, bracketName, remarks);
                        string feeCat = r["fee_category"] != DBNull.Value ? r["fee_category"].ToString() : null;
                        string receipt = r["receipt_number"].ToString();
                        string taxpayer = r["taxpayer_name"].ToString();

                        data.Transactions.Add(new CollectorTransactionItem
                        {
                            OfficialReceipt = receipt,
                            Taxpayer = taxpayer,
                            Category = cat,
                            FeeCategory = string.IsNullOrWhiteSpace(feeCat) ? null : feeCat.Trim(),
                            Amount = amount,
                            TimeText = dt.ToString("h:mm tt"),
                            Status = "Recorded"
                        });

                        if (dt.Date == DateTime.Today)
                        {
                            todaySum += amount;
                            todayCount++;
                            if (!categoryTotals.ContainsKey(cat))
                            {
                                categoryTotals[cat] = 0m;
                                categoryCounts[cat] = 0;
                            }
                            categoryTotals[cat] += amount;
                            categoryCounts[cat]++;
                        }
                    }
                }
            }

            if (todayCount == 0 && data.Transactions.Count > 0)
            {
                // If payments exist from earlier days, summarize recent transactions
                todaySum = data.Transactions.Sum(t => t.Amount);
                todayCount = data.Transactions.Count;
                foreach (var tx in data.Transactions)
                {
                    if (!categoryTotals.ContainsKey(tx.Category))
                    {
                        categoryTotals[tx.Category] = 0m;
                        categoryCounts[tx.Category] = 0;
                    }
                    categoryTotals[tx.Category] += tx.Amount;
                    categoryCounts[tx.Category]++;
                }
            }

            data.TotalCollectionsToday = todaySum;
            data.ReceiptsIssuedToday = todayCount;
            data.CategoriesCount = Math.Max(1, categoryTotals.Count);

            decimal maxCat = categoryTotals.Values.Any() ? categoryTotals.Values.Max() : 1m;
            if (maxCat <= 0m) maxCat = 1m;
            foreach (var kv in categoryTotals.OrderByDescending(x => x.Value))
            {
                int ors = categoryCounts[kv.Key];
                data.CategoryBreakdown.Add(new BreakdownItem
                {
                    Title = kv.Key,
                    RightValueText = "₱" + kv.Value.ToString("N2"),
                    SubLabel = ors + (ors == 1 ? " OR" : " ORs"),
                    Ratio = Math.Min(1.0, (double)(kv.Value / maxCat))
                });
            }

            // Try loading OR booklet if present
            try
            {
                string orQuery = @"
                    SELECT series_prefix, start_number, end_number, current_number
                    FROM or_booklets
                    WHERE employee_id = @empId AND status = 'ACTIVE'
                    ORDER BY assigned_at DESC
                    LIMIT 1;";
                using (MySqlCommand orCmd = new MySqlCommand(orQuery, connection))
                {
                    orCmd.Parameters.AddWithValue("@empId", session.EmployeeId);
                    using (MySqlDataReader r = orCmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            string prefix = r["series_prefix"].ToString();
                            int startNo = r.GetInt32("start_number");
                            int endNo = r.GetInt32("end_number");
                            int currentNo = r.GetInt32("current_number");
                            int issued = Math.Max(0, currentNo - startNo);
                            int available = Math.Max(0, endNo - currentNo + 1);

                            data.OrNumbersAvailable = available;
                            data.NextOrNumber = prefix + currentNo.ToString("D6");
                            data.OrInventory = new OrBookletSummary
                            {
                                RangeText = prefix + startNo.ToString("D6") + " — " + prefix + endNo.ToString("D6"),
                                IssuedCount = issued,
                                AvailableCount = available,
                                NextOrNumber = data.NextOrNumber
                            };
                        }
                    }
                }
            }
            catch
            {
                // Table optional
            }

            return data;
        }

        private string ResolveDisplayFundCategory(string bracketCode, string bracketName, string remarks)
        {
            if (!string.IsNullOrWhiteSpace(remarks))
            {
                string[] knownFunds = new[]
                {
                    "Local / General Fund",
                    "Real Property Tax",
                    "Cedula",
                    "KNS collection"
                };

                foreach (string fund in knownFunds)
                {
                    if (remarks.IndexOf(" - " + fund, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return fund;
                    }
                }
            }

            if (string.Equals(bracketCode, "RPT_FORM_5A", StringComparison.OrdinalIgnoreCase))
                return "Real Property Tax";
            if (string.Equals(bracketCode, "GEN_COLLECTION", StringComparison.OrdinalIgnoreCase))
                return "Local / General Fund";

            return string.IsNullOrWhiteSpace(bracketName) ? "Local / General Fund" : bracketName;
        }

        public AssessorDashboardData LoadAssessorDashboard(EmployeeSession session)
        {
            try
            {
                using (MySqlConnection connection = new MySqlConnection(ConnectionString))
                {
                    connection.Open();

                    string countQuery = @"
                        SELECT COUNT(*)
                        FROM property_assessments
                        WHERE assigned_assessor_id = @empId OR assigned_assessor_id IS NULL;";

                    long count = 0;
                    using (MySqlCommand cmd = new MySqlCommand(countQuery, connection))
                    {
                        cmd.Parameters.AddWithValue("@empId", session.EmployeeId);
                        count = Convert.ToInt64(cmd.ExecuteScalar());
                    }

                    if (count > 0)
                    {
                        return LoadLiveAssessorDashboard(connection, session);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("LoadAssessorDashboard fallback to sample: " + ex.Message);
            }

            return CreateSampleAssessorData(session);
        }

        private AssessorDashboardData LoadLiveAssessorDashboard(MySqlConnection connection, EmployeeSession session)
        {
            AssessorDashboardData data = CreateSampleAssessorData(session);
            data.UsingSampleData = false;
            data.DisplayDate = DateTime.Today;
            data.Assessments = new List<AssessmentRecordItem>();
            data.PriorityReviewItems = new List<AssessmentRecordItem>();
            data.PropertyClassBreakdown = new List<BreakdownItem>();

            string query = @"
                SELECT td_number, owner_name, property_location, property_class, assessed_value, status, updated_at
                FROM property_assessments
                WHERE assigned_assessor_id = @empId OR assigned_assessor_id IS NULL
                ORDER BY updated_at DESC;";

            Dictionary<string, int> classCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                { "Residential", 0 },
                { "Commercial", 0 },
                { "Agricultural", 0 },
                { "Industrial / other", 0 }
            };

            int reviewedCount = 0;
            int pendingCount = 0;
            int reassessmentCount = 0;

            using (MySqlCommand cmd = new MySqlCommand(query, connection))
            {
                cmd.Parameters.AddWithValue("@empId", session.EmployeeId);
                using (MySqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        string propClass = r["property_class"].ToString();
                        string status = r["status"].ToString();
                        DateTime updated = r.GetDateTime("updated_at");

                        var item = new AssessmentRecordItem
                        {
                            TdPin = r["td_number"].ToString(),
                            PropertyOwner = r["owner_name"].ToString(),
                            PropertyLocation = r["property_location"].ToString(),
                            PropertyClass = propClass,
                            AssessedValue = r.GetDecimal("assessed_value"),
                            Status = status,
                            UpdatedNote = updated.Date == DateTime.Today ? "Updated today" : "Updated " + updated.ToString("MMM d")
                        };

                        data.Assessments.Add(item);

                        if (!classCounts.ContainsKey(propClass)) classCounts[propClass] = 0;
                        classCounts[propClass]++;

                        if (status.Equals("Reviewed", StringComparison.OrdinalIgnoreCase))
                            reviewedCount++;
                        else if (status.Equals("Reassessment due", StringComparison.OrdinalIgnoreCase))
                            reassessmentCount++;
                        else
                            pendingCount++;

                        if (!status.Equals("Reviewed", StringComparison.OrdinalIgnoreCase) && data.PriorityReviewItems.Count < 4)
                        {
                            data.PriorityReviewItems.Add(item);
                        }
                    }
                }
            }

            data.PropertiesAssessedCount = data.Assessments.Count;
            data.PendingAssessmentsCount = pendingCount;
            data.ReassessmentDueCount = reassessmentCount;

            int totalProps = Math.Max(1, data.Assessments.Count);
            foreach (var kv in classCounts.OrderByDescending(x => x.Value))
            {
                data.PropertyClassBreakdown.Add(new BreakdownItem
                {
                    Title = kv.Key,
                    RightValueText = kv.Value.ToString("N0") + " properties",
                    SubLabel = "",
                    Ratio = Math.Min(1.0, (double)kv.Value / totalProps)
                });
            }

            return data;
        }

        public bool TrySaveCollection(EmployeeSession session, CollectorTransactionItem tx, out string error)
        {
            error = null;
            try
            {
                using (MySqlConnection connection = new MySqlConnection(ConnectionString))
                {
                    connection.Open();
                    EnsurePaymentsFeeCategoryColumn(connection);

                    int? bracketId = ResolveBracketId(connection, tx.Category);

                    string insert = @"
                        INSERT INTO payments (receipt_number, bracket_id, fee_category, processed_by, amount_paid, payment_method, remarks)
                        VALUES (@receipt, @bracketId, @feeCategory, @empId, @amount, 'CASH', @remarks);";

                    string remarks = tx.Taxpayer + " - " + tx.Category;
                    if (!string.IsNullOrWhiteSpace(tx.FeeCategory))
                    {
                        remarks += " (" + tx.FeeCategory + ")";
                    }

                    using (MySqlCommand cmd = new MySqlCommand(insert, connection))
                    {
                        cmd.Parameters.AddWithValue("@receipt", tx.OfficialReceipt);
                        cmd.Parameters.AddWithValue("@bracketId", bracketId.HasValue ? (object)bracketId.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue(
                            "@feeCategory",
                            string.IsNullOrWhiteSpace(tx.FeeCategory) ? (object)DBNull.Value : tx.FeeCategory
                        );
                        cmd.Parameters.AddWithValue("@empId", session.EmployeeId);
                        cmd.Parameters.AddWithValue("@amount", tx.Amount);
                        cmd.Parameters.AddWithValue("@remarks", remarks);
                        cmd.ExecuteNonQuery();
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private int? ResolveBracketId(MySqlConnection connection, string fundCategory)
        {
            string code = "GEN_COLLECTION";
            if (!string.IsNullOrWhiteSpace(fundCategory) &&
                fundCategory.IndexOf("Real Property", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                code = "RPT_FORM_5A";
            }

            using (MySqlCommand cmd = new MySqlCommand("SELECT bracket_id FROM tax_brackets WHERE code = @code LIMIT 1;", connection))
            {
                cmd.Parameters.AddWithValue("@code", code);
                object res = cmd.ExecuteScalar();
                if (res != null && res != DBNull.Value)
                {
                    return Convert.ToInt32(res);
                }
            }

            using (MySqlCommand fallbackCmd = new MySqlCommand("SELECT bracket_id FROM tax_brackets LIMIT 1;", connection))
            {
                object res = fallbackCmd.ExecuteScalar();
                if (res != null && res != DBNull.Value)
                {
                    return Convert.ToInt32(res);
                }
            }

            return null;
        }

        public bool TrySaveAssessment(EmployeeSession session, AssessmentRecordItem record, out string error)
        {
            error = null;
            try
            {
                using (MySqlConnection connection = new MySqlConnection(ConnectionString))
                {
                    connection.Open();
                    string upsert = @"
                        INSERT INTO property_assessments
                            (td_number, owner_name, property_location, property_class, assessed_value, status, assigned_assessor_id)
                        VALUES
                            (@td, @owner, @loc, @cls, @val, @status, @empId)
                        ON DUPLICATE KEY UPDATE
                            owner_name = VALUES(owner_name),
                            property_location = VALUES(property_location),
                            property_class = VALUES(property_class),
                            assessed_value = VALUES(assessed_value),
                            status = VALUES(status);";

                    using (MySqlCommand cmd = new MySqlCommand(upsert, connection))
                    {
                        cmd.Parameters.AddWithValue("@td", record.TdPin);
                        cmd.Parameters.AddWithValue("@owner", record.PropertyOwner);
                        cmd.Parameters.AddWithValue("@loc", record.PropertyLocation);
                        cmd.Parameters.AddWithValue("@cls", record.PropertyClass);
                        cmd.Parameters.AddWithValue("@val", record.AssessedValue);
                        cmd.Parameters.AddWithValue("@status", record.Status);
                        cmd.Parameters.AddWithValue("@empId", session.EmployeeId);
                        cmd.ExecuteNonQuery();
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private CollectorDashboardData CreateSampleCollectorData(EmployeeSession session)
        {
            string verifiedTime = session.VerifiedAt.ToString("h:mm tt");

            return new CollectorDashboardData
            {
                UsingSampleData = true,
                DisplayDate = new DateTime(2026, 11, 24),
                TotalCollectionsToday = 28650.00m,
                CategoriesCount = 4,
                ReceiptsIssuedToday = 18,
                OrNumbersAvailable = 82,
                NextOrNumber = "2026-041219",
                GeneralFundCategories = GetGeneralFundCategories(),
                DailyTrend = new List<TrendBarPoint>
                {
                    new TrendBarPoint { Label = "18", Value = 12200m },
                    new TrendBarPoint { Label = "19", Value = 18100m },
                    new TrendBarPoint { Label = "20", Value = 15200m },
                    new TrendBarPoint { Label = "21", Value = 22400m },
                    new TrendBarPoint { Label = "22", Value = 19400m },
                    new TrendBarPoint { Label = "23", Value = 24300m },
                    new TrendBarPoint { Label = "24", Value = 28650m, IsHighlighted = true, HighlightLabel = "₱28.65k" }
                },
                WeeklyTrend = new List<TrendBarPoint>
                {
                    new TrendBarPoint { Label = "W1", Value = 94500m },
                    new TrendBarPoint { Label = "W2", Value = 112000m },
                    new TrendBarPoint { Label = "W3", Value = 104200m },
                    new TrendBarPoint { Label = "W4", Value = 128500m },
                    new TrendBarPoint { Label = "W5", Value = 119800m },
                    new TrendBarPoint { Label = "W6", Value = 136400m, IsHighlighted = true, HighlightLabel = "₱136.4k" }
                },
                MonthlyTrend = new List<TrendBarPoint>
                {
                    new TrendBarPoint { Label = "JUN", Value = 385000m },
                    new TrendBarPoint { Label = "JUL", Value = 412000m },
                    new TrendBarPoint { Label = "AUG", Value = 398000m },
                    new TrendBarPoint { Label = "SEP", Value = 445000m },
                    new TrendBarPoint { Label = "OCT", Value = 468000m },
                    new TrendBarPoint { Label = "NOV", Value = 512000m, IsHighlighted = true, HighlightLabel = "₱512.0k" }
                },
                CategoryBreakdown = new List<BreakdownItem>
                {
                    new BreakdownItem { Title = "Real Property Tax", RightValueText = "₱16,200.00", SubLabel = "6 ORs", Ratio = 0.72 },
                    new BreakdownItem { Title = "Cedula (Community Tax)", RightValueText = "₱1,650.00", SubLabel = "5 ORs", Ratio = 0.08 },
                    new BreakdownItem { Title = "Local / General Fund", RightValueText = "₱6,800.00", SubLabel = "4 ORs", Ratio = 0.30 },
                    new BreakdownItem { Title = "Kolehiyo ng Subic (KNS)", RightValueText = "₱4,000.00", SubLabel = "3 ORs", Ratio = 0.18 }
                },
                Transactions = new List<CollectorTransactionItem>
                {
                    new CollectorTransactionItem { OfficialReceipt = "2026-041218", Taxpayer = "Maria Santos", Category = "Real Property Tax", Amount = 4200.00m, TimeText = "10:42 AM", Status = "Recorded" },
                    new CollectorTransactionItem { OfficialReceipt = "2026-041217", Taxpayer = "Jose Reyes", Category = "Cedula", Amount = 350.00m, TimeText = "10:35 AM", Status = "Recorded" },
                    new CollectorTransactionItem { OfficialReceipt = "2026-041216", Taxpayer = "Elena Mendoza", Category = "Local / General Fund", FeeCategory = "MAYORS PERMIT", Amount = 1200.00m, TimeText = "10:21 AM", Status = "Recorded" },
                    new CollectorTransactionItem { OfficialReceipt = "2026-041215", Taxpayer = "Carlo Garcia", Category = "KNS collection", Amount = 1500.00m, TimeText = "10:08 AM", Status = "Recorded" },
                    new CollectorTransactionItem { OfficialReceipt = "2026-041214", Taxpayer = "Luzviminda Cruz", Category = "Real Property Tax", Amount = 5400.00m, TimeText = "9:54 AM", Status = "Recorded" },
                    new CollectorTransactionItem { OfficialReceipt = "2026-041213", Taxpayer = "Ramon Bautista", Category = "Local / General Fund", FeeCategory = "SANITATION FEE", Amount = 2100.00m, TimeText = "9:40 AM", Status = "Recorded" },
                    new CollectorTransactionItem { OfficialReceipt = "2026-041212", Taxpayer = "Teresita Villanueva", Category = "Cedula", Amount = 420.00m, TimeText = "9:25 AM", Status = "Recorded" },
                    new CollectorTransactionItem { OfficialReceipt = "2026-041211", Taxpayer = "Danilo Navarro", Category = "Real Property Tax", Amount = 6600.00m, TimeText = "9:12 AM", Status = "Recorded" },
                    new CollectorTransactionItem { OfficialReceipt = "2026-041210", Taxpayer = "Maricel Aquino", Category = "KNS collection", Amount = 2500.00m, TimeText = "8:55 AM", Status = "Recorded" },
                    new CollectorTransactionItem { OfficialReceipt = "2026-041209", Taxpayer = "Roberto Castillo", Category = "Local / General Fund", FeeCategory = "BUSINESS TAX", Amount = 3500.00m, TimeText = "8:41 AM", Status = "Recorded" },
                    new CollectorTransactionItem { OfficialReceipt = "2026-041208", Taxpayer = "Gloria Mercado", Category = "Cedula", Amount = 880.00m, TimeText = "8:22 AM", Status = "Recorded" }
                },
                OrInventory = new OrBookletSummary
                {
                    RangeText = "2026-041201 — 2026-041300",
                    IssuedCount = 18,
                    AvailableCount = 82,
                    NextOrNumber = "2026-041219"
                },
                RecentActivities = new List<ActivityEntry>
                {
                    new ActivityEntry { Title = "Payment recorded", Subtitle = "OR 2026-041218 · ₱4,200.00", TimeText = "10:42 AM", IconKind = "receipt" },
                    new ActivityEntry { Title = "Daily report downloaded", Subtitle = "Your collections · Nov 23, 2026", TimeText = "8:14 AM", IconKind = "report" },
                    new ActivityEntry { Title = "Biometric login verified", Subtitle = (string.IsNullOrWhiteSpace(session.CounterLabel) ? "Counter 02" : session.CounterLabel) + " · Session started", TimeText = verifiedTime, IconKind = "lock" }
                },
                FollowUpTaxpayersCount = 7
            };
        }

        public List<TaxpayerProfile> LoadTaxpayers()
        {
            try
            {
                using (MySqlConnection connection = new MySqlConnection(ConnectionString))
                {
                    connection.Open();
                    var list = new List<TaxpayerProfile>();
                    string query = @"
                        SELECT taxpayer_id, taxpayer_number, full_name, taxpayer_type,
                               first_name, last_name, business_name,
                               address, barangay, date_of_birth, sex,
                               contact_number, email, date_registered, created_at, status
                        FROM taxpayers
                        ORDER BY taxpayer_id DESC;";

                    using (MySqlCommand cmd = new MySqlCommand(query, connection))
                    using (MySqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            string fullName = r["full_name"] != DBNull.Value ? r["full_name"].ToString().Trim() : "";
                            if (string.IsNullOrWhiteSpace(fullName))
                            {
                                string fn = r["first_name"] != DBNull.Value ? r["first_name"].ToString().Trim() : "";
                                string ln = r["last_name"] != DBNull.Value ? r["last_name"].ToString().Trim() : "";
                                string bn = r["business_name"] != DBNull.Value ? r["business_name"].ToString().Trim() : "";
                                fullName = (fn + " " + ln).Trim();
                                if (string.IsNullOrWhiteSpace(fullName)) fullName = bn;
                            }

                            string dbType = r["taxpayer_type"] != DBNull.Value ? r["taxpayer_type"].ToString().ToUpperInvariant() : "INDIVIDUAL";
                            string displayType = dbType == "BUSINESS" ? "Business"
                                : (dbType == "GOVERNMENT" ? "Government / Institutional" : "Individual");

                            string dbStatus = r["status"] != DBNull.Value ? r["status"].ToString().ToUpperInvariant() : "ACTIVE";
                            string displayStatus = dbStatus == "INACTIVE" ? "Inactive" : "Active";

                            DateTime? dob = null;
                            if (r["date_of_birth"] != DBNull.Value) dob = Convert.ToDateTime(r["date_of_birth"]);

                            DateTime regDate = DateTime.Now;
                            if (r["date_registered"] != DBNull.Value) regDate = Convert.ToDateTime(r["date_registered"]);
                            else if (r["created_at"] != DBNull.Value) regDate = Convert.ToDateTime(r["created_at"]);

                            list.Add(new TaxpayerProfile
                            {
                                InternalId = r.GetInt32("taxpayer_id"),
                                TaxpayerId = r["taxpayer_number"] != DBNull.Value ? r["taxpayer_number"].ToString() : "",
                                FullName = fullName,
                                TaxpayerType = displayType,
                                CompleteAddress = r["address"] != DBNull.Value ? r["address"].ToString() : "",
                                Barangay = r["barangay"] != DBNull.Value ? r["barangay"].ToString() : "",
                                DateOfBirth = dob,
                                Sex = r["sex"] != DBNull.Value ? r["sex"].ToString() : "Prefer not to say",
                                ContactNumber = r["contact_number"] != DBNull.Value ? r["contact_number"].ToString() : "",
                                EmailAddress = r["email"] != DBNull.Value ? r["email"].ToString() : "",
                                DateRegistered = regDate,
                                AccountStatus = displayStatus
                            });
                        }
                    }
                    sharedTaxpayers = list;
                    return list.ToList();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("LoadTaxpayers fallback to shared in-memory list: " + ex.Message);
            }

            EnsureSharedTaxpayersSeeded();
            return sharedTaxpayers.ToList();
        }

        public string GenerateNextTaxpayerId()
        {
            string prefix = "TP-" + DateTime.Now.Year + "-";
            int nextSeq = 1;

            try
            {
                using (MySqlConnection connection = new MySqlConnection(ConnectionString))
                {
                    connection.Open();
                    string sql = @"
                        SELECT taxpayer_number
                        FROM taxpayers
                        WHERE taxpayer_number LIKE @prefix
                        ORDER BY taxpayer_number DESC
                        LIMIT 1;";
                    using (MySqlCommand cmd = new MySqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("@prefix", prefix + "%");
                        object res = cmd.ExecuteScalar();
                        if (res != null && res != DBNull.Value)
                        {
                            string last = res.ToString();
                            string tail = last.Substring(prefix.Length);
                            if (int.TryParse(tail, out int parsed))
                            {
                                nextSeq = parsed + 1;
                            }
                        }
                    }
                    return prefix + nextSeq.ToString("D4");
                }
            }
            catch
            {
                EnsureSharedTaxpayersSeeded();
                foreach (var tp in sharedTaxpayers)
                {
                    if (!string.IsNullOrEmpty(tp.TaxpayerId) && tp.TaxpayerId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        string tail = tp.TaxpayerId.Substring(prefix.Length);
                        if (int.TryParse(tail, out int parsed) && parsed >= nextSeq)
                        {
                            nextSeq = parsed + 1;
                        }
                    }
                }
                return prefix + nextSeq.ToString("D4");
            }
        }

        public bool TrySaveTaxpayer(TaxpayerProfile profile, bool isNew, out string error)
        {
            error = null;
            string dbType = profile.TaxpayerType == "Business" ? "BUSINESS"
                : (profile.TaxpayerType == "Government / Institutional" ? "GOVERNMENT" : "INDIVIDUAL");
            string dbStatus = string.Equals(profile.AccountStatus, "Inactive", StringComparison.OrdinalIgnoreCase) ? "INACTIVE" : "ACTIVE";

            try
            {
                using (MySqlConnection connection = new MySqlConnection(ConnectionString))
                {
                    connection.Open();
                    if (isNew)
                    {
                        string insertSql = @"
                            INSERT INTO taxpayers
                                (taxpayer_number, full_name, taxpayer_type, address, barangay, date_of_birth, sex, contact_number, email, date_registered, status)
                            VALUES
                                (@number, @fullName, @type, @address, @barangay, @dob, @sex, @contact, @email, @registered, @status);";
                        using (MySqlCommand cmd = new MySqlCommand(insertSql, connection))
                        {
                            cmd.Parameters.AddWithValue("@number", profile.TaxpayerId);
                            cmd.Parameters.AddWithValue("@fullName", profile.FullName);
                            cmd.Parameters.AddWithValue("@type", dbType);
                            cmd.Parameters.AddWithValue("@address", profile.CompleteAddress);
                            cmd.Parameters.AddWithValue("@barangay", profile.Barangay ?? "");
                            cmd.Parameters.AddWithValue("@dob", profile.DateOfBirth.HasValue ? (object)profile.DateOfBirth.Value.Date : DBNull.Value);
                            cmd.Parameters.AddWithValue("@sex", string.IsNullOrWhiteSpace(profile.Sex) ? (object)DBNull.Value : profile.Sex);
                            cmd.Parameters.AddWithValue("@contact", string.IsNullOrWhiteSpace(profile.ContactNumber) ? (object)DBNull.Value : profile.ContactNumber);
                            cmd.Parameters.AddWithValue("@email", string.IsNullOrWhiteSpace(profile.EmailAddress) ? (object)DBNull.Value : profile.EmailAddress);
                            cmd.Parameters.AddWithValue("@registered", profile.DateRegistered);
                            cmd.Parameters.AddWithValue("@status", dbStatus);
                            cmd.ExecuteNonQuery();
                            profile.InternalId = (int)cmd.LastInsertedId;
                        }
                    }
                    else
                    {
                        string updateSql = @"
                            UPDATE taxpayers
                            SET full_name = @fullName,
                                taxpayer_type = @type,
                                address = @address,
                                barangay = @barangay,
                                date_of_birth = @dob,
                                sex = @sex,
                                contact_number = @contact,
                                email = @email,
                                status = @status
                            WHERE taxpayer_number = @number;";
                        using (MySqlCommand cmd = new MySqlCommand(updateSql, connection))
                        {
                            cmd.Parameters.AddWithValue("@number", profile.TaxpayerId);
                            cmd.Parameters.AddWithValue("@fullName", profile.FullName);
                            cmd.Parameters.AddWithValue("@type", dbType);
                            cmd.Parameters.AddWithValue("@address", profile.CompleteAddress);
                            cmd.Parameters.AddWithValue("@barangay", profile.Barangay ?? "");
                            cmd.Parameters.AddWithValue("@dob", profile.DateOfBirth.HasValue ? (object)profile.DateOfBirth.Value.Date : DBNull.Value);
                            cmd.Parameters.AddWithValue("@sex", string.IsNullOrWhiteSpace(profile.Sex) ? (object)DBNull.Value : profile.Sex);
                            cmd.Parameters.AddWithValue("@contact", string.IsNullOrWhiteSpace(profile.ContactNumber) ? (object)DBNull.Value : profile.ContactNumber);
                            cmd.Parameters.AddWithValue("@email", string.IsNullOrWhiteSpace(profile.EmailAddress) ? (object)DBNull.Value : profile.EmailAddress);
                            cmd.Parameters.AddWithValue("@status", dbStatus);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    TaxpayersChanged?.Invoke(this, EventArgs.Empty);
                    return true;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                EnsureSharedTaxpayersSeeded();
                if (isNew)
                {
                    profile.InternalId = sharedTaxpayers.Count > 0 ? sharedTaxpayers.Max(x => x.InternalId) + 1 : 1;
                    sharedTaxpayers.Insert(0, profile);
                }
                else
                {
                    var existing = sharedTaxpayers.FirstOrDefault(x => x.TaxpayerId == profile.TaxpayerId);
                    if (existing != null)
                    {
                        existing.FullName = profile.FullName;
                        existing.TaxpayerType = profile.TaxpayerType;
                        existing.CompleteAddress = profile.CompleteAddress;
                        existing.Barangay = profile.Barangay;
                        existing.DateOfBirth = profile.DateOfBirth;
                        existing.Sex = profile.Sex;
                        existing.ContactNumber = profile.ContactNumber;
                        existing.EmailAddress = profile.EmailAddress;
                        existing.AccountStatus = profile.AccountStatus;
                    }
                }
                TaxpayersChanged?.Invoke(this, EventArgs.Empty);
                return false;
            }
        }

        private void EnsureSharedTaxpayersSeeded()
        {
            if (sharedTaxpayers != null) return;
            sharedTaxpayers = new List<TaxpayerProfile>
            {
                new TaxpayerProfile
                {
                    InternalId = 1,
                    TaxpayerId = "TP-2026-0001",
                    FullName = "Maria Santos",
                    TaxpayerType = "Individual",
                    CompleteAddress = "14 W. D. Santos St., Sitio Centro",
                    Barangay = "Ilwas",
                    DateOfBirth = new DateTime(1984, 3, 12),
                    Sex = "Female",
                    ContactNumber = "0917-555-0142",
                    EmailAddress = "maria.santos@email.com",
                    DateRegistered = new DateTime(2026, 1, 15, 9, 12, 0),
                    AccountStatus = "Active"
                },
                new TaxpayerProfile
                {
                    InternalId = 2,
                    TaxpayerId = "TP-2026-0002",
                    FullName = "Jose Reyes",
                    TaxpayerType = "Individual",
                    CompleteAddress = "88 Rizal Ave., Poblacion",
                    Barangay = "Asinan Poblacion",
                    DateOfBirth = new DateTime(1979, 8, 24),
                    Sex = "Male",
                    ContactNumber = "0918-555-0198",
                    EmailAddress = "jose.reyes@email.com",
                    DateRegistered = new DateTime(2026, 2, 3, 10, 35, 0),
                    AccountStatus = "Active"
                },
                new TaxpayerProfile
                {
                    InternalId = 3,
                    TaxpayerId = "TP-2026-0003",
                    FullName = "Subic Bay Logistics Corp.",
                    TaxpayerType = "Business",
                    CompleteAddress = "Lot 12 Industrial Zone, National Hwy.",
                    Barangay = "Calapandayan",
                    DateOfBirth = null,
                    Sex = "Prefer not to say",
                    ContactNumber = "047-232-8840",
                    EmailAddress = "billing@subiclogistics.ph",
                    DateRegistered = new DateTime(2026, 3, 19, 14, 20, 0),
                    AccountStatus = "Active"
                },
                new TaxpayerProfile
                {
                    InternalId = 4,
                    TaxpayerId = "TP-2026-0004",
                    FullName = "Elena Mendoza",
                    TaxpayerType = "Individual",
                    CompleteAddress = "25 Purok 3, San Isidro Road",
                    Barangay = "San Isidro",
                    DateOfBirth = new DateTime(1990, 11, 5),
                    Sex = "Female",
                    ContactNumber = "0920-555-0167",
                    EmailAddress = "elena.mendoza@email.com",
                    DateRegistered = new DateTime(2026, 4, 8, 8, 45, 0),
                    AccountStatus = "Active"
                },
                new TaxpayerProfile
                {
                    InternalId = 5,
                    TaxpayerId = "TP-2026-0005",
                    FullName = "Carlo Garcia",
                    TaxpayerType = "Individual",
                    CompleteAddress = "102 National Hwy., Brgy. Wawa Area",
                    Barangay = "Wawandue",
                    DateOfBirth = new DateTime(1972, 6, 30),
                    Sex = "Male",
                    ContactNumber = "0915-555-0114",
                    EmailAddress = "carlo.garcia@email.com",
                    DateRegistered = new DateTime(2025, 10, 2, 11, 5, 0),
                    AccountStatus = "Inactive"
                }
            };
        }

        public SupervisorDashboardData LoadSupervisorDashboard(EmployeeSession session)
        {
            SupervisorDashboardData data = CreateSampleSupervisorData(session);
            try
            {
                using (MySqlConnection connection = new MySqlConnection(ConnectionString))
                {
                    connection.Open();

                    var users = new List<UserAccountSummary>();
                    string userQuery = @"
                        SELECT employee_id, full_name, username, role, status,
                               CASE WHEN fingerprint_template IS NOT NULL THEN 1 ELSE 0 END AS has_fp
                        FROM employees
                        ORDER BY employee_id ASC;";
                    using (MySqlCommand cmd = new MySqlCommand(userQuery, connection))
                    using (MySqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            users.Add(new UserAccountSummary
                            {
                                EmployeeId = r.GetInt32("employee_id"),
                                FullName = r["full_name"] != DBNull.Value ? r["full_name"].ToString() : "",
                                Username = r["username"] != DBNull.Value ? r["username"].ToString() : "",
                                Role = r["role"] != DBNull.Value ? r["role"].ToString() : "COLLECTOR",
                                Status = r["status"] != DBNull.Value ? r["status"].ToString() : "ACTIVE",
                                HasBiometric = Convert.ToInt32(r["has_fp"]) == 1
                            });
                        }
                    }
                    if (users.Count > 0)
                    {
                        data.UserAccounts = users;
                    }

                    long totalTx = 0;
                    using (MySqlCommand cmd = new MySqlCommand("SELECT COUNT(*) FROM payments;", connection))
                    {
                        totalTx = Convert.ToInt64(cmd.ExecuteScalar());
                    }

                    long totalTaxpayers = 0;
                    using (MySqlCommand cmd = new MySqlCommand("SELECT COUNT(*) FROM taxpayers;", connection))
                    {
                        totalTaxpayers = Convert.ToInt64(cmd.ExecuteScalar());
                    }

                    long totalAssessments = 0;
                    try
                    {
                        using (MySqlCommand cmd = new MySqlCommand("SELECT COUNT(*) FROM property_assessments;", connection))
                        {
                            totalAssessments = Convert.ToInt64(cmd.ExecuteScalar());
                        }
                    }
                    catch { }

                    if (totalTx > 0 || totalTaxpayers > 0 || totalAssessments > 0)
                    {
                        data.UsingSampleData = false;
                        if (totalTaxpayers > 0) data.TaxpayerRecordsCount = (int)totalTaxpayers;
                        if (totalAssessments > 0) data.PropertiesAssessedCount = (int)totalAssessments;

                        if (totalTx > 0)
                        {
                            using (MySqlCommand cmd = new MySqlCommand("SELECT COALESCE(SUM(amount_paid), 0) FROM payments;", connection))
                            {
                                data.TotalCollections = Convert.ToDecimal(cmd.ExecuteScalar());
                            }
                        }

                        if (totalAssessments > 0)
                        {
                            using (MySqlCommand cmd = new MySqlCommand("SELECT COUNT(*) FROM property_assessments WHERE status <> 'Reviewed';", connection))
                            {
                                data.AssessmentReviewsCount = Convert.ToInt32(cmd.ExecuteScalar());
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("LoadSupervisorDashboard fallback to sample: " + ex.Message);
            }

            return data;
        }

        public bool TryUpdateEmployeeRole(int employeeId, string newRole, out string error)
        {
            error = null;
            try
            {
                using (MySqlConnection connection = new MySqlConnection(ConnectionString))
                {
                    connection.Open();
                    using (MySqlCommand cmd = new MySqlCommand("UPDATE employees SET role = @role WHERE employee_id = @id;", connection))
                    {
                        cmd.Parameters.AddWithValue("@role", newRole);
                        cmd.Parameters.AddWithValue("@id", employeeId);
                        cmd.ExecuteNonQuery();
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private SupervisorDashboardData CreateSampleSupervisorData(EmployeeSession session)
        {
            var collectorSample = CreateSampleCollectorData(session);
            var assessorSample = CreateSampleAssessorData(session);

            return new SupervisorDashboardData
            {
                UsingSampleData = true,
                PeriodLabel = "AY 2026–2027",
                TotalCollections = 4862350m,
                TaxpayerRecordsCount = 3248,
                PropertiesAssessedCount = 1284,
                AssessmentReviewsCount = 23,
                CollectionExceptionsCount = 5,
                CollectionsByFund = new List<BreakdownItem>
                {
                    new BreakdownItem { Title = "Real Property Tax", RightValueText = "₱2,845,600", Ratio = 1.0, BarColorHex = "#0D7A6F", BoldRightValue = true },
                    new BreakdownItem { Title = "Cedula", RightValueText = "₱356,250", Ratio = 0.125, BarColorHex = "#78C9C0", BoldRightValue = true },
                    new BreakdownItem { Title = "Local / General Fund", RightValueText = "₱1,120,500", Ratio = 0.394, BarColorHex = "#9CD3C7", BoldRightValue = true },
                    new BreakdownItem { Title = "Kolehiyo ng Subic (KNS)", RightValueText = "₱540,000", Ratio = 0.19, BarColorHex = "#C2E3D9", BoldRightValue = true }
                },
                RecentSystemActivity = new List<SystemActivityItem>
                {
                    new SystemActivityItem { TimeText = "Nov 24, 2026 · 10:42 AM", Activity = "Assessment reviewed · TD-04-1182", Module = "Property assessments", PerformedBy = "M. Santos", Status = "Completed" },
                    new SystemActivityItem { TimeText = "Nov 24, 2026 · 9:35 AM", Activity = "Payment void request · OR-02658", Module = "Collections", PerformedBy = "Ana Dela Cruz", Status = "For review" },
                    new SystemActivityItem { TimeText = "Nov 24, 2026 · 8:02 AM", Activity = "Biometric sign-in verified", Module = "Authentication", PerformedBy = "System administrator", Status = "Verified" }
                },
                CollectionRecords = collectorSample.Transactions,
                AssessmentRecords = assessorSample.Assessments,
                UserAccounts = new List<UserAccountSummary>
                {
                    new UserAccountSummary { EmployeeId = 1, FullName = "System administrator", Username = "sysadmin", Role = "SYSADMIN", Status = "ACTIVE", HasBiometric = true },
                    new UserAccountSummary { EmployeeId = 2, FullName = "Ana Dela Cruz", Username = "adelacruz", Role = "COLLECTOR", Status = "ACTIVE", HasBiometric = true },
                    new UserAccountSummary { EmployeeId = 3, FullName = "M. Santos", Username = "msantos", Role = "ASSESSOR", Status = "ACTIVE", HasBiometric = true },
                    new UserAccountSummary { EmployeeId = 4, FullName = "R. Villanueva", Username = "rvillanueva", Role = "SUPERVISOR", Status = "ACTIVE", HasBiometric = false }
                }
            };
        }

        private AssessorDashboardData CreateSampleAssessorData(EmployeeSession session)
        {
            return new AssessorDashboardData
            {
                UsingSampleData = true,
                DisplayDate = new DateTime(2026, 11, 24),
                PropertiesAssessedCount = 1284,
                PendingAssessmentsCount = 23,
                ReassessmentDueCount = 14,
                MonthTrend = new List<TrendBarPoint>
                {
                    new TrendBarPoint { Label = "W1", Value = 38m },
                    new TrendBarPoint { Label = "W2", Value = 44m },
                    new TrendBarPoint { Label = "W3", Value = 41m },
                    new TrendBarPoint { Label = "W4", Value = 49m, IsHighlighted = true, HighlightLabel = "49" }
                },
                QuarterTrend = new List<TrendBarPoint>
                {
                    new TrendBarPoint { Label = "Q1", Value = 142m },
                    new TrendBarPoint { Label = "Q2", Value = 158m },
                    new TrendBarPoint { Label = "Q3", Value = 165m },
                    new TrendBarPoint { Label = "Q4", Value = 172m, IsHighlighted = true, HighlightLabel = "172" }
                },
                YearTrend = new List<TrendBarPoint>
                {
                    new TrendBarPoint { Label = "JUN", Value = 112m },
                    new TrendBarPoint { Label = "JUL", Value = 132m },
                    new TrendBarPoint { Label = "AUG", Value = 121m },
                    new TrendBarPoint { Label = "SEP", Value = 154m },
                    new TrendBarPoint { Label = "OCT", Value = 140m },
                    new TrendBarPoint { Label = "NOV", Value = 172m, IsHighlighted = true, HighlightLabel = "172" }
                },
                PropertyClassBreakdown = new List<BreakdownItem>
                {
                    new BreakdownItem { Title = "Residential", RightValueText = "742 properties", SubLabel = "", Ratio = 0.58 },
                    new BreakdownItem { Title = "Commercial", RightValueText = "269 properties", SubLabel = "", Ratio = 0.21 },
                    new BreakdownItem { Title = "Agricultural", RightValueText = "180 properties", SubLabel = "", Ratio = 0.14 },
                    new BreakdownItem { Title = "Industrial / other", RightValueText = "93 properties", SubLabel = "", Ratio = 0.07 }
                },
                Assessments = new List<AssessmentRecordItem>
                {
                    new AssessmentRecordItem { TdPin = "TD-04-1182", PropertyOwner = "Maria Santos", PropertyLocation = "W. D. Santos St.", PropertyClass = "Residential", AssessedValue = 1850000m, Status = "Reviewed", UpdatedNote = "Updated today" },
                    new AssessmentRecordItem { TdPin = "TD-02-0734", PropertyOwner = "Jose Reyes", PropertyLocation = "Rizal Ave., Poblacion", PropertyClass = "Commercial", AssessedValue = 3200000m, Status = "For review", UpdatedNote = "Updated today" },
                    new AssessmentRecordItem { TdPin = "TD-07-0251", PropertyOwner = "Elena Mendoza", PropertyLocation = "Brgy. San Isidro", PropertyClass = "Agricultural", AssessedValue = 975000m, Status = "Reviewed", UpdatedNote = "Updated Nov 22" },
                    new AssessmentRecordItem { TdPin = "TD-01-0908", PropertyOwner = "Carlo Garcia", PropertyLocation = "National Hwy.", PropertyClass = "Residential", AssessedValue = 2480000m, Status = "For review", UpdatedNote = "Updated yesterday" },
                    new AssessmentRecordItem { TdPin = "TD-05-1142", PropertyOwner = "Luz Rivera", PropertyLocation = "Brgy. Wawa", PropertyClass = "Agricultural", AssessedValue = 1120000m, Status = "For review", UpdatedNote = "Review requested" },
                    new AssessmentRecordItem { TdPin = "TD-03-0419", PropertyOwner = "Antonio Ramos", PropertyLocation = "Magsaysay Ave.", PropertyClass = "Commercial", AssessedValue = 4850000m, Status = "Reviewed", UpdatedNote = "Updated Nov 20" },
                    new AssessmentRecordItem { TdPin = "TD-08-0612", PropertyOwner = "Subic Bay Logistics Corp.", PropertyLocation = "Industrial Zone, Calapandayan", PropertyClass = "Industrial / other", AssessedValue = 8600000m, Status = "For review", UpdatedNote = "Reassessment due" },
                    new AssessmentRecordItem { TdPin = "TD-06-0387", PropertyOwner = "Nora Soriano", PropertyLocation = "Brgy. Matain", PropertyClass = "Residential", AssessedValue = 1490000m, Status = "Reviewed", UpdatedNote = "Updated Nov 19" }
                },
                PriorityReviewItems = new List<AssessmentRecordItem>
                {
                    new AssessmentRecordItem { TdPin = "TD-02-0734", PropertyOwner = "Jose Reyes", PropertyLocation = "Rizal Ave.", PropertyClass = "Commercial", AssessedValue = 3200000m, Status = "For review", UpdatedNote = "Updated today" },
                    new AssessmentRecordItem { TdPin = "TD-01-0908", PropertyOwner = "Carlo Garcia", PropertyLocation = "National Hwy.", PropertyClass = "Residential", AssessedValue = 2480000m, Status = "For review", UpdatedNote = "Updated yesterday" },
                    new AssessmentRecordItem { TdPin = "TD-05-1142", PropertyOwner = "Luz Rivera", PropertyLocation = "Brgy. Wawa", PropertyClass = "Agricultural", AssessedValue = 1120000m, Status = "For review", UpdatedNote = "Review requested" }
                },
                RecentActivities = new List<ActivityEntry>
                {
                    new ActivityEntry { Title = "Assessment reviewed", Subtitle = "TD-04-1182 · Maria Santos", TimeText = "10:42 AM", IconKind = "check" },
                    new ActivityEntry { Title = "Property details updated", Subtitle = "TD-01-0908 · Carlo Garcia", TimeText = "9:18 AM", IconKind = "edit" },
                    new ActivityEntry { Title = "Assessment list exported", Subtitle = "My assigned properties", TimeText = "Yesterday", IconKind = "report" }
                }
            };
        }
    }
}
