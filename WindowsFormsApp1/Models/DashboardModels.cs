using System;
using System.Collections.Generic;

namespace WindowsFormsApp1.Models
{
    public enum DashboardRoleMode
    {
        Collector,
        Assessor,
        Supervisor
    }

    public class EmployeeSession
    {
        public int EmployeeId { get; set; }
        public string FullName { get; set; }
        public string OfficialTitle { get; set; }
        public string Username { get; set; }
        public string Role { get; set; }
        public bool IsBiometricSession { get; set; }
        public DateTime VerifiedAt { get; set; }
        public string CounterLabel { get; set; }

        public string DisplayRoleLabel
        {
            get
            {
                switch ((Role ?? string.Empty).ToUpperInvariant())
                {
                    case "ASSESSOR":
                        return "Assessor";
                    case "COLLECTOR":
                        return string.IsNullOrWhiteSpace(CounterLabel)
                            ? "Collection user"
                            : "Collection user · " + CounterLabel;
                    case "SUPERVISOR":
                        return "Supervisor";
                    case "SYSADMIN":
                        return "System Administrator";
                    default:
                        return Role ?? "Staff";
                }
            }
        }
    }

    public class TrendBarPoint
    {
        public string Label { get; set; }
        public decimal Value { get; set; }
        public bool IsHighlighted { get; set; }
        public string HighlightLabel { get; set; }
    }

    public class BreakdownItem
    {
        public string Title { get; set; }
        public string RightValueText { get; set; }
        public string SubLabel { get; set; }
        public double Ratio { get; set; }
        public string BarColorHex { get; set; }
        public bool BoldRightValue { get; set; }
    }

    public class ActivityEntry
    {
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public string TimeText { get; set; }
        public string IconKind { get; set; }
    }

    public class CollectorTransactionItem
    {
        public string OfficialReceipt { get; set; }
        public string Taxpayer { get; set; }
        public string Category { get; set; }
        public string FeeCategory { get; set; }
        public decimal Amount { get; set; }
        public string TimeText { get; set; }
        public string Status { get; set; }

        public string DisplayFeeCategory
        {
            get
            {
                return string.IsNullOrWhiteSpace(FeeCategory) ? "—" : FeeCategory;
            }
        }
    }

    public class OrBookletSummary
    {
        public string RangeText { get; set; }
        public int IssuedCount { get; set; }
        public int AvailableCount { get; set; }
        public string NextOrNumber { get; set; }
    }

    public class CollectorDashboardData
    {
        public bool UsingSampleData { get; set; }
        public DateTime DisplayDate { get; set; }
        public decimal TotalCollectionsToday { get; set; }
        public int CategoriesCount { get; set; }
        public int ReceiptsIssuedToday { get; set; }
        public int OrNumbersAvailable { get; set; }
        public string NextOrNumber { get; set; }
        public List<string> GeneralFundCategories { get; set; }
        public List<TrendBarPoint> DailyTrend { get; set; }
        public List<TrendBarPoint> WeeklyTrend { get; set; }
        public List<TrendBarPoint> MonthlyTrend { get; set; }
        public List<BreakdownItem> CategoryBreakdown { get; set; }
        public List<CollectorTransactionItem> Transactions { get; set; }
        public OrBookletSummary OrInventory { get; set; }
        public List<ActivityEntry> RecentActivities { get; set; }
        public int FollowUpTaxpayersCount { get; set; }
    }

    public class AssessmentRecordItem
    {
        public string TdPin { get; set; }
        public string PropertyOwner { get; set; }
        public string PropertyLocation { get; set; }
        public string PropertyClass { get; set; }
        public decimal AssessedValue { get; set; }
        public string Status { get; set; }
        public string UpdatedNote { get; set; }
    }

    public class AssessorDashboardData
    {
        public bool UsingSampleData { get; set; }
        public DateTime DisplayDate { get; set; }
        public int PropertiesAssessedCount { get; set; }
        public int PendingAssessmentsCount { get; set; }
        public int ReassessmentDueCount { get; set; }
        public List<TrendBarPoint> MonthTrend { get; set; }
        public List<TrendBarPoint> QuarterTrend { get; set; }
        public List<TrendBarPoint> YearTrend { get; set; }
        public List<BreakdownItem> PropertyClassBreakdown { get; set; }
        public List<AssessmentRecordItem> Assessments { get; set; }
        public List<AssessmentRecordItem> PriorityReviewItems { get; set; }
        public List<ActivityEntry> RecentActivities { get; set; }
    }

    public class SystemActivityItem
    {
        public string TimeText { get; set; }
        public string Activity { get; set; }
        public string Module { get; set; }
        public string PerformedBy { get; set; }
        public string Status { get; set; }
    }

    public class UserAccountSummary
    {
        public int EmployeeId { get; set; }
        public string FullName { get; set; }
        public string Username { get; set; }
        public string Role { get; set; }
        public string Status { get; set; }
        public bool HasBiometric { get; set; }
    }

    public class SupervisorDashboardData
    {
        public bool UsingSampleData { get; set; }
        public string PeriodLabel { get; set; }
        public decimal TotalCollections { get; set; }
        public int TaxpayerRecordsCount { get; set; }
        public int PropertiesAssessedCount { get; set; }
        public int AssessmentReviewsCount { get; set; }
        public int CollectionExceptionsCount { get; set; }
        public int OpenReviewCount => AssessmentReviewsCount + CollectionExceptionsCount;
        public List<BreakdownItem> CollectionsByFund { get; set; }
        public List<SystemActivityItem> RecentSystemActivity { get; set; }
        public List<CollectorTransactionItem> CollectionRecords { get; set; }
        public List<AssessmentRecordItem> AssessmentRecords { get; set; }
        public List<UserAccountSummary> UserAccounts { get; set; }
    }

    public class TaxpayerProfile
    {
        public int InternalId { get; set; }
        public string TaxpayerId { get; set; }
        public string FullName { get; set; }
        public string TaxpayerType { get; set; }
        public string CompleteAddress { get; set; }
        public string Barangay { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string Sex { get; set; }
        public string ContactNumber { get; set; }
        public string EmailAddress { get; set; }
        public DateTime DateRegistered { get; set; }
        public string AccountStatus { get; set; }
    }
}
