using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using WindowsFormsApp1.Controls;
using WindowsFormsApp1.Models;
using WindowsFormsApp1.Services;

namespace WindowsFormsApp1.Views
{
    public class SupervisorDashboardView : UserControl
    {
        private readonly EmployeeSession session;
        private readonly DashboardRepository repository;
        private SupervisorDashboardData data;

        private string activeNavTab = "Dashboard";
        private string activeSubFilter = "";

        public event Action<string> RequestNavTabChange;

        private Panel canvas;
        private Panel subViewContainer;

        // Header
        private Label lblPageTitle;
        private Label lblPageSubtitle;
        private PillButton btnPeriodPill;
        private PillButton btnOpenReports;

        // Banner
        private RoundedPanel bannerPanel;

        // 4 KPI Cards
        private RoundedPanel cardKpi1;
        private RoundedPanel cardKpi2;
        private RoundedPanel cardKpi3;
        private RoundedPanel cardKpi4;
        private Label lblKpi1Val;
        private Label lblKpi2Val;
        private Label lblKpi3Val;
        private Label lblKpi4Val;
        private Label lblKpi4Sub;

        // Middle Row
        private RoundedPanel cardFunds;
        private Label lblFundBadge;
        private BreakdownProgressControl fundBars;

        private RoundedPanel cardReview;
        private Label lblReviewBadge;
        private Panel reviewRowAssessments;
        private Panel reviewRowExceptions;
        private Panel reviewDivider;
        private Label lblOpenReviewQueue;

        // All Functions Section
        private Label lblFunctionsHeading;
        private Label lblFunctionsSub;
        private readonly List<FunctionCardHolder> functionCards = new List<FunctionCardHolder>();

        // Recent System Activity Card
        private RoundedPanel cardActivity;
        private Label lblActivityTitle;
        private Label lblViewAuditLog;
        private DashboardTableControl activityTable;

        private class FunctionCardHolder
        {
            public RoundedPanel Card;
            public FunctionTileButton[] Tiles;
        }

        private class FunctionTileButton : Control
        {
            private bool hovered;
            private bool pressed;

            public FunctionTileButton()
            {
                DoubleBuffered = true;
                SetStyle(
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.UserPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.ResizeRedraw,
                    true
                );
                Cursor = Cursors.Hand;
                BackColor = Color.White;
                Font = new Font("Segoe UI", 8.25f, FontStyle.Regular);
            }

            protected override void OnMouseEnter(EventArgs e)
            {
                base.OnMouseEnter(e);
                hovered = true;
                Invalidate();
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                hovered = false;
                pressed = false;
                Invalidate();
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                pressed = true;
                Invalidate();
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                base.OnMouseUp(e);
                pressed = false;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.Clear(Color.White);

                Color fill = pressed
                    ? Color.FromArgb(215, 232, 229)
                    : (hovered ? Color.FromArgb(230, 242, 240) : Color.FromArgb(243, 248, 248));
                Color border = hovered
                    ? Color.FromArgb(204, 228, 223)
                    : Color.FromArgb(234, 242, 241);

                Rectangle rect = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
                using (GraphicsPath path = VaultifyTheme.CreateRoundRectPath(rect, 7))
                using (Brush b = new SolidBrush(fill))
                using (Pen p = new Pen(border, 1f))
                {
                    e.Graphics.FillPath(b, path);
                    e.Graphics.DrawPath(p, path);
                }

                Rectangle textRect = new Rectangle(12, 0, Math.Max(20, Width - 34), Height);
                TextRenderer.DrawText(
                    e.Graphics,
                    Text,
                    Font,
                    textRect,
                    VaultifyTheme.TextPrimary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix
                );

                using (Font chevFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
                {
                    TextRenderer.DrawText(
                        e.Graphics,
                        "›",
                        chevFont,
                        new Rectangle(Width - 24, -1, 16, Height),
                        VaultifyTheme.PrimaryTeal,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                    );
                }
            }
        }

        public SupervisorDashboardView(EmployeeSession session, DashboardRepository repository)
        {
            this.session = session;
            this.repository = repository;

            DoubleBuffered = true;
            BackColor = Color.White;
            AutoScroll = true;

            data = repository.LoadSupervisorDashboard(session);
            BuildUi();
            BindData();
            Resize += (s, e) => LayoutDashboard();
        }

        public bool IsUsingSampleData => data != null && data.UsingSampleData;

        public void SetActiveNavTab(string tabName)
        {
            SetActiveNavTab(tabName, "");
        }

        public void SetActiveNavTab(string tabName, string filter)
        {
            activeNavTab = string.IsNullOrWhiteSpace(tabName) ? "Dashboard" : tabName;
            activeSubFilter = filter ?? "";

            if (activeNavTab == "Dashboard")
            {
                subViewContainer.Visible = false;
                SetMainDashboardVisibility(true);
                LayoutDashboard();
            }
            else
            {
                SetMainDashboardVisibility(false);
                RenderSubView(activeNavTab, activeSubFilter);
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
            cardKpi4.Visible = visible;
            cardFunds.Visible = visible;
            cardReview.Visible = visible;
            lblFunctionsHeading.Visible = visible;
            lblFunctionsSub.Visible = visible;
            foreach (var holder in functionCards)
            {
                holder.Card.Visible = visible;
            }
            cardActivity.Visible = visible;
        }

        private void BuildUi()
        {
            canvas = new Panel
            {
                BackColor = Color.White,
                Location = new Point(0, 0)
            };
            Controls.Add(canvas);

            // Header
            lblPageTitle = new Label
            {
                Text = "Supervisor dashboard",
                Font = new Font("Segoe UI", 19.5f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                BackColor = Color.White,
                AutoSize = true
            };
            lblPageSubtitle = new Label
            {
                Text = "Oversee municipal collections, property assessments, and system administration.",
                Font = new Font("Segoe UI", 9.25f),
                ForeColor = VaultifyTheme.TextSecondary,
                BackColor = Color.White,
                AutoSize = true
            };
            btnPeriodPill = new PillButton
            {
                Text = data.PeriodLabel,
                Style = PillButtonStyle.Outlined,
                LeadingIcon = "calendar",
                Size = new Size(138, 36),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold)
            };
            btnPeriodPill.Click += (s, e) =>
            {
                MessageBox.Show(
                    "Currently viewing fiscal/assessment period " + data.PeriodLabel + " (Month to date).",
                    "Reporting Period",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            };
            btnOpenReports = new PillButton
            {
                Text = "Open reports",
                Style = PillButtonStyle.PrimaryTeal,
                LeadingIcon = "report",
                Size = new Size(134, 36),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold)
            };
            btnOpenReports.Click += (s, e) => NavigateTo("Reports", "");

            canvas.Controls.AddRange(new Control[] { lblPageTitle, lblPageSubtitle, btnPeriodPill, btnOpenReports });

            // Session status banner
            bannerPanel = new RoundedPanel
            {
                FillColor = VaultifyTheme.BannerMintBg,
                BorderColor = VaultifyTheme.BannerMintBorder,
                CornerRadius = 8
            };
            bannerPanel.Paint += (s, e) =>
            {
                VectorIcons.DrawIcon(e.Graphics, "shield", new Rectangle(16, (bannerPanel.Height - 16) / 2, 16, 16), VaultifyTheme.PrimaryTeal);

                using (Font boldFont = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                using (Font regFont = new Font("Segoe UI", 8.5f, FontStyle.Regular))
                {
                    string statusText = session.IsBiometricSession
                        ? "Biometric session active"
                        : "Authenticated session active";
                    Size statusSize = TextRenderer.MeasureText(e.Graphics, statusText, boldFont);
                    TextRenderer.DrawText(e.Graphics, statusText, boldFont, new Rectangle(40, 0, statusSize.Width + 6, bannerPanel.Height), VaultifyTheme.PrimaryTeal, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

                    string backupText = "Username/password backup available";
                    TextRenderer.DrawText(e.Graphics, backupText, regFont, new Rectangle(48 + statusSize.Width, 0, 260, bannerPanel.Height), VaultifyTheme.TextSecondary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

                    string rightMod = "All modules";
                    string rightSep = "  ·  ";
                    string rightRole = "Supervisor / Sys Admin";

                    int modW = TextRenderer.MeasureText(e.Graphics, rightMod, boldFont).Width;
                    int sepW = TextRenderer.MeasureText(e.Graphics, rightSep, regFont).Width;
                    int roleW = TextRenderer.MeasureText(e.Graphics, rightRole, boldFont).Width;

                    int rightEnd = bannerPanel.Width - 18;
                    if (rightEnd - (modW + sepW + roleW) > 400)
                    {
                        TextRenderer.DrawText(e.Graphics, rightMod, boldFont, new Rectangle(rightEnd - modW, 0, modW + 2, bannerPanel.Height), VaultifyTheme.PrimaryTeal, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                        TextRenderer.DrawText(e.Graphics, rightSep, regFont, new Rectangle(rightEnd - modW - sepW, 0, sepW + 2, bannerPanel.Height), VaultifyTheme.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                        TextRenderer.DrawText(e.Graphics, rightRole, boldFont, new Rectangle(rightEnd - modW - sepW - roleW, 0, roleW + 2, bannerPanel.Height), VaultifyTheme.TextPrimary, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                    }
                }
            };
            canvas.Controls.Add(bannerPanel);

            // 4 KPI Cards
            cardKpi1 = CreateKpiCard(true, "Total collections", "Month to date · all four funds", out lblKpi1Val, out _);
            cardKpi2 = CreateKpiCard(false, "Taxpayer records", "Across all collection modules", out lblKpi2Val, out _);
            cardKpi3 = CreateKpiCard(false, "Properties assessed", "Property assessment register", out lblKpi3Val, out _);
            cardKpi4 = CreateKpiCard(false, "Items for review", "23 assessments · 5 collection exceptions", out lblKpi4Val, out lblKpi4Sub);
            canvas.Controls.AddRange(new Control[] { cardKpi1, cardKpi2, cardKpi3, cardKpi4 });

            // Middle Left: Collections by fund
            cardFunds = new RoundedPanel
            {
                FillColor = Color.White,
                BorderColor = VaultifyTheme.CardBorder,
                CornerRadius = 12
            };
            Label lblFundsTitle = new Label
            {
                Text = "Collections by fund",
                Font = new Font("Segoe UI", 11.25f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                BackColor = Color.White,
                Location = new Point(18, 16),
                AutoSize = true
            };
            lblFundBadge = new Label
            {
                Text = "Month to date",
                Font = new Font("Segoe UI", 7.75f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextSecondary,
                BackColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(92, 24)
            };
            lblFundBadge.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.Clear(Color.White);
                using (GraphicsPath bp = VaultifyTheme.CreateRoundRectPath(new Rectangle(0, 0, lblFundBadge.Width - 1, lblFundBadge.Height - 1), 6))
                using (Brush bb = new SolidBrush(Color.FromArgb(241, 245, 246)))
                {
                    e.Graphics.FillPath(bb, bp);
                }
                TextRenderer.DrawText(e.Graphics, lblFundBadge.Text, lblFundBadge.Font, new Rectangle(0, 0, lblFundBadge.Width, lblFundBadge.Height), lblFundBadge.ForeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };
            Label lblFundsSub = new Label
            {
                Text = "Posted payments across all municipal collection modules.",
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = VaultifyTheme.TextMuted,
                BackColor = Color.White,
                Location = new Point(18, 44),
                AutoSize = true
            };
            fundBars = new BreakdownProgressControl
            {
                BackColor = Color.White
            };
            cardFunds.Controls.AddRange(new Control[] { lblFundsTitle, lblFundBadge, lblFundsSub, fundBars });
            canvas.Controls.Add(cardFunds);

            // Middle Right: Needs your review
            cardReview = new RoundedPanel
            {
                FillColor = Color.White,
                BorderColor = VaultifyTheme.CardBorder,
                CornerRadius = 12
            };
            Label lblReviewTitle = new Label
            {
                Text = "Needs your review",
                Font = new Font("Segoe UI", 11.25f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                BackColor = Color.White,
                Location = new Point(18, 16),
                AutoSize = true
            };
            lblReviewBadge = new Label
            {
                Text = "28 open",
                Font = new Font("Segoe UI", 7.75f, FontStyle.Bold),
                ForeColor = VaultifyTheme.AmberText,
                BackColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(64, 24)
            };
            lblReviewBadge.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.Clear(Color.White);
                using (GraphicsPath bp = VaultifyTheme.CreateRoundRectPath(new Rectangle(0, 0, lblReviewBadge.Width - 1, lblReviewBadge.Height - 1), 6))
                using (Brush bb = new SolidBrush(VaultifyTheme.AmberPillBg))
                {
                    e.Graphics.FillPath(bb, bp);
                }
                TextRenderer.DrawText(e.Graphics, lblReviewBadge.Text, lblReviewBadge.Font, new Rectangle(0, 0, lblReviewBadge.Width, lblReviewBadge.Height), lblReviewBadge.ForeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };
            Label lblReviewSub = new Label
            {
                Text = "Approvals and exceptions across teams.",
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = VaultifyTheme.TextMuted,
                BackColor = Color.White,
                Location = new Point(18, 44),
                AutoSize = true
            };

            reviewRowAssessments = CreateReviewRow(
                () => data.AssessmentReviewsCount.ToString(),
                "Assessment reviews",
                "Pending validation and approval",
                () => NavigateTo("Assessments", "For review")
            );
            reviewDivider = new Panel
            {
                Height = 1,
                BackColor = VaultifyTheme.RowDivider
            };
            reviewRowExceptions = CreateReviewRow(
                () => data.CollectionExceptionsCount.ToString(),
                "Collection exceptions",
                "Voids and payment discrepancies",
                () => NavigateTo("Collections", "Exceptions")
            );

            lblOpenReviewQueue = new Label
            {
                Text = "Open review queue →",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = VaultifyTheme.PrimaryTeal,
                BackColor = Color.White,
                Cursor = Cursors.Hand,
                AutoSize = true
            };
            lblOpenReviewQueue.Click += (s, e) => NavigateTo("Reviews", "");

            cardReview.Controls.AddRange(new Control[]
            {
                lblReviewTitle, lblReviewBadge, lblReviewSub,
                reviewRowAssessments, reviewDivider, reviewRowExceptions,
                lblOpenReviewQueue
            });
            canvas.Controls.Add(cardReview);

            // All functions section
            lblFunctionsHeading = new Label
            {
                Text = "All functions",
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                BackColor = Color.White,
                AutoSize = true
            };
            lblFunctionsSub = new Label
            {
                Text = "Go directly to any operational or administrative function.",
                Font = new Font("Segoe UI", 8.75f),
                ForeColor = VaultifyTheme.TextSecondary,
                BackColor = Color.White,
                AutoSize = true
            };
            canvas.Controls.AddRange(new Control[] { lblFunctionsHeading, lblFunctionsSub });

            AddFunctionCard("Collections", "wallet", new[]
            {
                new Tuple<string, Action>("Real Property Tax", () => NavigateTo("Collections", "Real Property Tax")),
                new Tuple<string, Action>("Cedula", () => NavigateTo("Collections", "Cedula")),
                new Tuple<string, Action>("Local / General Fund", () => NavigateTo("Collections", "Local / General Fund")),
                new Tuple<string, Action>("Kolehiyo ng Subic (KNS)", () => NavigateTo("Collections", "KNS"))
            });
            AddFunctionCard("Property assessments", "house", new[]
            {
                new Tuple<string, Action>("Property register", () => NavigateTo("Assessments", "")),
                new Tuple<string, Action>("Assessment reviews", () => NavigateTo("Assessments", "For review")),
                new Tuple<string, Action>("Assessment records", () => NavigateTo("Assessments", "")),
                new Tuple<string, Action>("Reassessments", () => NavigateTo("Assessments", "Reassessment"))
            });
            AddFunctionCard("Taxpayers & receipts", "receipt", new[]
            {
                new Tuple<string, Action>("Taxpayer records", () => NavigateTo("Taxpayers", "")),
                new Tuple<string, Action>("Taxpayer search", () => NavigateTo("Taxpayers", "")),
                new Tuple<string, Action>("Official receipt inventory", () => NavigateTo("Taxpayers", "OR inventory")),
                new Tuple<string, Action>("Receipt issuance history", () => NavigateTo("Collections", ""))
            });
            AddFunctionCard("Reports & reconciliation", "barchart", new[]
            {
                new Tuple<string, Action>("Collection reports", () => NavigateTo("Reports", "Collections")),
                new Tuple<string, Action>("Assessment reports", () => NavigateTo("Reports", "Assessments")),
                new Tuple<string, Action>("End-of-day reconciliation", () => NavigateTo("Reports", "Reconciliation")),
                new Tuple<string, Action>("Report exports", () => NavigateTo("Reports", "Exports"))
            });
            AddFunctionCard("Users & authentication", "shield", new[]
            {
                new Tuple<string, Action>("User accounts", () => NavigateTo("Users", "")),
                new Tuple<string, Action>("Roles & permissions", () => NavigateTo("Users", "Roles")),
                new Tuple<string, Action>("Biometric enrollment", () => NavigateTo("Users", "Biometrics")),
                new Tuple<string, Action>("Password reset", () => NavigateTo("Users", "Password"))
            });
            AddFunctionCard("System administration", "server", new[]
            {
                new Tuple<string, Action>("System settings", () => ShowSystemInfo("System settings", "Configure municipal reporting periods, OR series prefixes, and backup schedules from this module.")),
                new Tuple<string, Action>("Audit logs", () => NavigateTo("Audit log", "")),
                new Tuple<string, Action>("Backup & restore", () => ShowSystemInfo("Backup & restore", "Create and verify downloadable SQL backups for the Vaultify database to protect official records.")),
                new Tuple<string, Action>("System status", () => ShowSystemInfo("System status", data.UsingSampleData ? "Running in offline preview mode with illustrative sample data." : "Connected to the live Vaultify MySQL database."))
            });

            // Recent system activity card
            cardActivity = new RoundedPanel
            {
                FillColor = Color.White,
                BorderColor = VaultifyTheme.CardBorder,
                CornerRadius = 12
            };
            lblActivityTitle = new Label
            {
                Text = "Recent system activity",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                BackColor = Color.White,
                Location = new Point(18, 16),
                AutoSize = true
            };
            lblViewAuditLog = new Label
            {
                Text = "View audit log →",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = VaultifyTheme.PrimaryTeal,
                BackColor = Color.White,
                Cursor = Cursors.Hand,
                AutoSize = true
            };
            lblViewAuditLog.Click += (s, e) => NavigateTo("Audit log", "");

            activityTable = new DashboardTableControl
            {
                Columns = new List<TableColumnDef>
                {
                    new TableColumnDef { Header = "Time", Weight = 1.35f },
                    new TableColumnDef { Header = "Activity", Weight = 1.9f, IsBold = true },
                    new TableColumnDef { Header = "Module", Weight = 1.25f },
                    new TableColumnDef { Header = "Performed by", Weight = 1.15f },
                    new TableColumnDef { Header = "Status", Weight = 0.85f, IsStatusPill = true }
                },
                HeaderHeight = 32,
                RowHeight = 40,
                BackColor = Color.White
            };
            activityTable.RowClicked += (s, row) => NavigateTo("Audit log", "");

            cardActivity.Controls.AddRange(new Control[] { lblActivityTitle, lblViewAuditLog, activityTable });
            canvas.Controls.Add(cardActivity);

            // Sub-view container
            subViewContainer = new Panel
            {
                BackColor = Color.White,
                Visible = false
            };
            canvas.Controls.Add(subViewContainer);
        }

        private RoundedPanel CreateKpiCard(bool isDarkHero, string title, string subtitle, out Label valLabel, out Label subLabel)
        {
            Color bg = isDarkHero ? VaultifyTheme.DarkHeroBg : Color.White;
            RoundedPanel card = new RoundedPanel
            {
                FillColor = bg,
                BorderColor = isDarkHero ? VaultifyTheme.DarkHeroBg : VaultifyTheme.CardBorder,
                CornerRadius = 12
            };

            Label lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                ForeColor = isDarkHero ? Color.FromArgb(196, 222, 226) : VaultifyTheme.TextSecondary,
                BackColor = bg,
                Location = new Point(18, 16),
                AutoSize = true
            };

            valLabel = new Label
            {
                Font = new Font("Segoe UI", 20f, FontStyle.Bold),
                ForeColor = isDarkHero ? Color.White : VaultifyTheme.TextPrimary,
                BackColor = bg,
                Location = new Point(16, 38),
                AutoSize = true
            };

            subLabel = new Label
            {
                Text = subtitle,
                Font = new Font("Segoe UI", 7.75f),
                ForeColor = isDarkHero ? Color.FromArgb(168, 202, 208) : VaultifyTheme.TextMuted,
                BackColor = bg,
                Location = new Point(18, 80),
                AutoSize = true
            };

            card.Controls.AddRange(new Control[] { lblTitle, valLabel, subLabel });
            return card;
        }

        private Panel CreateReviewRow(Func<string> countProvider, string title, string subtitle, Action onClick)
        {
            bool hovered = false;
            Panel row = new Panel
            {
                Height = 52,
                BackColor = Color.White,
                Cursor = Cursors.Hand
            };

            row.MouseEnter += (s, e) => { hovered = true; row.BackColor = VaultifyTheme.RowHoverBg; row.Invalidate(); };
            row.MouseLeave += (s, e) => { hovered = false; row.BackColor = Color.White; row.Invalidate(); };
            row.Click += (s, e) => onClick?.Invoke();

            row.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                if (hovered)
                {
                    e.Graphics.Clear(VaultifyTheme.RowHoverBg);
                }
                else
                {
                    e.Graphics.Clear(Color.White);
                }

                Rectangle badgeRect = new Rectangle(0, (row.Height - 28) / 2, 28, 28);
                using (GraphicsPath bp = VaultifyTheme.CreateRoundRectPath(badgeRect, 7))
                using (Brush bb = new SolidBrush(VaultifyTheme.AmberPillBg))
                {
                    e.Graphics.FillPath(bb, bp);
                }

                using (Font numFont = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                using (Font titleFont = new Font("Segoe UI", 9f, FontStyle.Bold))
                using (Font subFont = new Font("Segoe UI", 8f))
                using (Font chevFont = new Font("Segoe UI", 10f, FontStyle.Bold))
                {
                    TextRenderer.DrawText(e.Graphics, countProvider(), numFont, badgeRect, VaultifyTheme.AmberText, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    TextRenderer.DrawText(e.Graphics, title, titleFont, new Rectangle(40, 6, Math.Max(40, row.Width - 64), 20), VaultifyTheme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                    TextRenderer.DrawText(e.Graphics, subtitle, subFont, new Rectangle(40, 26, Math.Max(40, row.Width - 64), 18), VaultifyTheme.TextMuted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                    TextRenderer.DrawText(e.Graphics, "›", chevFont, new Rectangle(row.Width - 18, 0, 14, row.Height), VaultifyTheme.PrimaryTeal, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            };

            return row;
        }

        private void AddFunctionCard(string title, string iconKind, Tuple<string, Action>[] items)
        {
            RoundedPanel card = new RoundedPanel
            {
                FillColor = Color.White,
                BorderColor = VaultifyTheme.CardBorder,
                CornerRadius = 12
            };

            card.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle iconBox = new Rectangle(16, 14, 28, 28);
                using (GraphicsPath ip = VaultifyTheme.CreateRoundRectPath(iconBox, 7))
                using (Brush ib = new SolidBrush(VaultifyTheme.SoftMintBg))
                {
                    e.Graphics.FillPath(ib, ip);
                }
                VectorIcons.DrawIcon(e.Graphics, iconKind, new Rectangle(22, 20, 16, 16), VaultifyTheme.PrimaryTeal);
            };

            Label lblTitle = new Label
            {
                Text = title,
                UseMnemonic = false,
                Font = new Font("Segoe UI", 10.25f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                BackColor = Color.White,
                Location = new Point(54, 18),
                AutoSize = true
            };
            card.Controls.Add(lblTitle);

            var tiles = new FunctionTileButton[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                Action handler = items[i].Item2;
                FunctionTileButton tile = new FunctionTileButton
                {
                    Text = items[i].Item1,
                    Height = 34
                };
                tile.Click += (s, e) => handler?.Invoke();
                card.Controls.Add(tile);
                tiles[i] = tile;
            }

            canvas.Controls.Add(card);
            functionCards.Add(new FunctionCardHolder { Card = card, Tiles = tiles });
        }

        private void BindData()
        {
            btnPeriodPill.Text = data.PeriodLabel;
            lblKpi1Val.Text = "₱" + data.TotalCollections.ToString("N0");
            lblKpi2Val.Text = data.TaxpayerRecordsCount.ToString("N0");
            lblKpi3Val.Text = data.PropertiesAssessedCount.ToString("N0");
            lblKpi4Val.Text = data.OpenReviewCount.ToString("N0");
            lblKpi4Sub.Text = data.AssessmentReviewsCount + " assessments · " + data.CollectionExceptionsCount + " collection exceptions";

            lblReviewBadge.Text = data.OpenReviewCount + " open";
            fundBars.Items = data.CollectionsByFund;

            activityTable.Rows = data.RecentSystemActivity.Select(a => new TableRowData
            {
                Cells = new[] { a.TimeText, a.Activity, a.Module, a.PerformedBy, a.Status },
                Tag = a
            }).ToList();

            reviewRowAssessments.Invalidate();
            reviewRowExceptions.Invalidate();
        }

        private void NavigateTo(string tabName, string filter)
        {
            string targetFilter = filter ?? "";
            if (tabName == "Collections" || tabName == "Assessments" || tabName == "Users" || tabName == "Audit log")
            {
                RequestNavTabChange?.Invoke(tabName);
                if (!string.IsNullOrEmpty(targetFilter))
                {
                    SetActiveNavTab(tabName, targetFilter);
                }
            }
            else
            {
                SetActiveNavTab(tabName, targetFilter);
            }
        }

        private void ShowSystemInfo(string title, string message)
        {
            MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void RenderSubView(string tabName, string filter)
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
                Text = string.IsNullOrWhiteSpace(filter) ? tabName : tabName + " · " + filter,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                BackColor = Color.White,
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
                BackColor = Color.White,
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
                var rows = data.CollectionRecords.AsEnumerable();
                if (!string.IsNullOrWhiteSpace(filter) && !filter.Equals("Exceptions", StringComparison.OrdinalIgnoreCase))
                {
                    rows = rows.Where(x => (x.Category ?? "").IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0);
                }
                desc.Text = filter == "Exceptions"
                    ? "Flagged void requests and payment discrepancies pending supervisor review."
                    : "All municipal collections and official receipts across active funds.";
                fullTable.Columns = new List<TableColumnDef>
                {
                    new TableColumnDef { Header = "Official receipt", Weight = 1.2f },
                    new TableColumnDef { Header = "Taxpayer", Weight = 1.5f, IsBold = true },
                    new TableColumnDef { Header = "Fund / Category", Weight = 1.5f },
                    new TableColumnDef { Header = "Amount", Weight = 1.1f, RightAlign = true, IsBold = true },
                    new TableColumnDef { Header = "Time", Weight = 0.9f, RightAlign = true },
                    new TableColumnDef { Header = "Status", Weight = 1.0f, IsStatusPill = true }
                };
                fullTable.Rows = rows.Select(t => new TableRowData
                {
                    Cells = new[]
                    {
                        t.OfficialReceipt,
                        t.Taxpayer,
                        t.Category,
                        "₱" + t.Amount.ToString("N2"),
                        t.TimeText,
                        filter == "Exceptions" ? "For review" : t.Status
                    }
                }).ToList();
            }
            else if (tabName == "Assessments")
            {
                var rows = data.AssessmentRecords.AsEnumerable();
                if (!string.IsNullOrWhiteSpace(filter))
                {
                    rows = rows.Where(x =>
                        (x.Status ?? "").IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        (x.UpdatedNote ?? "").IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0);
                }
                desc.Text = "Property assessment register and review queue across all barangays.";
                fullTable.Columns = new List<TableColumnDef>
                {
                    new TableColumnDef { Header = "TD / PIN", Weight = 1.1f },
                    new TableColumnDef { Header = "Property owner", Weight = 1.4f, IsBold = true },
                    new TableColumnDef { Header = "Location", Weight = 1.6f },
                    new TableColumnDef { Header = "Class", Weight = 1.1f },
                    new TableColumnDef { Header = "Assessed value", Weight = 1.2f, RightAlign = true, IsBold = true },
                    new TableColumnDef { Header = "Status", Weight = 1.0f, IsStatusPill = true }
                };
                fullTable.Rows = rows.Select(a => new TableRowData
                {
                    Cells = new[] { a.TdPin, a.PropertyOwner, a.PropertyLocation, a.PropertyClass, "₱" + a.AssessedValue.ToString("N0"), a.Status }
                }).ToList();
            }
            else if (tabName == "Users")
            {
                desc.Text = (session.Role ?? "").Equals("SYSADMIN", StringComparison.OrdinalIgnoreCase)
                    ? "Manage employee accounts, biometric enrollment status, and role permissions. Click any user row to update role."
                    : "Overview of employee accounts, assigned roles, and biometric enrollment status.";
                fullTable.Columns = new List<TableColumnDef>
                {
                    new TableColumnDef { Header = "Full name", Weight = 1.5f, IsBold = true },
                    new TableColumnDef { Header = "Username", Weight = 1.1f },
                    new TableColumnDef { Header = "Role", Weight = 1.1f },
                    new TableColumnDef { Header = "Biometric", Weight = 1.0f },
                    new TableColumnDef { Header = "Status", Weight = 0.9f, IsStatusPill = true }
                };
                fullTable.Rows = data.UserAccounts.Select(u => new TableRowData
                {
                    Cells = new[] { u.FullName, u.Username, u.Role, u.HasBiometric ? "Enrolled" : "Password only", u.Status == "ACTIVE" ? "Verified" : "For review" },
                    Tag = u
                }).ToList();
                fullTable.RowClicked += (s, row) =>
                {
                    if (row?.Tag is UserAccountSummary user)
                    {
                        OpenUserRoleDialog(user);
                    }
                };
            }
            else if (tabName == "Taxpayers")
            {
                desc.Text = "Consolidated taxpayer records and official receipt issuance overview.";
                fullTable.Columns = new List<TableColumnDef>
                {
                    new TableColumnDef { Header = "Taxpayer", Weight = 1.5f, IsBold = true },
                    new TableColumnDef { Header = "Last OR", Weight = 1.2f },
                    new TableColumnDef { Header = "Fund / Category", Weight = 1.5f },
                    new TableColumnDef { Header = "Amount", Weight = 1.1f, RightAlign = true, IsBold = true },
                    new TableColumnDef { Header = "Status", Weight = 1.0f, IsStatusPill = true }
                };
                fullTable.Rows = data.CollectionRecords.Select(t => new TableRowData
                {
                    Cells = new[] { t.Taxpayer, t.OfficialReceipt, t.Category, "₱" + t.Amount.ToString("N2"), "Completed" }
                }).ToList();
            }
            else if (tabName == "Reports")
            {
                desc.Text = "Municipal summary totals by fund for " + data.PeriodLabel + ".";
                fullTable.Columns = new List<TableColumnDef>
                {
                    new TableColumnDef { Header = "Fund / Module", Weight = 1.9f, IsBold = true },
                    new TableColumnDef { Header = "Period", Weight = 1.2f },
                    new TableColumnDef { Header = "Total Posted", Weight = 1.3f, RightAlign = true, IsBold = true },
                    new TableColumnDef { Header = "Status", Weight = 0.9f, IsStatusPill = true }
                };
                fullTable.Rows = data.CollectionsByFund.Select(f => new TableRowData
                {
                    Cells = new[] { f.Title, "Month to date", f.RightValueText, "Completed" }
                }).ToList();
            }
            else if (tabName == "Reviews")
            {
                desc.Text = "Combined approval queue for property assessments and collection exceptions.";
                fullTable.Columns = new List<TableColumnDef>
                {
                    new TableColumnDef { Header = "Reference", Weight = 1.2f, IsBold = true },
                    new TableColumnDef { Header = "Item", Weight = 1.8f },
                    new TableColumnDef { Header = "Module", Weight = 1.2f },
                    new TableColumnDef { Header = "Status", Weight = 0.9f, IsStatusPill = true }
                };
                var reviewRows = data.AssessmentRecords
                    .Where(a => !string.Equals(a.Status, "Reviewed", StringComparison.OrdinalIgnoreCase))
                    .Select(a => new TableRowData
                    {
                        Cells = new[] { a.TdPin, a.PropertyOwner + " · " + a.PropertyClass, "Property assessments", "For review" }
                    })
                    .ToList();
                reviewRows.Insert(0, new TableRowData
                {
                    Cells = new[] { "OR-02658", "Payment void request · Ana Dela Cruz", "Collections", "For review" }
                });
                fullTable.Rows = reviewRows;
            }
            else
            {
                desc.Text = "Chronological system activity and authentication audit log.";
                fullTable.Columns = activityTable.Columns;
                fullTable.Rows = data.RecentSystemActivity.Select(a => new TableRowData
                {
                    Cells = new[] { a.TimeText, a.Activity, a.Module, a.PerformedBy, a.Status }
                }).ToList();
            }

            panel.Controls.AddRange(new Control[] { title, backBtn, desc, fullTable });
            subViewContainer.Controls.Add(panel);
        }

        private void OpenUserRoleDialog(UserAccountSummary user)
        {
            if (!(session.Role ?? "").Equals("SYSADMIN", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(
                    "Only a System Administrator can change account roles. Supervisors manage collector assignments.",
                    "Role Assignment Restricted",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
                return;
            }

            using (Form dlg = new Form())
            {
                dlg.Text = "Update Account Role";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(340, 190);
                dlg.BackColor = Color.White;
                dlg.Font = new Font("Segoe UI", 9f);

                Label lbl = new Label
                {
                    Text = "User: " + user.FullName + " (" + user.Username + ")",
                    Location = new Point(20, 20),
                    AutoSize = true,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    ForeColor = VaultifyTheme.TextPrimary
                };

                Label lblRole = new Label
                {
                    Text = "Assigned role",
                    Location = new Point(20, 56),
                    AutoSize = true,
                    ForeColor = VaultifyTheme.TextSecondary
                };

                ComboBox cboRole = new ComboBox
                {
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Location = new Point(20, 78),
                    Width = 300
                };
                cboRole.Items.AddRange(new object[] { "SYSADMIN", "SUPERVISOR", "ASSESSOR", "COLLECTOR" });
                cboRole.SelectedItem = cboRole.Items.Contains(user.Role) ? user.Role : "COLLECTOR";

                PillButton btnCancel = new PillButton
                {
                    Text = "Cancel",
                    Style = PillButtonStyle.Outlined,
                    Location = new Point(124, 130),
                    Size = new Size(90, 34)
                };
                btnCancel.Click += (s, e) => { dlg.DialogResult = DialogResult.Cancel; dlg.Close(); };

                PillButton btnSave = new PillButton
                {
                    Text = "Save role",
                    Style = PillButtonStyle.PrimaryTeal,
                    Location = new Point(222, 130),
                    Size = new Size(98, 34)
                };
                btnSave.Click += (s, e) =>
                {
                    string selectedRole = cboRole.SelectedItem.ToString();
                    string err;
                    repository.TryUpdateEmployeeRole(user.EmployeeId, selectedRole, out err);
                    user.Role = selectedRole;
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };

                dlg.Controls.AddRange(new Control[] { lbl, lblRole, cboRole, btnCancel, btnSave });
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    RenderSubView("Users", activeSubFilter);
                }
            }
        }

        public void LayoutDashboard()
        {
            int viewW = ClientSize.Width;
            int contentW = Math.Max(980, Math.Min(1260, viewW - 56));
            int canvasX = Math.Max(20, (viewW - contentW) / 2);

            canvas.Location = new Point(canvasX, 20);
            canvas.Width = contentW;

            // Header
            lblPageTitle.Location = new Point(0, 0);
            lblPageSubtitle.Location = new Point(0, 36);
            btnOpenReports.Location = new Point(contentW - btnOpenReports.Width, 10);
            btnPeriodPill.Location = new Point(btnOpenReports.Left - btnPeriodPill.Width - 10, 10);

            if (activeNavTab != "Dashboard")
            {
                subViewContainer.Location = new Point(0, 74);
                subViewContainer.Width = contentW;
                subViewContainer.Height = 580;
                canvas.Height = subViewContainer.Bottom + 24;
                return;
            }

            // Banner
            bannerPanel.Location = new Point(0, 74);
            bannerPanel.Size = new Size(contentW, 40);
            bannerPanel.Invalidate();

            // 4 KPI Cards
            int kpiY = bannerPanel.Bottom + 16;
            int kpiGap = 14;
            int kpiW = (contentW - kpiGap * 3) / 4;
            int kpiH = 106;

            cardKpi1.Location = new Point(0, kpiY);
            cardKpi1.Size = new Size(kpiW, kpiH);
            cardKpi2.Location = new Point(kpiW + kpiGap, kpiY);
            cardKpi2.Size = new Size(kpiW, kpiH);
            cardKpi3.Location = new Point((kpiW + kpiGap) * 2, kpiY);
            cardKpi3.Size = new Size(kpiW, kpiH);
            cardKpi4.Location = new Point((kpiW + kpiGap) * 3, kpiY);
            cardKpi4.Size = new Size(contentW - (kpiW + kpiGap) * 3, kpiH);

            // Middle Row: Collections by fund (left ~66.5%) + Needs your review (right ~33.5%)
            int midY = kpiY + kpiH + 16;
            int midGap = 16;
            int midH = 236;
            int fundsW = (int)(contentW * 0.665);
            int reviewW = contentW - fundsW - midGap;

            cardFunds.Location = new Point(0, midY);
            cardFunds.Size = new Size(fundsW, midH);
            lblFundBadge.Location = new Point(fundsW - lblFundBadge.Width - 18, 16);
            fundBars.Location = new Point(18, 72);
            fundBars.Size = new Size(fundsW - 36, 152);

            cardReview.Location = new Point(fundsW + midGap, midY);
            cardReview.Size = new Size(reviewW, midH);
            lblReviewBadge.Location = new Point(reviewW - lblReviewBadge.Width - 18, 16);
            reviewRowAssessments.Location = new Point(18, 72);
            reviewRowAssessments.Width = reviewW - 36;
            reviewDivider.Location = new Point(18, reviewRowAssessments.Bottom + 4);
            reviewDivider.Width = reviewW - 36;
            reviewRowExceptions.Location = new Point(18, reviewDivider.Bottom + 4);
            reviewRowExceptions.Width = reviewW - 36;
            lblOpenReviewQueue.Location = new Point(18, midH - 30);

            // All functions section
            int fnHeaderY = midY + midH + 22;
            lblFunctionsHeading.Location = new Point(0, fnHeaderY);
            lblFunctionsSub.Location = new Point(0, fnHeaderY + 26);

            int fnGridY = fnHeaderY + 54;
            int fnGapX = 14;
            int fnGapY = 14;
            int fnCardW = (contentW - fnGapX * 2) / 3;
            int fnCardH = 140;

            for (int i = 0; i < functionCards.Count; i++)
            {
                int col = i % 3;
                int row = i / 3;
                int x = col * (fnCardW + fnGapX);
                int y = fnGridY + row * (fnCardH + fnGapY);
                int actualW = (col == 2) ? (contentW - x) : fnCardW;

                var holder = functionCards[i];
                holder.Card.Location = new Point(x, y);
                holder.Card.Size = new Size(actualW, fnCardH);

                int tileGapX = 10;
                int tileGapY = 8;
                int innerW = actualW - 32;
                int tileW = (innerW - tileGapX) / 2;
                int tileStartY = 54;

                for (int t = 0; t < holder.Tiles.Length; t++)
                {
                    int tc = t % 2;
                    int tr = t / 2;
                    int tx = 16 + tc * (tileW + tileGapX);
                    int ty = tileStartY + tr * (34 + tileGapY);
                    int tw = (tc == 1) ? (actualW - 16 - tx) : tileW;
                    holder.Tiles[t].Location = new Point(tx, ty);
                    holder.Tiles[t].Size = new Size(tw, 34);
                }
            }

            // Recent system activity card
            int actY = fnGridY + 2 * fnCardH + fnGapY + 20;
            int actH = 212;
            cardActivity.Location = new Point(0, actY);
            cardActivity.Size = new Size(contentW, actH);
            lblViewAuditLog.Location = new Point(contentW - lblViewAuditLog.Width - 18, 18);
            activityTable.Location = new Point(18, 48);
            activityTable.Size = new Size(contentW - 36, 152);

            canvas.Height = cardActivity.Bottom + 24;
        }
    }
}
