using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using WindowsFormsApp1.Controls;
using WindowsFormsApp1.Dialogs;
using WindowsFormsApp1.Models;
using WindowsFormsApp1.Services;

namespace WindowsFormsApp1.Views
{
    public class AssessorDashboardView : UserControl
    {
        private readonly EmployeeSession session;
        private readonly DashboardRepository repository;
        private AssessorDashboardData data;

        private string activeNavTab = "Dashboard";
        private string selectedClassFilter = "All property classes";
        private string searchQuery = "";
        private int currentPage = 1;
        private const int PageSize = 4;

        public event Action<string> RequestNavTabChange;

        private Panel canvas;
        private Panel subViewContainer;

        // Header
        private Label lblPageTitle;
        private Label lblPageSubtitle;
        private PillButton btnDatePill;
        private PillButton btnNewAssessmentHeader;

        // Banner
        private RoundedPanel bannerPanel;

        // KPI Cards
        private RoundedPanel cardKpi1;
        private RoundedPanel cardKpi2;
        private RoundedPanel cardKpi3;
        private Label lblKpi1Val;
        private Label lblKpi2Val;
        private Label lblKpi3Val;

        // Trend & Class Cards
        private RoundedPanel cardTrend;
        private Label lblTrendSub;
        private SegmentedToggle trendToggle;
        private BarChartControl trendChart;

        private RoundedPanel cardClass;
        private Label lblClassSub;
        private BreakdownProgressControl classBars;

        // Table Card
        private RoundedPanel cardTable;
        private SearchBoxPanel searchBox;
        private ComboBox cboClass;
        private DashboardTableControl assessmentTable;
        private Label lblTableCount;
        private Panel paginationPanel;

        // Bottom Alert Banner
        private RoundedPanel alertBanner;
        private Label lblAlertTitle;

        // Right Sidebar Cards
        private RoundedPanel cardQuickActions;
        private PillButton btnQaNewAssessment;
        private PillButton btnQaSearchOwner;
        private PillButton btnQaPropertyRegister;
        private PillButton btnQaReports;

        private RoundedPanel cardReviewQueue;
        private Label lblReviewBadge;
        private Panel reviewListPanel;

        private RoundedPanel cardActivity;
        private Panel activityListPanel;

        public AssessorDashboardView(EmployeeSession session, DashboardRepository repository)
        {
            this.session = session;
            this.repository = repository;
            DoubleBuffered = true;
            BackColor = VaultifyTheme.PageBg;
            AutoScroll = true;

            data = repository.LoadAssessorDashboard(session);
            BuildUi();
            BindData();
            Resize += (s, e) => LayoutDashboard();
        }

        public bool IsUsingSampleData => data != null && data.UsingSampleData;

        public void SetActiveNavTab(string tabName)
        {
            activeNavTab = string.IsNullOrWhiteSpace(tabName) ? "Dashboard" : tabName;
            if (activeNavTab == "Dashboard")
            {
                subViewContainer.Visible = false;
                SetMainDashboardVisibility(true);
                LayoutDashboard();
            }
            else
            {
                SetMainDashboardVisibility(false);
                RenderSubView(activeNavTab);
                subViewContainer.Visible = true;
                LayoutDashboard();
            }
        }

        private void SetMainDashboardVisibility(bool visible)
        {
            bannerPanel.Visible = visible;
            cardKpi1.Visible = visible;
            cardKpi2.Visible = visible;
            cardKpi3.Visible = visible;
            cardTrend.Visible = visible;
            cardClass.Visible = visible;
            cardTable.Visible = visible;
            alertBanner.Visible = visible;
            cardQuickActions.Visible = visible;
            cardReviewQueue.Visible = visible;
            cardActivity.Visible = visible;
        }

        private void BuildUi()
        {
            canvas = new Panel
            {
                BackColor = VaultifyTheme.PageBg,
                Location = new Point(0, 0)
            };
            Controls.Add(canvas);

            // Header
            lblPageTitle = new Label
            {
                Text = "Assessment dashboard",
                Font = new Font("Segoe UI", 18.5f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                AutoSize = true
            };
            lblPageSubtitle = new Label
            {
                Text = "Review property records, valuations, and assessments assigned to you.",
                Font = new Font("Segoe UI", 9.25f),
                ForeColor = VaultifyTheme.TextSecondary,
                AutoSize = true
            };
            btnDatePill = new PillButton
            {
                Text = data.DisplayDate.ToString("MMM d, yyyy"),
                Style = PillButtonStyle.Outlined,
                LeadingIcon = "calendar",
                Size = new Size(144, 36),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold)
            };
            btnNewAssessmentHeader = new PillButton
            {
                Text = "+  New assessment",
                Style = PillButtonStyle.PrimaryTeal,
                Size = new Size(148, 36),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            btnNewAssessmentHeader.Click += (s, e) => OpenAssessmentDialog(null);

            canvas.Controls.AddRange(new Control[] { lblPageTitle, lblPageSubtitle, btnDatePill, btnNewAssessmentHeader });

            // Biometric Banner
            bannerPanel = new RoundedPanel
            {
                FillColor = VaultifyTheme.BannerMintBg,
                BorderColor = VaultifyTheme.BannerMintBorder,
                CornerRadius = 10
            };
            bannerPanel.Paint += (s, e) =>
            {
                VectorIcons.DrawIcon(e.Graphics, "fingerprint", new Rectangle(16, (bannerPanel.Height - 18) / 2, 18, 18), VaultifyTheme.PrimaryTeal);
                using (Font bf = new Font("Segoe UI", 8.75f, FontStyle.Bold))
                using (Font rf = new Font("Segoe UI", 8.5f))
                {
                    TextRenderer.DrawText(e.Graphics, session.IsBiometricSession ? "Biometric session active" : "Authenticated session active", bf, new Point(42, 12), VaultifyTheme.PrimaryTeal);
                    string verified = "Verified at " + session.VerifiedAt.ToString("h:mm tt");
                    TextRenderer.DrawText(e.Graphics, verified, rf, new Point(195, 12), VaultifyTheme.TextSecondary);

                    int rightShieldX = bannerPanel.Width - 278;
                    if (rightShieldX > 360)
                    {
                        VectorIcons.DrawIcon(e.Graphics, "shield", new Rectangle(rightShieldX, (bannerPanel.Height - 16) / 2, 16, 16), VaultifyTheme.PrimaryTeal);
                        TextRenderer.DrawText(e.Graphics, "Role: Assessor", bf, new Point(rightShieldX + 22, 12), VaultifyTheme.TextPrimary);
                        using (Pen p = new Pen(VaultifyTheme.BannerMintBorder, 1f))
                        {
                            e.Graphics.DrawLine(p, rightShieldX + 114, 11, rightShieldX + 114, bannerPanel.Height - 11);
                        }
                        TextRenderer.DrawText(e.Graphics, "Assigned properties only", rf, new Point(rightShieldX + 124, 12), VaultifyTheme.TextMuted);
                    }
                }
            };
            canvas.Controls.Add(bannerPanel);

            // KPI Cards
            cardKpi1 = CreateKpiCard(true, "Properties assessed", "Assigned taxpayer records", "house", out lblKpi1Val);
            cardKpi2 = CreateKpiCard(false, "Pending assessments", "Awaiting assessor review", "document", out lblKpi2Val);
            cardKpi3 = CreateKpiCard(false, "Reassessment due", "Flagged for review", "calendar", out lblKpi3Val);
            canvas.Controls.AddRange(new Control[] { cardKpi1, cardKpi2, cardKpi3 });

            // Trend Card
            cardTrend = new RoundedPanel { FillColor = Color.White, BorderColor = VaultifyTheme.CardBorder, CornerRadius = 12 };
            Label lblTrendTitle = new Label
            {
                Text = "Assessment activity",
                Font = new Font("Segoe UI", 10.75f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(18, 16),
                AutoSize = true
            };
            lblTrendSub = new Label
            {
                Text = "Completed property assessments · last 6 months",
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = VaultifyTheme.TextMuted,
                Location = new Point(18, 42),
                AutoSize = true
            };
            trendToggle = new SegmentedToggle
            {
                Items = new[] { "Month", "Quarter", "Year" },
                SelectedIndex = 2,
                Size = new Size(176, 28)
            };
            trendToggle.SelectedIndexChanged += (s, e) => UpdateTrendChart();

            trendChart = new BarChartControl
            {
                YPrefix = "",
                FormatAsCurrencyK = false,
                YMin = 50m,
                YMax = 200m,
                YSteps = 3
            };
            cardTrend.Controls.AddRange(new Control[] { lblTrendTitle, lblTrendSub, trendToggle, trendChart });
            canvas.Controls.Add(cardTrend);

            // By Property Class Card
            cardClass = new RoundedPanel { FillColor = Color.White, BorderColor = VaultifyTheme.CardBorder, CornerRadius = 12 };
            Label lblClassTitle = new Label
            {
                Text = "By property class",
                Font = new Font("Segoe UI", 10.75f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(18, 16),
                AutoSize = true
            };
            lblClassSub = new Label
            {
                Text = "Assessed portfolio · sample breakdown",
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = VaultifyTheme.TextMuted,
                Location = new Point(18, 42),
                AutoSize = true
            };
            classBars = new BreakdownProgressControl();
            cardClass.Controls.AddRange(new Control[] { lblClassTitle, lblClassSub, classBars });
            canvas.Controls.Add(cardClass);

            // Recent Property Assessments Table Card
            cardTable = new RoundedPanel { FillColor = Color.White, BorderColor = VaultifyTheme.CardBorder, CornerRadius = 12 };
            Label lblTableTitle = new Label
            {
                Text = "Recent property assessments",
                Font = new Font("Segoe UI", 10.75f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(18, 16),
                AutoSize = true
            };
            Label lblViewAll = new Label
            {
                Text = "View all →",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = VaultifyTheme.PrimaryTeal,
                Cursor = Cursors.Hand,
                AutoSize = true
            };
            lblViewAll.Click += (s, e) => RequestNavTabChange?.Invoke("Assessments");

            searchBox = new SearchBoxPanel
            {
                Placeholder = "Search TD number, owner, or address"
            };
            searchBox.SearchTextChanged += (s, e) =>
            {
                searchQuery = searchBox.SearchText;
                currentPage = 1;
                RefreshTable();
            };

            cboClass = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 8.75f),
                Width = 166
            };
            cboClass.Items.AddRange(new object[]
            {
                "All property classes",
                "Residential",
                "Commercial",
                "Agricultural",
                "Industrial / other"
            });
            cboClass.SelectedIndex = 0;
            cboClass.SelectedIndexChanged += (s, e) =>
            {
                selectedClassFilter = cboClass.SelectedItem.ToString();
                currentPage = 1;
                RefreshTable();
            };

            assessmentTable = new DashboardTableControl
            {
                Columns = new List<TableColumnDef>
                {
                    new TableColumnDef { Header = "TD / PIN", Weight = 1.15f },
                    new TableColumnDef { Header = "Property owner", Weight = 1.35f, IsBold = true },
                    new TableColumnDef { Header = "Property location", Weight = 1.65f },
                    new TableColumnDef { Header = "Class", Weight = 1.15f },
                    new TableColumnDef { Header = "Assessed value", Weight = 1.15f, RightAlign = true, IsBold = true },
                    new TableColumnDef { Header = "Status", Weight = 1.05f, IsStatusPill = true }
                },
                HeaderHeight = 32,
                RowHeight = 40
            };
            assessmentTable.RowClicked += (s, row) =>
            {
                if (row?.Tag is AssessmentRecordItem record)
                {
                    OpenAssessmentDialog(record);
                }
            };

            lblTableCount = new Label
            {
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = VaultifyTheme.TextMuted,
                AutoSize = true
            };
            paginationPanel = new Panel { Height = 26, Width = 120, BackColor = Color.White };

            cardTable.Controls.AddRange(new Control[] { lblTableTitle, lblViewAll, searchBox, cboClass, assessmentTable, lblTableCount, paginationPanel });
            cardTable.Tag = lblViewAll;
            canvas.Controls.Add(cardTable);

            // Bottom Alert Banner
            alertBanner = new RoundedPanel
            {
                FillColor = VaultifyTheme.AmberBg,
                BorderColor = VaultifyTheme.AmberBorder,
                CornerRadius = 10
            };
            lblAlertTitle = new Label
            {
                Text = "14 properties flagged for reassessment",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(44, 10),
                AutoSize = true
            };
            Label lblAlertSub = new Label
            {
                Text = "Review records using your assigned assessment criteria.",
                Font = new Font("Segoe UI", 8f),
                ForeColor = VaultifyTheme.TextSecondary,
                Location = new Point(44, 29),
                AutoSize = true
            };
            Label lblAlertLink = new Label
            {
                Text = "Review list →",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = VaultifyTheme.PrimaryTeal,
                Cursor = Cursors.Hand,
                AutoSize = true
            };
            lblAlertLink.Click += (s, e) => RequestNavTabChange?.Invoke("Assessments");
            alertBanner.Paint += (s, e) =>
            {
                VectorIcons.DrawIcon(e.Graphics, "flag", new Rectangle(16, (alertBanner.Height - 16) / 2, 16, 16), VaultifyTheme.AmberText);
            };
            alertBanner.Controls.AddRange(new Control[] { lblAlertTitle, lblAlertSub, lblAlertLink });
            alertBanner.Tag = lblAlertLink;
            canvas.Controls.Add(alertBanner);

            // Right Sidebar 1: Quick Actions
            cardQuickActions = new RoundedPanel { FillColor = Color.White, BorderColor = VaultifyTheme.CardBorder, CornerRadius = 12 };
            Label lblQaTitle = new Label
            {
                Text = "Quick actions",
                Font = new Font("Segoe UI", 10.75f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(18, 16),
                AutoSize = true
            };
            btnQaNewAssessment = new PillButton
            {
                Text = "+  New assessment",
                Style = PillButtonStyle.PrimaryTeal,
                TextAlign = ContentAlignment.MiddleLeft,
                TrailingText = "→",
                Height = 38
            };
            btnQaNewAssessment.Click += (s, e) => OpenAssessmentDialog(null);

            btnQaSearchOwner = new PillButton
            {
                Text = "Search property owner",
                Style = PillButtonStyle.Outlined,
                LeadingIcon = "search",
                TextAlign = ContentAlignment.MiddleLeft,
                TrailingText = "→",
                Height = 36,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular)
            };
            btnQaSearchOwner.Click += (s, e) => searchBox.FocusInput();

            btnQaPropertyRegister = new PillButton
            {
                Text = "Property register",
                Style = PillButtonStyle.Outlined,
                LeadingIcon = "house",
                TextAlign = ContentAlignment.MiddleLeft,
                TrailingText = "→",
                Height = 36,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular)
            };
            btnQaPropertyRegister.Click += (s, e) => RequestNavTabChange?.Invoke("Property records");

            btnQaReports = new PillButton
            {
                Text = "My assessment reports",
                Style = PillButtonStyle.Outlined,
                LeadingIcon = "report",
                TextAlign = ContentAlignment.MiddleLeft,
                TrailingText = "→",
                Height = 36,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular)
            };
            btnQaReports.Click += (s, e) => RequestNavTabChange?.Invoke("My reports");

            cardQuickActions.Controls.AddRange(new Control[] { lblQaTitle, btnQaNewAssessment, btnQaSearchOwner, btnQaPropertyRegister, btnQaReports });
            canvas.Controls.Add(cardQuickActions);

            // Right Sidebar 2: Needs your review
            cardReviewQueue = new RoundedPanel { FillColor = Color.White, BorderColor = VaultifyTheme.CardBorder, CornerRadius = 12 };
            Label lblRevTitle = new Label
            {
                Text = "Needs your review",
                Font = new Font("Segoe UI", 10.75f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(18, 16),
                AutoSize = true
            };
            lblReviewBadge = new Label
            {
                Text = "23",
                Font = new Font("Segoe UI", 7.75f, FontStyle.Bold),
                ForeColor = VaultifyTheme.AmberText,
                BackColor = VaultifyTheme.AmberPillBg,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(28, 20)
            };
            Label lblRevSub = new Label
            {
                Text = "Priority cases from your assigned portfolio",
                Font = new Font("Segoe UI", 8f),
                ForeColor = VaultifyTheme.TextMuted,
                Location = new Point(18, 42),
                AutoSize = true
            };
            reviewListPanel = new Panel { BackColor = Color.White, Location = new Point(18, 68) };
            Label lblOpenQueue = new Label
            {
                Text = "Open assessment queue →",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = VaultifyTheme.PrimaryTeal,
                Cursor = Cursors.Hand,
                AutoSize = true
            };
            lblOpenQueue.Click += (s, e) => RequestNavTabChange?.Invoke("Assessments");
            cardReviewQueue.Controls.AddRange(new Control[] { lblRevTitle, lblReviewBadge, lblRevSub, reviewListPanel, lblOpenQueue });
            cardReviewQueue.Tag = lblOpenQueue;
            canvas.Controls.Add(cardReviewQueue);

            // Right Sidebar 3: My recent activity
            cardActivity = new RoundedPanel { FillColor = Color.White, BorderColor = VaultifyTheme.CardBorder, CornerRadius = 12 };
            Label lblActTitle = new Label
            {
                Text = "My recent activity",
                Font = new Font("Segoe UI", 10.75f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(18, 16),
                AutoSize = true
            };
            activityListPanel = new Panel { BackColor = Color.White, Location = new Point(18, 48) };
            Label lblViewAct = new Label
            {
                Text = "View activity history →",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = VaultifyTheme.PrimaryTeal,
                Cursor = Cursors.Hand,
                AutoSize = true
            };
            lblViewAct.Click += (s, e) => RequestNavTabChange?.Invoke("My reports");
            cardActivity.Controls.AddRange(new Control[] { lblActTitle, activityListPanel, lblViewAct });
            cardActivity.Tag = lblViewAct;
            canvas.Controls.Add(cardActivity);

            // Sub-view container
            subViewContainer = new Panel
            {
                BackColor = VaultifyTheme.PageBg,
                Visible = false
            };
            canvas.Controls.Add(subViewContainer);
        }

        private RoundedPanel CreateKpiCard(bool isDarkHero, string title, string subtitle, string iconKind, out Label valLabel)
        {
            RoundedPanel card = new RoundedPanel
            {
                FillColor = isDarkHero ? VaultifyTheme.DarkHeroBg : Color.White,
                BorderColor = isDarkHero ? VaultifyTheme.DarkHeroBg : VaultifyTheme.CardBorder,
                CornerRadius = 12
            };

            Label lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 8.75f),
                ForeColor = isDarkHero ? Color.FromArgb(196, 222, 226) : VaultifyTheme.TextSecondary,
                Location = new Point(18, 16),
                AutoSize = true
            };

            valLabel = new Label
            {
                Font = new Font("Segoe UI", 19f, FontStyle.Bold),
                ForeColor = isDarkHero ? Color.White : VaultifyTheme.TextPrimary,
                Location = new Point(18, 40),
                AutoSize = true
            };

            Label lblSub = new Label
            {
                Text = subtitle,
                Font = new Font("Segoe UI", 8f),
                ForeColor = isDarkHero ? Color.FromArgb(168, 202, 208) : VaultifyTheme.TextMuted,
                Location = new Point(18, 82),
                AutoSize = true
            };

            card.Paint += (s, e) =>
            {
                Color iconColor = isDarkHero ? Color.FromArgb(170, 212, 214) : VaultifyTheme.PrimaryTeal;
                VectorIcons.DrawIcon(e.Graphics, iconKind, new Rectangle(card.Width - 36, 16, 16, 16), iconColor);
            };

            card.Controls.AddRange(new Control[] { lblTitle, valLabel, lblSub });
            return card;
        }

        private void BindData()
        {
            btnDatePill.Text = data.DisplayDate.ToString("MMM d, yyyy");
            lblKpi1Val.Text = data.PropertiesAssessedCount.ToString("N0");
            lblKpi2Val.Text = data.PendingAssessmentsCount.ToString("N0");
            lblKpi3Val.Text = data.ReassessmentDueCount.ToString("N0");
            lblReviewBadge.Text = data.PendingAssessmentsCount.ToString("N0");
            lblAlertTitle.Text = data.ReassessmentDueCount + " properties flagged for reassessment";

            lblClassSub.Text = data.UsingSampleData ? "Assessed portfolio · sample breakdown" : "Assessed portfolio · live records";
            classBars.Items = data.PropertyClassBreakdown;

            UpdateTrendChart();
            RefreshTable();
            RenderReviewQueue();
            RenderActivityItems();
        }

        private void UpdateTrendChart()
        {
            if (trendToggle.SelectedIndex == 0)
            {
                lblTrendSub.Text = "Completed property assessments · last 4 weeks";
                trendChart.YMin = 0m;
                trendChart.YMax = 60m;
                trendChart.DataPoints = data.MonthTrend;
            }
            else if (trendToggle.SelectedIndex == 1)
            {
                lblTrendSub.Text = "Completed property assessments · last 4 quarters";
                trendChart.YMin = 50m;
                trendChart.YMax = 200m;
                trendChart.DataPoints = data.QuarterTrend;
            }
            else
            {
                lblTrendSub.Text = "Completed property assessments · last 6 months";
                trendChart.YMin = 50m;
                trendChart.YMax = 200m;
                trendChart.DataPoints = data.YearTrend;
            }
        }

        private void RefreshTable()
        {
            IEnumerable<AssessmentRecordItem> filtered = data.Assessments;

            if (!string.IsNullOrWhiteSpace(selectedClassFilter) && selectedClassFilter != "All property classes")
            {
                filtered = filtered.Where(a => a.PropertyClass.Equals(selectedClassFilter, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(searchQuery))
            {
                string q = searchQuery.Trim().ToLowerInvariant();
                filtered = filtered.Where(a =>
                    (a.TdPin ?? "").ToLowerInvariant().Contains(q) ||
                    (a.PropertyOwner ?? "").ToLowerInvariant().Contains(q) ||
                    (a.PropertyLocation ?? "").ToLowerInvariant().Contains(q));
            }

            List<AssessmentRecordItem> list = filtered.ToList();
            int totalFiltered = list.Count;
            int totalPages = Math.Max(1, (int)Math.Ceiling(totalFiltered / (double)PageSize));
            if (currentPage > totalPages) currentPage = totalPages;

            var pageItems = list.Skip((currentPage - 1) * PageSize).Take(PageSize).ToList();

            assessmentTable.Rows = pageItems.Select(a => new TableRowData
            {
                Cells = new[]
                {
                    a.TdPin,
                    a.PropertyOwner,
                    a.PropertyLocation,
                    a.PropertyClass,
                    "₱" + a.AssessedValue.ToString("N0"),
                    a.Status
                },
                Tag = a
            }).ToList();

            int totalNeedingReview = Math.Max(data.PendingAssessmentsCount, totalFiltered);
            lblTableCount.Text = $"Showing {pageItems.Count} of {totalNeedingReview} assessments needing review";
            RenderPagination(totalPages);
        }

        private void RenderPagination(int totalPages)
        {
            paginationPanel.Controls.Clear();
            int x = 0;

            Button prev = CreatePageBtn("‹", currentPage > 1);
            prev.Location = new Point(x, 0);
            prev.Click += (s, e) => { if (currentPage > 1) { currentPage--; RefreshTable(); } };
            paginationPanel.Controls.Add(prev);
            x += 26;

            for (int p = 1; p <= Math.Min(totalPages, 3); p++)
            {
                int pageNo = p;
                Button pb = CreatePageBtn(p.ToString(), true, p == currentPage);
                pb.Location = new Point(x, 0);
                pb.Click += (s, e) => { currentPage = pageNo; RefreshTable(); };
                paginationPanel.Controls.Add(pb);
                x += 26;
            }

            Button next = CreatePageBtn("›", currentPage < totalPages);
            next.Location = new Point(x, 0);
            next.Click += (s, e) => { if (currentPage < totalPages) { currentPage++; RefreshTable(); } };
            paginationPanel.Controls.Add(next);
            paginationPanel.Width = x + 26;
        }

        private Button CreatePageBtn(string text, bool enabled, bool active = false)
        {
            Button btn = new Button
            {
                Text = text,
                Size = new Size(24, 24),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8f, active ? FontStyle.Bold : FontStyle.Regular),
                BackColor = active ? VaultifyTheme.SoftMintBg : Color.White,
                ForeColor = active ? VaultifyTheme.PrimaryTeal : (enabled ? VaultifyTheme.TextSecondary : VaultifyTheme.TextMuted),
                Cursor = enabled ? Cursors.Hand : Cursors.Default,
                Enabled = enabled
            };
            btn.FlatAppearance.BorderSize = active ? 0 : 1;
            btn.FlatAppearance.BorderColor = VaultifyTheme.CardBorder;
            return btn;
        }

        private void RenderReviewQueue()
        {
            reviewListPanel.Controls.Clear();
            int y = 0;
            int idx = 0;
            foreach (var item in data.PriorityReviewItems.Take(3))
            {
                bool isAmber = idx < 2;
                RoundedPanel row = new RoundedPanel
                {
                    FillColor = Color.FromArgb(250, 251, 252),
                    BorderColor = Color.FromArgb(238, 242, 244),
                    CornerRadius = 9,
                    Location = new Point(0, y),
                    Size = new Size(reviewListPanel.Width, 62),
                    Cursor = Cursors.Hand,
                    Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top
                };

                string iconKind = isAmber ? "edit" : "clock";
                Color badgeBg = isAmber ? VaultifyTheme.AmberPillBg : VaultifyTheme.SoftMintBg;
                Color badgeFg = isAmber ? VaultifyTheme.AmberText : VaultifyTheme.PrimaryTeal;

                row.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    Rectangle badge = new Rectangle(10, 14, 30, 30);
                    using (GraphicsPath bp = VaultifyTheme.CreateRoundRectPath(badge, 8))
                    using (Brush bb = new SolidBrush(badgeBg))
                    {
                        e.Graphics.FillPath(bb, bp);
                    }
                    VectorIcons.DrawIcon(e.Graphics, iconKind, new Rectangle(17, 21, 16, 16), badgeFg);
                    using (Font cf = new Font("Segoe UI", 10f, FontStyle.Bold))
                    {
                        TextRenderer.DrawText(e.Graphics, "›", cf, new Rectangle(row.Width - 22, 0, 14, row.Height), VaultifyTheme.TextMuted, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
                    }
                };

                Label owner = new Label
                {
                    Text = item.PropertyOwner,
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                    ForeColor = VaultifyTheme.TextPrimary,
                    Location = new Point(48, 7),
                    AutoSize = true
                };
                Label details = new Label
                {
                    Text = item.TdPin + " · " + item.PropertyClass + " · " + item.PropertyLocation,
                    Font = new Font("Segoe UI", 7.5f),
                    ForeColor = VaultifyTheme.TextSecondary,
                    Location = new Point(48, 25),
                    Size = new Size(row.Width - 72, 16),
                    Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
                    AutoEllipsis = true
                };
                Label updated = new Label
                {
                    Text = item.UpdatedNote,
                    Font = new Font("Segoe UI", 7.25f),
                    ForeColor = VaultifyTheme.TextMuted,
                    Location = new Point(48, 41),
                    AutoSize = true
                };

                AssessmentRecordItem captured = item;
                EventHandler clickHandler = (s, e) => OpenAssessmentDialog(captured);
                row.Click += clickHandler;
                owner.Click += clickHandler;
                details.Click += clickHandler;
                updated.Click += clickHandler;

                row.Controls.AddRange(new Control[] { owner, details, updated });
                reviewListPanel.Controls.Add(row);
                y += 68;
                idx++;
            }
            reviewListPanel.Height = y;
        }

        private void RenderActivityItems()
        {
            activityListPanel.Controls.Clear();
            int y = 0;
            foreach (var item in data.RecentActivities.Take(3))
            {
                Panel row = new Panel
                {
                    Location = new Point(0, y),
                    Size = new Size(activityListPanel.Width, 54),
                    BackColor = Color.White,
                    Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top
                };

                string kind = item.IconKind;
                row.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    Rectangle badge = new Rectangle(0, 4, 30, 30);
                    using (GraphicsPath bp = VaultifyTheme.CreateRoundRectPath(badge, 8))
                    using (Brush bb = new SolidBrush(VaultifyTheme.SoftMintBg))
                    {
                        e.Graphics.FillPath(bb, bp);
                    }
                    VectorIcons.DrawIcon(e.Graphics, kind, new Rectangle(7, 11, 16, 16), VaultifyTheme.PrimaryTeal);
                };

                Label t = new Label
                {
                    Text = item.Title,
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                    ForeColor = VaultifyTheme.TextPrimary,
                    Location = new Point(40, 2),
                    AutoSize = true
                };
                Label sub = new Label
                {
                    Text = item.Subtitle,
                    Font = new Font("Segoe UI", 7.75f),
                    ForeColor = VaultifyTheme.TextSecondary,
                    Location = new Point(40, 19),
                    AutoSize = true
                };
                Label tm = new Label
                {
                    Text = item.TimeText,
                    Font = new Font("Segoe UI", 7.5f),
                    ForeColor = VaultifyTheme.TextMuted,
                    Location = new Point(40, 34),
                    AutoSize = true
                };
                row.Controls.AddRange(new Control[] { t, sub, tm });
                activityListPanel.Controls.Add(row);
                y += 58;
            }
            activityListPanel.Height = y;
        }

        private void OpenAssessmentDialog(AssessmentRecordItem existing)
        {
            using (var dlg = new NewAssessmentDialog(existing))
            {
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK && dlg.ResultRecord != null)
                {
                    var rec = dlg.ResultRecord;
                    string err;
                    repository.TrySaveAssessment(session, rec, out err);

                    if (existing != null)
                    {
                        string prevStatus = existing.Status;
                        existing.PropertyOwner = rec.PropertyOwner;
                        existing.PropertyLocation = rec.PropertyLocation;
                        existing.PropertyClass = rec.PropertyClass;
                        existing.AssessedValue = rec.AssessedValue;
                        existing.Status = rec.Status;
                        existing.UpdatedNote = "Updated today";

                        if (prevStatus != "Reviewed" && rec.Status == "Reviewed")
                        {
                            if (data.PendingAssessmentsCount > 0) data.PendingAssessmentsCount -= 1;
                            data.PriorityReviewItems.RemoveAll(x => x.TdPin == existing.TdPin);
                        }

                        data.RecentActivities.Insert(0, new ActivityEntry
                        {
                            Title = rec.Status == "Reviewed" ? "Assessment reviewed" : "Property details updated",
                            Subtitle = rec.TdPin + " · " + rec.PropertyOwner,
                            TimeText = DateTime.Now.ToString("h:mm tt"),
                            IconKind = rec.Status == "Reviewed" ? "check" : "edit"
                        });
                    }
                    else
                    {
                        data.Assessments.Insert(0, rec);
                        data.PropertiesAssessedCount += 1;
                        if (rec.Status != "Reviewed")
                        {
                            data.PendingAssessmentsCount += 1;
                            data.PriorityReviewItems.Insert(0, rec);
                        }

                        data.RecentActivities.Insert(0, new ActivityEntry
                        {
                            Title = "Assessment created",
                            Subtitle = rec.TdPin + " · " + rec.PropertyOwner,
                            TimeText = DateTime.Now.ToString("h:mm tt"),
                            IconKind = "check"
                        });
                    }

                    BindData();
                }
            }
        }

        private void RenderSubView(string tabName)
        {
            subViewContainer.Controls.Clear();

            RoundedPanel panel = new RoundedPanel
            {
                FillColor = Color.White,
                BorderColor = VaultifyTheme.CardBorder,
                CornerRadius = 12,
                Dock = DockStyle.Top,
                Height = 560
            };

            Label title = new Label
            {
                Text = tabName,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(22, 20),
                AutoSize = true
            };

            PillButton backBtn = new PillButton
            {
                Text = "←  Back to Dashboard",
                Style = PillButtonStyle.Outlined,
                Size = new Size(165, 34),
                Location = new Point(panel.Width - 188, 18),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            backBtn.Click += (s, e) => RequestNavTabChange?.Invoke("Dashboard");

            Label desc = new Label
            {
                Location = new Point(22, 50),
                Font = new Font("Segoe UI", 9f),
                ForeColor = VaultifyTheme.TextSecondary,
                AutoSize = true
            };

            DashboardTableControl fullTable = new DashboardTableControl
            {
                Location = new Point(22, 90),
                Size = new Size(panel.Width - 44, 440),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom
            };

            if (tabName == "Assessments" || tabName == "Property records")
            {
                desc.Text = tabName == "Assessments"
                    ? "All property assessments assigned to your portfolio. Click any row to review."
                    : "Municipal property register grouped by tax declaration and classification.";
                fullTable.Columns = assessmentTable.Columns;
                fullTable.Rows = data.Assessments.Select(a => new TableRowData
                {
                    Cells = new[] { a.TdPin, a.PropertyOwner, a.PropertyLocation, a.PropertyClass, "₱" + a.AssessedValue.ToString("N0"), a.Status },
                    Tag = a
                }).ToList();
                fullTable.RowClicked += (s, row) =>
                {
                    if (row?.Tag is AssessmentRecordItem rec)
                    {
                        OpenAssessmentDialog(rec);
                        RenderSubView(tabName);
                    }
                };
            }
            else if (tabName == "Taxpayers")
            {
                desc.Text = "Assigned property owners and their current declared real property valuations.";
                fullTable.Columns = new List<TableColumnDef>
                {
                    new TableColumnDef { Header = "Property Owner", Weight = 1.5f, IsBold = true },
                    new TableColumnDef { Header = "TD / PIN", Weight = 1.1f },
                    new TableColumnDef { Header = "Location", Weight = 1.6f },
                    new TableColumnDef { Header = "Total Assessed Value", Weight = 1.2f, RightAlign = true, IsBold = true },
                    new TableColumnDef { Header = "Status", Weight = 1.0f, IsStatusPill = true }
                };
                fullTable.Rows = data.Assessments.Select(a => new TableRowData
                {
                    Cells = new[] { a.PropertyOwner, a.TdPin, a.PropertyLocation, "₱" + a.AssessedValue.ToString("N0"), a.Status }
                }).ToList();
            }
            else
            {
                desc.Text = "Assessment reports and recent assessor activity history.";
                fullTable.Columns = new List<TableColumnDef>
                {
                    new TableColumnDef { Header = "Activity / Report", Weight = 1.5f, IsBold = true },
                    new TableColumnDef { Header = "Details", Weight = 2.0f },
                    new TableColumnDef { Header = "Timestamp", Weight = 1.0f, RightAlign = true },
                    new TableColumnDef { Header = "Status", Weight = 1.0f, IsStatusPill = true }
                };
                fullTable.Rows = data.RecentActivities.Select(a => new TableRowData
                {
                    Cells = new[] { a.Title, a.Subtitle, a.TimeText, "Reviewed" }
                }).ToList();
            }

            panel.Controls.AddRange(new Control[] { title, backBtn, desc, fullTable });
            subViewContainer.Controls.Add(panel);
        }

        public void LayoutDashboard()
        {
            int viewW = ClientSize.Width;
            int contentW = Math.Max(980, Math.Min(1260, viewW - 56));
            int canvasX = Math.Max(20, (viewW - contentW) / 2);

            canvas.Location = new Point(canvasX, 18);
            canvas.Width = contentW;

            // Header
            lblPageTitle.Location = new Point(0, 0);
            lblPageSubtitle.Location = new Point(0, 34);
            btnNewAssessmentHeader.Location = new Point(contentW - btnNewAssessmentHeader.Width, 8);
            btnDatePill.Location = new Point(btnNewAssessmentHeader.Left - btnDatePill.Width - 10, 8);

            if (activeNavTab != "Dashboard")
            {
                subViewContainer.Location = new Point(0, 74);
                subViewContainer.Width = contentW;
                subViewContainer.Height = 580;
                canvas.Height = subViewContainer.Bottom + 24;
                return;
            }

            // Biometric Banner
            bannerPanel.Location = new Point(0, 74);
            bannerPanel.Size = new Size(contentW, 42);
            bannerPanel.Invalidate();

            // Grid Columns
            int gap = 18;
            int rightW = Math.Max(286, Math.Min(324, (int)(contentW * 0.255)));
            int leftW = contentW - rightW - gap;
            int rightX = leftW + gap;

            // Left Row 1: 3 KPI Cards
            int kpiY = bannerPanel.Bottom + 16;
            int kpiGap = 14;
            int kpiW = (leftW - kpiGap * 2) / 3;
            int kpiH = 114;

            cardKpi1.Location = new Point(0, kpiY);
            cardKpi1.Size = new Size(kpiW, kpiH);
            cardKpi2.Location = new Point(kpiW + kpiGap, kpiY);
            cardKpi2.Size = new Size(kpiW, kpiH);
            cardKpi3.Location = new Point((kpiW + kpiGap) * 2, kpiY);
            cardKpi3.Size = new Size(leftW - (kpiW + kpiGap) * 2, kpiH);

            // Left Row 2: Trend & Class
            int chartY = kpiY + kpiH + 16;
            int chartH = 252;
            int trendW = (int)(leftW * 0.51);
            int classW = leftW - trendW - kpiGap;

            cardTrend.Location = new Point(0, chartY);
            cardTrend.Size = new Size(trendW, chartH);
            trendToggle.Location = new Point(trendW - trendToggle.Width - 18, 16);
            trendChart.Location = new Point(14, 72);
            trendChart.Size = new Size(trendW - 28, chartH - 86);

            cardClass.Location = new Point(trendW + kpiGap, chartY);
            cardClass.Size = new Size(classW, chartH);
            classBars.Location = new Point(18, 72);
            classBars.Size = new Size(classW - 36, chartH - 88);

            // Left Row 3: Recent Property Assessments Table
            int tableY = chartY + chartH + 16;
            int tableH = 326;
            cardTable.Location = new Point(0, tableY);
            cardTable.Size = new Size(leftW, tableH);

            Label lblViewAll = (Label)cardTable.Tag;
            lblViewAll.Location = new Point(leftW - lblViewAll.Width - 18, 19);

            cboClass.Location = new Point(leftW - cboClass.Width - 18, 52);
            searchBox.Location = new Point(18, 50);
            searchBox.Width = cboClass.Left - 30;

            assessmentTable.Location = new Point(18, 96);
            assessmentTable.Size = new Size(leftW - 36, 196);

            lblTableCount.Location = new Point(18, tableH - 28);
            paginationPanel.Location = new Point(leftW - paginationPanel.Width - 18, tableH - 30);

            // Left Row 4: Alert Banner
            int alertY = tableY + tableH + 16;
            int alertH = 56;
            alertBanner.Location = new Point(0, alertY);
            alertBanner.Size = new Size(leftW, alertH);
            Label lblAlertLink = (Label)alertBanner.Tag;
            lblAlertLink.Location = new Point(leftW - lblAlertLink.Width - 18, 19);

            // Right Sidebar
            int qaY = kpiY;
            int qaH = 240;
            cardQuickActions.Location = new Point(rightX, qaY);
            cardQuickActions.Size = new Size(rightW, qaH);
            int btnW = rightW - 36;
            btnQaNewAssessment.Location = new Point(18, 50);
            btnQaNewAssessment.Width = btnW;
            btnQaSearchOwner.Location = new Point(18, 96);
            btnQaSearchOwner.Width = btnW;
            btnQaPropertyRegister.Location = new Point(18, 140);
            btnQaPropertyRegister.Width = btnW;
            btnQaReports.Location = new Point(18, 184);
            btnQaReports.Width = btnW;

            int revY = qaY + qaH + 16;
            int revH = 306;
            cardReviewQueue.Location = new Point(rightX, revY);
            cardReviewQueue.Size = new Size(rightW, revH);
            lblReviewBadge.Location = new Point(rightW - lblReviewBadge.Width - 18, 16);
            reviewListPanel.Width = rightW - 36;
            Label lblOpenQueue = (Label)cardReviewQueue.Tag;
            lblOpenQueue.Location = new Point(18, revH - 28);

            int actY = revY + revH + 16;
            int actH = Math.Max(238, (alertY + alertH) - actY);
            cardActivity.Location = new Point(rightX, actY);
            cardActivity.Size = new Size(rightW, actH);
            activityListPanel.Width = rightW - 36;
            Label lblViewAct = (Label)cardActivity.Tag;
            lblViewAct.Location = new Point(18, actH - 28);

            canvas.Height = Math.Max(alertBanner.Bottom, cardActivity.Bottom) + 24;
        }
    }
}
