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
    public class CollectorDashboardView : UserControl
    {
        private readonly EmployeeSession session;
        private readonly DashboardRepository repository;
        private CollectorDashboardData data;

        private string activeNavTab = "Dashboard";
        private string selectedCategoryFilter = "All categories";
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
        private PillButton btnNewCollectionHeader;

        // Banner
        private RoundedPanel bannerPanel;

        // KPI Cards
        private RoundedPanel cardKpi1;
        private RoundedPanel cardKpi2;
        private RoundedPanel cardKpi3;
        private Label lblKpi1Val;
        private Label lblKpi1Sub;
        private Label lblKpi2Val;
        private Label lblKpi3Val;
        private Label lblKpi3Sub;

        // Trend & Category Cards
        private RoundedPanel cardTrend;
        private Label lblTrendSub;
        private SegmentedToggle trendToggle;
        private BarChartControl trendChart;

        private RoundedPanel cardCategory;
        private Label lblCatSub;
        private BreakdownProgressControl categoryBars;

        // Table Card
        private RoundedPanel cardTable;
        private SearchBoxPanel searchBox;
        private ComboBox cboCategory;
        private DashboardTableControl txTable;
        private Label lblTableCount;
        private Panel paginationPanel;

        // Bottom Alert Banner
        private RoundedPanel alertBanner;
        private Label lblAlertTitle;

        // Right Sidebar Cards
        private RoundedPanel cardQuickActions;
        private PillButton btnQaNewCollection;
        private PillButton btnQaSearchTaxpayer;
        private PillButton btnQaOrInventory;
        private PillButton btnQaGenerateReport;

        private RoundedPanel cardOrInventory;
        private Panel orProgressBar;
        private Label lblOrRange;
        private Label lblOrIssued;
        private Label lblOrAvailable;
        private Label lblNextOrValue;

        private RoundedPanel cardActivity;
        private Panel activityListPanel;

        public CollectorDashboardView(EmployeeSession session, DashboardRepository repository)
        {
            this.session = session;
            this.repository = repository;
            DoubleBuffered = true;
            BackColor = VaultifyTheme.PageBg;
            AutoScroll = true;

            data = repository.LoadCollectorDashboard(session);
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
            cardCategory.Visible = visible;
            cardTable.Visible = visible;
            alertBanner.Visible = visible;
            cardQuickActions.Visible = visible;
            cardOrInventory.Visible = visible;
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
                Text = "My collection dashboard",
                Font = new Font("Segoe UI", 18.5f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                AutoSize = true
            };
            lblPageSubtitle = new Label
            {
                Text = "Manage today's payments, taxpayers, and official receipts.",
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
            btnNewCollectionHeader = new PillButton
            {
                Text = "+  New collection",
                Style = PillButtonStyle.PrimaryTeal,
                Size = new Size(142, 36),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            btnNewCollectionHeader.Click += (s, e) => OpenNewCollectionDialog();

            canvas.Controls.AddRange(new Control[] { lblPageTitle, lblPageSubtitle, btnDatePill, btnNewCollectionHeader });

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

                    int rightShieldX = bannerPanel.Width - 332;
                    if (rightShieldX > 360)
                    {
                        VectorIcons.DrawIcon(e.Graphics, "shield", new Rectangle(rightShieldX, (bannerPanel.Height - 16) / 2, 16, 16), VaultifyTheme.PrimaryTeal);
                        TextRenderer.DrawText(e.Graphics, "Role: Collection user", bf, new Point(rightShieldX + 22, 12), VaultifyTheme.TextPrimary);
                        using (Pen p = new Pen(VaultifyTheme.BannerMintBorder, 1f))
                        {
                            e.Graphics.DrawLine(p, rightShieldX + 150, 11, rightShieldX + 150, bannerPanel.Height - 11);
                        }
                        TextRenderer.DrawText(e.Graphics, "Your assigned collections only", rf, new Point(rightShieldX + 160, 12), VaultifyTheme.TextMuted);
                    }
                }
            };
            canvas.Controls.Add(bannerPanel);

            // KPI Cards
            cardKpi1 = CreateKpiCard(true, "My collections today", "wallet", out lblKpi1Val, out lblKpi1Sub);
            cardKpi2 = CreateKpiCard(false, "Receipts issued", "receipt", out lblKpi2Val, out _);
            cardKpi3 = CreateKpiCard(false, "OR numbers available", "receipt", out lblKpi3Val, out lblKpi3Sub);
            canvas.Controls.AddRange(new Control[] { cardKpi1, cardKpi2, cardKpi3 });

            // Trend Card
            cardTrend = new RoundedPanel { FillColor = Color.White, BorderColor = VaultifyTheme.CardBorder, CornerRadius = 12 };
            Label lblTrendTitle = new Label
            {
                Text = "My collection trend",
                Font = new Font("Segoe UI", 10.75f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(18, 16),
                AutoSize = true
            };
            lblTrendSub = new Label
            {
                Text = "Your collections over the last 7 days",
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = VaultifyTheme.TextMuted,
                Location = new Point(18, 42),
                AutoSize = true
            };
            trendToggle = new SegmentedToggle
            {
                Items = new[] { "Daily", "Weekly", "Monthly" },
                SelectedIndex = 0,
                Size = new Size(168, 28)
            };
            trendToggle.SelectedIndexChanged += (s, e) => UpdateTrendChart();

            trendChart = new BarChartControl
            {
                YPrefix = "₱",
                FormatAsCurrencyK = true,
                YMin = 0m,
                YMax = 30000m,
                YSteps = 3
            };
            cardTrend.Controls.AddRange(new Control[] { lblTrendTitle, lblTrendSub, trendToggle, trendChart });
            canvas.Controls.Add(cardTrend);

            // Category Breakdown Card
            cardCategory = new RoundedPanel { FillColor = Color.White, BorderColor = VaultifyTheme.CardBorder, CornerRadius = 12 };
            Label lblCatTitle = new Label
            {
                Text = "Today by category",
                Font = new Font("Segoe UI", 10.75f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(18, 16),
                AutoSize = true
            };
            lblCatSub = new Label
            {
                Text = "18 receipts · All amounts in PHP",
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = VaultifyTheme.TextMuted,
                Location = new Point(18, 42),
                AutoSize = true
            };
            categoryBars = new BreakdownProgressControl();
            cardCategory.Controls.AddRange(new Control[] { lblCatTitle, lblCatSub, categoryBars });
            canvas.Controls.Add(cardCategory);

            // Recent Transactions Table Card
            cardTable = new RoundedPanel { FillColor = Color.White, BorderColor = VaultifyTheme.CardBorder, CornerRadius = 12 };
            Label lblTableTitle = new Label
            {
                Text = "My recent transactions",
                Font = new Font("Segoe UI", 10.75f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(18, 16),
                AutoSize = true
            };
            Label lblViewAllTx = new Label
            {
                Text = "View all transactions →",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = VaultifyTheme.PrimaryTeal,
                Cursor = Cursors.Hand,
                AutoSize = true
            };
            lblViewAllTx.Click += (s, e) => RequestNavTabChange?.Invoke("Collections");

            searchBox = new SearchBoxPanel
            {
                Placeholder = "Search taxpayer or OR number"
            };
            searchBox.SearchTextChanged += (s, e) =>
            {
                searchQuery = searchBox.SearchText;
                currentPage = 1;
                RefreshTransactionTable();
            };

            cboCategory = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 8.75f),
                Width = 152
            };
            cboCategory.Items.AddRange(new object[]
            {
                "All categories",
                "Real Property Tax",
                "Cedula",
                "Local / General Fund",
                "KNS collection"
            });
            cboCategory.SelectedIndex = 0;
            cboCategory.SelectedIndexChanged += (s, e) =>
            {
                selectedCategoryFilter = cboCategory.SelectedItem.ToString();
                currentPage = 1;
                RefreshTransactionTable();
            };

            txTable = new DashboardTableControl
            {
                Columns = new List<TableColumnDef>
                {
                    new TableColumnDef { Header = "Official receipt", Weight = 1.15f },
                    new TableColumnDef { Header = "Taxpayer", Weight = 1.30f, IsBold = true },
                    new TableColumnDef { Header = "Fund", Weight = 1.35f },
                    new TableColumnDef { Header = "Category", Weight = 1.55f },
                    new TableColumnDef { Header = "Amount", Weight = 1.05f, RightAlign = true, IsBold = true },
                    new TableColumnDef { Header = "Time", Weight = 0.85f, RightAlign = true },
                    new TableColumnDef { Header = "Status", Weight = 0.95f, IsStatusPill = true }
                },
                HeaderHeight = 32,
                RowHeight = 40
            };
            txTable.RowClicked += (s, row) =>
            {
                if (row?.Tag is CollectorTransactionItem tx)
                {
                    using (var details = new PaymentDetailsDialog(tx, session))
                    {
                        details.ShowDialog(FindForm());
                    }
                }
            };

            lblTableCount = new Label
            {
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = VaultifyTheme.TextMuted,
                AutoSize = true
            };
            paginationPanel = new Panel { Height = 26, Width = 110, BackColor = Color.White };

            cardTable.Controls.AddRange(new Control[] { lblTableTitle, lblViewAllTx, searchBox, cboCategory, txTable, lblTableCount, paginationPanel });
            cardTable.Tag = lblViewAllTx;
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
                Text = "7 taxpayers may need follow-up",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(44, 10),
                AutoSize = true
            };
            Label lblAlertSub = new Label
            {
                Text = "No recorded payment in 12+ months · Flagged for review, not a final status.",
                Font = new Font("Segoe UI", 8f),
                ForeColor = VaultifyTheme.TextSecondary,
                Location = new Point(44, 29),
                AutoSize = true
            };
            Label lblAlertLink = new Label
            {
                Text = "View list →",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = VaultifyTheme.PrimaryTeal,
                Cursor = Cursors.Hand,
                AutoSize = true
            };
            lblAlertLink.Click += (s, e) => RequestNavTabChange?.Invoke("Taxpayers");
            alertBanner.Paint += (s, e) =>
            {
                VectorIcons.DrawIcon(e.Graphics, "warning", new Rectangle(16, (alertBanner.Height - 16) / 2, 16, 16), VaultifyTheme.AmberText);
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
            btnQaNewCollection = new PillButton
            {
                Text = "+  New collection",
                Style = PillButtonStyle.PrimaryTeal,
                TextAlign = ContentAlignment.MiddleLeft,
                TrailingText = "→",
                Height = 38
            };
            btnQaNewCollection.Click += (s, e) => OpenNewCollectionDialog();

            btnQaSearchTaxpayer = new PillButton
            {
                Text = "Search taxpayer",
                Style = PillButtonStyle.Outlined,
                LeadingIcon = "search",
                TextAlign = ContentAlignment.MiddleLeft,
                TrailingText = "→",
                Height = 36,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular)
            };
            btnQaSearchTaxpayer.Click += (s, e) => searchBox.FocusInput();

            btnQaOrInventory = new PillButton
            {
                Text = "View OR inventory",
                Style = PillButtonStyle.Outlined,
                LeadingIcon = "receipt",
                TextAlign = ContentAlignment.MiddleLeft,
                TrailingText = "→",
                Height = 36,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular)
            };
            btnQaOrInventory.Click += (s, e) => RequestNavTabChange?.Invoke("OR inventory");

            btnQaGenerateReport = new PillButton
            {
                Text = "Generate my report",
                Style = PillButtonStyle.Outlined,
                LeadingIcon = "report",
                TextAlign = ContentAlignment.MiddleLeft,
                TrailingText = "→",
                Height = 36,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular)
            };
            btnQaGenerateReport.Click += (s, e) => RequestNavTabChange?.Invoke("My reports");

            Label lblQaNote = new Label
            {
                Text = "Reports available daily, weekly, or monthly.",
                Font = new Font("Segoe UI", 7.75f),
                ForeColor = VaultifyTheme.TextMuted,
                AutoSize = true
            };
            cardQuickActions.Controls.AddRange(new Control[] { lblQaTitle, btnQaNewCollection, btnQaSearchTaxpayer, btnQaOrInventory, btnQaGenerateReport, lblQaNote });
            cardQuickActions.Tag = lblQaNote;
            canvas.Controls.Add(cardQuickActions);

            // Right Sidebar 2: My OR inventory
            cardOrInventory = new RoundedPanel { FillColor = Color.White, BorderColor = VaultifyTheme.CardBorder, CornerRadius = 12 };
            Label lblOrTitle = new Label
            {
                Text = "My OR inventory",
                Font = new Font("Segoe UI", 10.75f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(18, 16),
                AutoSize = true
            };
            cardOrInventory.Paint += (s, e) =>
            {
                VectorIcons.DrawIcon(e.Graphics, "receipt", new Rectangle(cardOrInventory.Width - 34, 18, 16, 16), VaultifyTheme.PrimaryTeal);
            };
            Label lblAssignedBooklet = new Label
            {
                Text = "ASSIGNED BOOKLET",
                Font = new Font("Segoe UI", 7.25f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextMuted,
                Location = new Point(18, 48),
                AutoSize = true
            };
            lblOrRange = new Label
            {
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(18, 65),
                AutoSize = true
            };
            lblOrIssued = new Label
            {
                Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(18, 96),
                AutoSize = true
            };
            Label lblIssuedCap = new Label
            {
                Text = "Issued",
                Font = new Font("Segoe UI", 8f),
                ForeColor = VaultifyTheme.TextMuted,
                Location = new Point(18, 123),
                AutoSize = true
            };
            lblOrAvailable = new Label
            {
                Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                AutoSize = true
            };
            Label lblAvailCap = new Label
            {
                Text = "Available",
                Font = new Font("Segoe UI", 8f),
                ForeColor = VaultifyTheme.TextMuted,
                AutoSize = true
            };
            orProgressBar = new Panel { Height = 6, BackColor = Color.White };
            orProgressBar.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle tr = new Rectangle(0, 0, orProgressBar.Width, 6);
                using (GraphicsPath tp = VaultifyTheme.CreateRoundRectPath(tr, 3))
                using (Brush tb = new SolidBrush(VaultifyTheme.TrackBg))
                {
                    e.Graphics.FillPath(tb, tp);
                }
                int total = Math.Max(1, data.OrInventory.IssuedCount + data.OrInventory.AvailableCount);
                double ratio = (double)data.OrInventory.IssuedCount / total;
                int fw = Math.Max(8, (int)(orProgressBar.Width * ratio));
                using (GraphicsPath fp = VaultifyTheme.CreateRoundRectPath(new Rectangle(0, 0, fw, 6), 3))
                using (Brush fb = new SolidBrush(VaultifyTheme.PrimaryTeal))
                {
                    e.Graphics.FillPath(fb, fp);
                }
            };

            RoundedPanel nextOrBox = new RoundedPanel
            {
                FillColor = Color.FromArgb(244, 248, 248),
                BorderColor = Color.Transparent,
                CornerRadius = 8,
                Height = 32
            };
            Label lblNextOrKey = new Label
            {
                Text = "Next OR",
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = VaultifyTheme.TextSecondary,
                Location = new Point(12, 8),
                AutoSize = true
            };
            lblNextOrValue = new Label
            {
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                ForeColor = VaultifyTheme.PrimaryTeal,
                AutoSize = true
            };
            nextOrBox.Controls.AddRange(new Control[] { lblNextOrKey, lblNextOrValue });

            cardOrInventory.Controls.AddRange(new Control[]
            {
                lblOrTitle, lblAssignedBooklet, lblOrRange,
                lblOrIssued, lblIssuedCap, lblOrAvailable, lblAvailCap,
                orProgressBar, nextOrBox
            });
            cardOrInventory.Tag = new Control[] { lblIssuedCap, lblAvailCap, nextOrBox };
            canvas.Controls.Add(cardOrInventory);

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
                Text = "View my activity →",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = VaultifyTheme.PrimaryTeal,
                Cursor = Cursors.Hand,
                AutoSize = true
            };
            lblViewAct.Click += (s, e) => RequestNavTabChange?.Invoke("My reports");
            cardActivity.Controls.AddRange(new Control[] { lblActTitle, activityListPanel, lblViewAct });
            cardActivity.Tag = lblViewAct;
            canvas.Controls.Add(cardActivity);

            // Sub-view container for secondary navbar tabs
            subViewContainer = new Panel
            {
                BackColor = VaultifyTheme.PageBg,
                Visible = false
            };
            canvas.Controls.Add(subViewContainer);
        }

        private RoundedPanel CreateKpiCard(bool isDarkHero, string title, string iconKind, out Label valLabel, out Label subLabel)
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

            subLabel = new Label
            {
                Text = title == "Receipts issued" ? "All transactions recorded today" : "",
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

            card.Controls.AddRange(new Control[] { lblTitle, valLabel, subLabel });
            return card;
        }

        private void BindData()
        {
            btnDatePill.Text = data.DisplayDate.ToString("MMM d, yyyy");
            lblKpi1Val.Text = "₱" + data.TotalCollectionsToday.ToString("N2");
            lblKpi1Sub.Text = "Across " + data.CategoriesCount + " collection categories";
            lblKpi2Val.Text = data.ReceiptsIssuedToday.ToString("N0");
            lblKpi3Val.Text = data.OrNumbersAvailable.ToString("N0");
            lblKpi3Sub.Text = "Next OR: " + data.NextOrNumber;

            UpdateTrendChart();

            lblCatSub.Text = data.ReceiptsIssuedToday + " receipts · All amounts in PHP";
            categoryBars.Items = data.CategoryBreakdown;

            lblAlertTitle.Text = data.FollowUpTaxpayersCount + " taxpayers may need follow-up";

            lblOrRange.Text = data.OrInventory.RangeText;
            lblOrIssued.Text = data.OrInventory.IssuedCount.ToString("N0");
            lblOrAvailable.Text = data.OrInventory.AvailableCount.ToString("N0");
            lblNextOrValue.Text = data.OrInventory.NextOrNumber;
            orProgressBar.Invalidate();

            RefreshTransactionTable();
            RenderActivityItems();
        }

        private void UpdateTrendChart()
        {
            if (trendToggle.SelectedIndex == 0)
            {
                lblTrendSub.Text = "Your collections over the last 7 days";
                trendChart.YMax = 30000m;
                trendChart.DataPoints = data.DailyTrend;
            }
            else if (trendToggle.SelectedIndex == 1)
            {
                lblTrendSub.Text = "Your collections over the last 6 weeks";
                trendChart.YMax = 150000m;
                trendChart.DataPoints = data.WeeklyTrend;
            }
            else
            {
                lblTrendSub.Text = "Your collections over the last 6 months";
                trendChart.YMax = 600000m;
                trendChart.DataPoints = data.MonthlyTrend;
            }
        }

        private void RefreshTransactionTable()
        {
            IEnumerable<CollectorTransactionItem> filtered = data.Transactions;

            if (!string.IsNullOrWhiteSpace(selectedCategoryFilter) && selectedCategoryFilter != "All categories")
            {
                filtered = filtered.Where(t => t.Category.Equals(selectedCategoryFilter, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(searchQuery))
            {
                string q = searchQuery.Trim().ToLowerInvariant();
                filtered = filtered.Where(t =>
                    (t.Taxpayer ?? "").ToLowerInvariant().Contains(q) ||
                    (t.OfficialReceipt ?? "").ToLowerInvariant().Contains(q) ||
                    (t.Category ?? "").ToLowerInvariant().Contains(q) ||
                    (t.FeeCategory ?? "").ToLowerInvariant().Contains(q));
            }

            List<CollectorTransactionItem> list = filtered.ToList();
            int totalFiltered = list.Count;
            int totalPages = Math.Max(1, (int)Math.Ceiling(totalFiltered / (double)PageSize));
            if (currentPage > totalPages) currentPage = totalPages;

            var pageItems = list.Skip((currentPage - 1) * PageSize).Take(PageSize).ToList();

            txTable.Rows = pageItems.Select(t => new TableRowData
            {
                Cells = new[]
                {
                    t.OfficialReceipt,
                    t.Taxpayer,
                    t.Category,
                    t.DisplayFeeCategory,
                    "₱" + t.Amount.ToString("N2"),
                    t.TimeText,
                    t.Status
                },
                Tag = t
            }).ToList();

            int totalLabelCount = Math.Max(data.ReceiptsIssuedToday, totalFiltered);
            lblTableCount.Text = $"Showing {pageItems.Count} of {totalLabelCount} transactions today";
            RenderPagination(totalPages);
        }

        private void RenderPagination(int totalPages)
        {
            paginationPanel.Controls.Clear();
            int x = 0;

            Button prev = CreatePageBtn("‹", currentPage > 1);
            prev.Location = new Point(x, 0);
            prev.Click += (s, e) => { if (currentPage > 1) { currentPage--; RefreshTransactionTable(); } };
            paginationPanel.Controls.Add(prev);
            x += 26;

            for (int p = 1; p <= Math.Min(totalPages, 3); p++)
            {
                int pageNo = p;
                Button pb = CreatePageBtn(p.ToString(), true, p == currentPage);
                pb.Location = new Point(x, 0);
                pb.Click += (s, e) => { currentPage = pageNo; RefreshTransactionTable(); };
                paginationPanel.Controls.Add(pb);
                x += 26;
            }

            Button next = CreatePageBtn("›", currentPage < totalPages);
            next.Location = new Point(x, 0);
            next.Click += (s, e) => { if (currentPage < totalPages) { currentPage++; RefreshTransactionTable(); } };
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

        private void OpenNewCollectionDialog()
        {
            var feeCategories = data.GeneralFundCategories != null && data.GeneralFundCategories.Count > 0
                ? data.GeneralFundCategories
                : repository.GetGeneralFundCategories();
            data.GeneralFundCategories = feeCategories;

            using (var dlg = new NewCollectionDialog(data.NextOrNumber, feeCategories))
            {
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK && dlg.CreatedTransaction != null)
                {
                    var tx = dlg.CreatedTransaction;
                    string err;
                    bool saved = repository.TrySaveCollection(session, tx, out err);
                    if (!saved && !string.IsNullOrWhiteSpace(err))
                    {
                        MessageBox.Show(
                            "Could not save collection to the database:\n\n" + err,
                            "Save Failed",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error
                        );
                        return;
                    }

                    data.Transactions.Insert(0, tx);
                    data.TotalCollectionsToday += tx.Amount;
                    data.ReceiptsIssuedToday += 1;
                    if (data.OrNumbersAvailable > 0) data.OrNumbersAvailable -= 1;
                    data.OrInventory.IssuedCount += 1;
                    if (data.OrInventory.AvailableCount > 0) data.OrInventory.AvailableCount -= 1;

                    UpdateCategoryBreakdownForNewTransaction(tx);

                    // Increment OR display cleanly if formatted
                    string[] parts = tx.OfficialReceipt.Split('-');
                    if (parts.Length == 2 && int.TryParse(parts[1], out int num))
                    {
                        string nextOr = parts[0] + "-" + (num + 1).ToString("D6");
                        data.NextOrNumber = nextOr;
                        data.OrInventory.NextOrNumber = nextOr;
                    }

                    var lastPoint = data.DailyTrend.LastOrDefault();
                    if (lastPoint != null)
                    {
                        lastPoint.Value += tx.Amount;
                        lastPoint.HighlightLabel = "₱" + (lastPoint.Value / 1000m).ToString("0.##") + "k";
                    }

                    string activitySub = "OR " + tx.OfficialReceipt
                        + (string.IsNullOrWhiteSpace(tx.FeeCategory) ? "" : " · " + tx.FeeCategory)
                        + " · ₱" + tx.Amount.ToString("N2");

                    data.RecentActivities.Insert(0, new ActivityEntry
                    {
                        Title = "Payment recorded",
                        Subtitle = activitySub,
                        TimeText = tx.TimeText,
                        IconKind = "receipt"
                    });

                    currentPage = 1;
                    BindData();
                }
            }
        }

        private void UpdateCategoryBreakdownForNewTransaction(CollectorTransactionItem tx)
        {
            if (data.CategoryBreakdown == null)
            {
                data.CategoryBreakdown = new List<BreakdownItem>();
            }

            string fundKey = tx.Category ?? "Local / General Fund";
            BreakdownItem match = data.CategoryBreakdown.FirstOrDefault(b =>
                b.Title.IndexOf(fundKey, StringComparison.OrdinalIgnoreCase) >= 0 ||
                (fundKey.IndexOf("Cedula", StringComparison.OrdinalIgnoreCase) >= 0 && b.Title.IndexOf("Cedula", StringComparison.OrdinalIgnoreCase) >= 0) ||
                (fundKey.IndexOf("KNS", StringComparison.OrdinalIgnoreCase) >= 0 && b.Title.IndexOf("KNS", StringComparison.OrdinalIgnoreCase) >= 0));

            if (match != null)
            {
                decimal currentAmt = 0m;
                string cleanAmt = (match.RightValueText ?? "").Replace("₱", "").Replace(",", "").Trim();
                decimal.TryParse(cleanAmt, out currentAmt);
                currentAmt += tx.Amount;

                int currentOrs = 0;
                string firstToken = (match.SubLabel ?? "0").Split(' ')[0];
                int.TryParse(firstToken, out currentOrs);
                currentOrs += 1;

                match.RightValueText = "₱" + currentAmt.ToString("N2");
                match.SubLabel = currentOrs + (currentOrs == 1 ? " OR" : " ORs");
            }
            else
            {
                data.CategoryBreakdown.Add(new BreakdownItem
                {
                    Title = fundKey,
                    RightValueText = "₱" + tx.Amount.ToString("N2"),
                    SubLabel = "1 OR",
                    Ratio = 0.5
                });
            }

            decimal maxVal = 1m;
            foreach (var b in data.CategoryBreakdown)
            {
                string clean = (b.RightValueText ?? "").Replace("₱", "").Replace(",", "").Trim();
                if (decimal.TryParse(clean, out decimal val) && val > maxVal)
                {
                    maxVal = val;
                }
            }

            foreach (var b in data.CategoryBreakdown)
            {
                string clean = (b.RightValueText ?? "").Replace("₱", "").Replace(",", "").Trim();
                if (decimal.TryParse(clean, out decimal val))
                {
                    b.Ratio = Math.Min(1.0, (double)(val / maxVal));
                }
            }
        }

        private void RenderSubView(string tabName)
        {
            int contentW = Math.Max(980, Math.Min(1260, ClientSize.Width - 56));
            subViewContainer.Width = contentW;
            subViewContainer.Controls.Clear();

            if (tabName == "My reports")
            {
                RenderReportsSubView();
                return;
            }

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

            if (tabName == "Collections")
            {
                desc.Text = "All official receipts and payments assigned to your counter. Click any row to view payment details and receipt.";
                fullTable.Columns = txTable.Columns;
                fullTable.Rows = data.Transactions.Select(t => new TableRowData
                {
                    Cells = new[] { t.OfficialReceipt, t.Taxpayer, t.Category, t.DisplayFeeCategory, "₱" + t.Amount.ToString("N2"), t.TimeText, t.Status },
                    Tag = t
                }).ToList();
                fullTable.RowClicked += (s, row) =>
                {
                    if (row?.Tag is CollectorTransactionItem tx)
                    {
                        using (var details = new PaymentDetailsDialog(tx, session))
                        {
                            details.ShowDialog(FindForm());
                        }
                    }
                };
            }
            else if (tabName == "Taxpayers")
            {
                desc.Text = "Taxpayer directory and accounts requiring 12+ month payment follow-up.";
                fullTable.Columns = new List<TableColumnDef>
                {
                    new TableColumnDef { Header = "Taxpayer", Weight = 1.5f, IsBold = true },
                    new TableColumnDef { Header = "Last OR", Weight = 1.1f },
                    new TableColumnDef { Header = "Fund", Weight = 1.35f },
                    new TableColumnDef { Header = "Category", Weight = 1.45f },
                    new TableColumnDef { Header = "Last Payment", Weight = 1.05f, RightAlign = true, IsBold = true },
                    new TableColumnDef { Header = "Status", Weight = 0.95f, IsStatusPill = true }
                };
                fullTable.Rows = data.Transactions.Select(t => new TableRowData
                {
                    Cells = new[] { t.Taxpayer, t.OfficialReceipt, t.Category, t.DisplayFeeCategory, "₱" + t.Amount.ToString("N2"), t.Status },
                    Tag = t
                }).ToList();
                fullTable.RowClicked += (s, row) =>
                {
                    if (row?.Tag is CollectorTransactionItem tx)
                    {
                        using (var details = new PaymentDetailsDialog(tx, session))
                        {
                            details.ShowDialog(FindForm());
                        }
                    }
                };
            }
            else if (tabName == "OR inventory")
            {
                desc.Text = $"Assigned Booklet: {data.OrInventory.RangeText} · Issued: {data.OrInventory.IssuedCount} · Available: {data.OrInventory.AvailableCount} · Next OR: {data.OrInventory.NextOrNumber}";
                fullTable.Columns = new List<TableColumnDef>
                {
                    new TableColumnDef { Header = "Booklet Range", Weight = 1.6f, IsBold = true },
                    new TableColumnDef { Header = "Issued ORs", Weight = 1.0f, RightAlign = true },
                    new TableColumnDef { Header = "Available ORs", Weight = 1.0f, RightAlign = true },
                    new TableColumnDef { Header = "Next OR Number", Weight = 1.3f, RightAlign = true },
                    new TableColumnDef { Header = "Status", Weight = 1.0f, IsStatusPill = true }
                };
                fullTable.Rows = new List<TableRowData>
                {
                    new TableRowData
                    {
                        Cells = new[]
                        {
                            data.OrInventory.RangeText,
                            data.OrInventory.IssuedCount.ToString(),
                            data.OrInventory.AvailableCount.ToString(),
                            data.OrInventory.NextOrNumber,
                            "Recorded"
                        }
                    }
                };
            }

            panel.Controls.AddRange(new Control[] { title, backBtn, desc, fullTable });
            subViewContainer.Controls.Add(panel);
        }

        private void RenderReportsSubView()
        {
            RoundedPanel panel = new RoundedPanel
            {
                FillColor = Color.White,
                BorderColor = VaultifyTheme.CardBorder,
                CornerRadius = 12,
                Dock = DockStyle.Top,
                Height = 640
            };

            Label title = new Label
            {
                Text = "My reports",
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(22, 18),
                AutoSize = true
            };

            Label desc = new Label
            {
                Text = "Collection summary by category and itemized official receipts. Click any receipt to view payment details.",
                Location = new Point(22, 46),
                Font = new Font("Segoe UI", 9f),
                ForeColor = VaultifyTheme.TextSecondary,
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

            Label lblFilter = new Label
            {
                Text = "Filter by category:",
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextSecondary,
                Location = new Point(22, 82),
                AutoSize = true
            };

            ComboBox cboReportCategory = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 8.75f),
                Location = new Point(142, 78),
                Width = 280,
                MaxDropDownItems = 12
            };
            cboReportCategory.Items.Add("All categories");
            cboReportCategory.Items.Add("Uncategorized (No category)");

            var knownCategories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var orderedCats = data.GeneralFundCategories != null && data.GeneralFundCategories.Count > 0
                ? data.GeneralFundCategories
                : repository.GetGeneralFundCategories();

            foreach (string cat in orderedCats)
            {
                if (knownCategories.Add(cat))
                {
                    cboReportCategory.Items.Add(cat);
                }
            }
            foreach (var tx in data.Transactions)
            {
                if (!string.IsNullOrWhiteSpace(tx.FeeCategory) && knownCategories.Add(tx.FeeCategory))
                {
                    cboReportCategory.Items.Add(tx.FeeCategory);
                }
            }
            cboReportCategory.SelectedIndex = 0;

            Label lblSummary = new Label
            {
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                ForeColor = VaultifyTheme.PrimaryTeal,
                Location = new Point(440, 81),
                Size = new Size(panel.Width - 462, 22),
                TextAlign = ContentAlignment.MiddleRight,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            Label lblTotalsHeading = new Label
            {
                Text = "Total collected per category",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(22, 118),
                AutoSize = true
            };

            DashboardTableControl categoryTotalsTable = new DashboardTableControl
            {
                Location = new Point(22, 142),
                Size = new Size(panel.Width - 44, 186),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                HeaderHeight = 30,
                RowHeight = 34,
                Columns = new List<TableColumnDef>
                {
                    new TableColumnDef { Header = "Category", Weight = 2.2f, IsBold = true },
                    new TableColumnDef { Header = "Receipts", Weight = 0.8f, RightAlign = true },
                    new TableColumnDef { Header = "Total collected", Weight = 1.2f, RightAlign = true, IsBold = true }
                }
            };

            Label lblItemsHeading = new Label
            {
                Text = "Receipts & payment records",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(22, 344),
                AutoSize = true
            };

            DashboardTableControl reportTxTable = new DashboardTableControl
            {
                Location = new Point(22, 368),
                Size = new Size(panel.Width - 44, 248),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
                HeaderHeight = 30,
                RowHeight = 36,
                Columns = txTable.Columns
            };

            reportTxTable.RowClicked += (s, row) =>
            {
                if (row?.Tag is CollectorTransactionItem tx)
                {
                    using (var details = new PaymentDetailsDialog(tx, session))
                    {
                        details.ShowDialog(FindForm());
                    }
                }
            };

            Action refreshReport = () =>
            {
                string selected = cboReportCategory.SelectedItem != null
                    ? cboReportCategory.SelectedItem.ToString()
                    : "All categories";

                IEnumerable<CollectorTransactionItem> filtered = data.Transactions;
                if (selected == "Uncategorized (No category)")
                {
                    filtered = filtered.Where(t => string.IsNullOrWhiteSpace(t.FeeCategory));
                }
                else if (selected != "All categories")
                {
                    filtered = filtered.Where(t => string.Equals(t.FeeCategory, selected, StringComparison.OrdinalIgnoreCase));
                }

                List<CollectorTransactionItem> list = filtered.ToList();
                decimal grandTotal = list.Sum(t => t.Amount);
                lblSummary.Text = $"Total collected: ₱{grandTotal:N2} · {list.Count} {(list.Count == 1 ? "receipt" : "receipts")}";

                var grouped = list
                    .GroupBy(t => string.IsNullOrWhiteSpace(t.FeeCategory) ? "Uncategorized (No category)" : t.FeeCategory)
                    .Select(g => new
                    {
                        Category = g.Key,
                        Count = g.Count(),
                        Total = g.Sum(x => x.Amount)
                    })
                    .OrderByDescending(g => g.Total)
                    .ThenBy(g => g.Category)
                    .ToList();

                categoryTotalsTable.Rows = grouped.Select(g => new TableRowData
                {
                    Cells = new[]
                    {
                        g.Category,
                        g.Count.ToString(),
                        "₱" + g.Total.ToString("N2")
                    }
                }).ToList();

                reportTxTable.Rows = list.Select(t => new TableRowData
                {
                    Cells = new[]
                    {
                        t.OfficialReceipt,
                        t.Taxpayer,
                        t.Category,
                        t.DisplayFeeCategory,
                        "₱" + t.Amount.ToString("N2"),
                        t.TimeText,
                        t.Status
                    },
                    Tag = t
                }).ToList();
            };

            cboReportCategory.SelectedIndexChanged += (s, e) => refreshReport();
            refreshReport();

            panel.Controls.AddRange(new Control[]
            {
                title, desc, backBtn,
                lblFilter, cboReportCategory, lblSummary,
                lblTotalsHeading, categoryTotalsTable,
                lblItemsHeading, reportTxTable
            });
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
            btnNewCollectionHeader.Location = new Point(contentW - btnNewCollectionHeader.Width, 8);
            btnDatePill.Location = new Point(btnNewCollectionHeader.Left - btnDatePill.Width - 10, 8);

            if (activeNavTab != "Dashboard")
            {
                subViewContainer.Location = new Point(0, 74);
                subViewContainer.Width = contentW;
                subViewContainer.Height = activeNavTab == "My reports" ? 650 : 580;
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

            // Left Row 2: Trend & Category
            int chartY = kpiY + kpiH + 16;
            int chartH = 252;
            int trendW = (int)(leftW * 0.51);
            int catW = leftW - trendW - kpiGap;

            cardTrend.Location = new Point(0, chartY);
            cardTrend.Size = new Size(trendW, chartH);
            trendToggle.Location = new Point(trendW - trendToggle.Width - 18, 16);
            trendChart.Location = new Point(14, 72);
            trendChart.Size = new Size(trendW - 28, chartH - 86);

            cardCategory.Location = new Point(trendW + kpiGap, chartY);
            cardCategory.Size = new Size(catW, chartH);
            categoryBars.Location = new Point(18, 72);
            categoryBars.Size = new Size(catW - 36, chartH - 88);

            // Left Row 3: Recent Transactions Table
            int tableY = chartY + chartH + 16;
            int tableH = 326;
            cardTable.Location = new Point(0, tableY);
            cardTable.Size = new Size(leftW, tableH);

            Label lblViewAllTx = (Label)cardTable.Tag;
            lblViewAllTx.Location = new Point(leftW - lblViewAllTx.Width - 18, 19);

            cboCategory.Location = new Point(leftW - cboCategory.Width - 18, 52);
            searchBox.Location = new Point(18, 50);
            searchBox.Width = cboCategory.Left - 30;

            txTable.Location = new Point(18, 96);
            txTable.Size = new Size(leftW - 36, 196);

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
            int qaH = 264;
            cardQuickActions.Location = new Point(rightX, qaY);
            cardQuickActions.Size = new Size(rightW, qaH);
            int btnW = rightW - 36;
            btnQaNewCollection.Location = new Point(18, 50);
            btnQaNewCollection.Width = btnW;
            btnQaSearchTaxpayer.Location = new Point(18, 96);
            btnQaSearchTaxpayer.Width = btnW;
            btnQaOrInventory.Location = new Point(18, 140);
            btnQaOrInventory.Width = btnW;
            btnQaGenerateReport.Location = new Point(18, 184);
            btnQaGenerateReport.Width = btnW;
            Label lblQaNote = (Label)cardQuickActions.Tag;
            lblQaNote.Location = new Point(18, 232);

            int orY = qaY + qaH + 16;
            int orH = 228;
            cardOrInventory.Location = new Point(rightX, orY);
            cardOrInventory.Size = new Size(rightW, orH);
            Control[] orControls = (Control[])cardOrInventory.Tag;
            lblOrAvailable.Location = new Point(rightW / 2 + 6, 96);
            orControls[1].Location = new Point(rightW / 2 + 6, 123);
            orProgressBar.Location = new Point(18, 152);
            orProgressBar.Width = rightW - 36;
            RoundedPanel nextOrBox = (RoundedPanel)orControls[2];
            nextOrBox.Location = new Point(18, 174);
            nextOrBox.Width = rightW - 36;
            lblNextOrValue.Location = new Point(nextOrBox.Width - lblNextOrValue.Width - 12, 8);

            int actY = orY + orH + 16;
            int actH = Math.Max(246, (alertY + alertH) - actY);
            cardActivity.Location = new Point(rightX, actY);
            cardActivity.Size = new Size(rightW, actH);
            activityListPanel.Width = rightW - 36;
            Label lblViewAct = (Label)cardActivity.Tag;
            lblViewAct.Location = new Point(18, actH - 30);

            canvas.Height = Math.Max(alertBanner.Bottom, cardActivity.Bottom) + 24;
        }
    }
}
