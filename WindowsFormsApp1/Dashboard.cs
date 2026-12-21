using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using WindowsFormsApp1.Controls;
using WindowsFormsApp1.Models;
using WindowsFormsApp1.Services;
using WindowsFormsApp1.Views;

namespace WindowsFormsApp1
{
    public partial class Dashboard : Form
    {
        private readonly int employeeId;
        private readonly bool isBiometricSession;
        private readonly DashboardRepository repository = new DashboardRepository();

        private EmployeeSession session;
        private DashboardRoleMode activeRoleMode;
        private string activeNavTab = "Dashboard";

        private Panel topNavBar;
        private Panel navTabsPanel;
        private readonly List<PillButton> navButtons = new List<PillButton>();
        private SegmentedToggle rolePreviewToggle;
        private Panel bellButton;
        private Panel userChipPanel;
        private Label lblUserName;
        private Label lblUserRole;
        private PillButton btnLogout;

        private Panel contentHost;
        private CollectorDashboardView collectorView;
        private AssessorDashboardView assessorView;
        private SupervisorDashboardView supervisorView;

        private Panel footerBar;
        private Label lblFooterLeft;
        private Label lblFooterRight;

        public Dashboard(int employeeId) : this(employeeId, true)
        {
        }

        public Dashboard(int employeeId, bool isBiometricSession)
        {
            InitializeComponent();
            DoubleBuffered = true;
            this.employeeId = employeeId;
            this.isBiometricSession = isBiometricSession;

            BuildShell();
            Resize += (s, e) => LayoutTopNavAndFooter();
        }

        private void Dashboard_Load(object sender, EventArgs e)
        {
            session = repository.GetEmployeeSession(employeeId, isBiometricSession);

            lblUserName.Text = session.FullName;
            lblUserRole.Text = session.DisplayRoleLabel;

            string roleUpper = (session.Role ?? "").ToUpperInvariant();
            bool isPrivilegedPreview = roleUpper == "SYSADMIN" || roleUpper == "SUPERVISOR";
            rolePreviewToggle.Visible = isPrivilegedPreview;

            if (isPrivilegedPreview)
            {
                rolePreviewToggle.SelectedIndex = 0;
                SwitchRoleView(DashboardRoleMode.Supervisor);
            }
            else if (roleUpper == "ASSESSOR")
            {
                SwitchRoleView(DashboardRoleMode.Assessor);
            }
            else
            {
                SwitchRoleView(DashboardRoleMode.Collector);
            }

            LayoutTopNavAndFooter();
        }

        private void BuildShell()
        {
            // Top Navbar
            topNavBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 64,
                BackColor = Color.White
            };
            topNavBar.Paint += (s, e) =>
            {
                using (Pen border = new Pen(VaultifyTheme.CardBorder, 1f))
                {
                    e.Graphics.DrawLine(border, 0, topNavBar.Height - 1, topNavBar.Width, topNavBar.Height - 1);
                }
                VectorIcons.DrawVaultifyLogo(e.Graphics, new Rectangle(24, 16, 30, 30));
            };

            Label lblBrand = new Label
            {
                Text = "Vaultify",
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(62, 13),
                AutoSize = true
            };
            Label lblBrandSub = new Label
            {
                Text = "MUNICIPAL COLLECTIONS",
                Font = new Font("Segoe UI", 6.5f, FontStyle.Bold),
                ForeColor = VaultifyTheme.PrimaryTeal,
                Location = new Point(63, 36),
                AutoSize = true
            };

            navTabsPanel = new Panel
            {
                Location = new Point(210, 14),
                Height = 36,
                Width = 500,
                BackColor = Color.White
            };

            rolePreviewToggle = new SegmentedToggle
            {
                Items = new[] { "Supervisor", "Collector", "Assessor" },
                SelectedIndex = 0,
                Size = new Size(228, 30),
                Visible = false
            };
            rolePreviewToggle.SelectedIndexChanged += (s, e) =>
            {
                if (rolePreviewToggle.SelectedIndex == 0)
                    SwitchRoleView(DashboardRoleMode.Supervisor);
                else if (rolePreviewToggle.SelectedIndex == 1)
                    SwitchRoleView(DashboardRoleMode.Collector);
                else
                    SwitchRoleView(DashboardRoleMode.Assessor);
            };

            bellButton = new Panel
            {
                Size = new Size(34, 34),
                Cursor = Cursors.Hand,
                BackColor = Color.White
            };
            bellButton.Paint += (s, e) =>
            {
                VectorIcons.DrawIcon(e.Graphics, "bell", new Rectangle(9, 9, 16, 16), VaultifyTheme.TextSecondary);
            };
            bellButton.Click += (s, e) =>
            {
                string msg;
                if (activeRoleMode == DashboardRoleMode.Supervisor)
                {
                    msg = "28 items need your review: 23 property assessments and 5 collection exceptions.";
                }
                else if (activeRoleMode == DashboardRoleMode.Collector)
                {
                    msg = "7 taxpayers have no recorded payment in 12+ months and may need follow-up.";
                }
                else
                {
                    msg = "23 property assessments are awaiting your review and 14 are flagged for reassessment.";
                }
                MessageBox.Show(msg, "Notifications", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            userChipPanel = new Panel
            {
                Size = new Size(190, 42),
                BackColor = Color.White,
                Cursor = Cursors.Hand
            };
            lblUserName = new Label
            {
                Text = "Staff Officer",
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(4, 3),
                Size = new Size(162, 17),
                AutoEllipsis = true
            };
            lblUserRole = new Label
            {
                Text = "Role",
                Font = new Font("Segoe UI", 7.5f),
                ForeColor = VaultifyTheme.TextMuted,
                Location = new Point(4, 21),
                Size = new Size(162, 16),
                AutoEllipsis = true
            };
            userChipPanel.Paint += (s, e) =>
            {
                using (Font f = new Font("Segoe UI", 8f))
                {
                    TextRenderer.DrawText(e.Graphics, "⌄", f, new Rectangle(userChipPanel.Width - 20, 8, 16, 20), VaultifyTheme.TextMuted);
                }
            };
            userChipPanel.Controls.AddRange(new Control[] { lblUserName, lblUserRole });
            userChipPanel.Click += (s, e) => ShowUserProfileMenu();
            lblUserName.Click += (s, e) => ShowUserProfileMenu();
            lblUserRole.Click += (s, e) => ShowUserProfileMenu();

            btnLogout = new PillButton
            {
                Text = "Log out",
                Style = PillButtonStyle.Ghost,
                LeadingIcon = "logout",
                Size = new Size(104, 34),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular)
            };
            btnLogout.Click += (s, e) => Close();

            topNavBar.Controls.AddRange(new Control[]
            {
                lblBrand, lblBrandSub, navTabsPanel, rolePreviewToggle, bellButton, userChipPanel, btnLogout
            });

            // Footer Bar
            footerBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 36,
                BackColor = VaultifyTheme.PageBg
            };
            footerBar.Paint += (s, e) =>
            {
                using (Pen border = new Pen(VaultifyTheme.CardBorder, 1f))
                {
                    e.Graphics.DrawLine(border, 0, 0, footerBar.Width, 0);
                }
            };
            lblFooterLeft = new Label
            {
                Text = "Vaultify · Municipality of Subic · AY 2026–2027",
                Font = new Font("Segoe UI", 7.75f),
                ForeColor = VaultifyTheme.TextMuted,
                Location = new Point(28, 10),
                AutoSize = true
            };
            lblFooterRight = new Label
            {
                Text = "Sample data",
                Font = new Font("Segoe UI", 7.75f),
                ForeColor = VaultifyTheme.TextMuted,
                AutoSize = true
            };
            footerBar.Controls.AddRange(new Control[] { lblFooterLeft, lblFooterRight });

            // Main Content Host
            contentHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = VaultifyTheme.PageBg
            };

            Controls.Add(contentHost);
            Controls.Add(footerBar);
            Controls.Add(topNavBar);
        }

        private void SwitchRoleView(DashboardRoleMode mode)
        {
            activeRoleMode = mode;
            activeNavTab = "Dashboard";

            contentHost.Controls.Clear();

            if (mode == DashboardRoleMode.Supervisor)
            {
                BackColor = Color.White;
                contentHost.BackColor = Color.White;
                footerBar.BackColor = Color.White;

                BuildNavTabs(new[] { "Dashboard", "Collections", "Assessments", "Users", "Audit log" });

                if (supervisorView == null)
                {
                    supervisorView = new SupervisorDashboardView(session, repository);
                    supervisorView.Dock = DockStyle.Fill;
                    supervisorView.RequestNavTabChange += tab => SelectNavTab(tab);
                }

                supervisorView.SetActiveNavTab("Dashboard");
                contentHost.Controls.Add(supervisorView);
                supervisorView.LayoutDashboard();

                lblFooterRight.Text = supervisorView.IsUsingSampleData
                    ? "Illustrative sample data · Supervisor / Sys Admin view"
                    : "Live database · Supervisor / Sys Admin view";
                Text = "Vaultify - Supervisor Dashboard";
            }
            else if (mode == DashboardRoleMode.Collector)
            {
                BackColor = VaultifyTheme.PageBg;
                contentHost.BackColor = VaultifyTheme.PageBg;
                footerBar.BackColor = VaultifyTheme.PageBg;

                BuildNavTabs(new[] { "Dashboard", "Collections", "Taxpayers", "OR inventory", "My reports" });

                if (collectorView == null)
                {
                    collectorView = new CollectorDashboardView(session, repository);
                    collectorView.Dock = DockStyle.Fill;
                    collectorView.RequestNavTabChange += tab => SelectNavTab(tab);
                }

                collectorView.SetActiveNavTab("Dashboard");
                contentHost.Controls.Add(collectorView);
                collectorView.LayoutDashboard();

                lblFooterRight.Text = collectorView.IsUsingSampleData
                    ? "Sample data · Collection user view"
                    : "Live database · Collection user view";
                Text = "Vaultify - My Collection Dashboard";
            }
            else
            {
                BackColor = VaultifyTheme.PageBg;
                contentHost.BackColor = VaultifyTheme.PageBg;
                footerBar.BackColor = VaultifyTheme.PageBg;

                BuildNavTabs(new[] { "Dashboard", "Assessments", "Taxpayers", "Property records", "My reports" });

                if (assessorView == null)
                {
                    assessorView = new AssessorDashboardView(session, repository);
                    assessorView.Dock = DockStyle.Fill;
                    assessorView.RequestNavTabChange += tab => SelectNavTab(tab);
                }

                assessorView.SetActiveNavTab("Dashboard");
                contentHost.Controls.Add(assessorView);
                assessorView.LayoutDashboard();

                lblFooterRight.Text = assessorView.IsUsingSampleData
                    ? "Illustrative sample data · Assessor view"
                    : "Live database · Assessor view";
                Text = "Vaultify - Assessment Dashboard";
            }

            LayoutTopNavAndFooter();
        }

        private void BuildNavTabs(string[] tabs)
        {
            navTabsPanel.Controls.Clear();
            navButtons.Clear();

            int x = 0;
            foreach (string tab in tabs)
            {
                string tabName = tab;
                int w = TextRenderer.MeasureText(tabName, new Font("Segoe UI", 9f, FontStyle.Bold)).Width + 24;
                PillButton btn = new PillButton
                {
                    Text = tabName,
                    Style = tabName == activeNavTab ? PillButtonStyle.SoftMint : PillButtonStyle.Ghost,
                    CornerRadius = 8,
                    Location = new Point(x, 1),
                    Size = new Size(w, 34),
                    Font = new Font("Segoe UI", 9f, tabName == activeNavTab ? FontStyle.Bold : FontStyle.Regular)
                };
                btn.Click += (s, e) => SelectNavTab(tabName);
                navTabsPanel.Controls.Add(btn);
                navButtons.Add(btn);
                x += w + 4;
            }
            navTabsPanel.Width = x + 6;
        }

        private void SelectNavTab(string tabName)
        {
            activeNavTab = tabName;
            foreach (PillButton btn in navButtons)
            {
                bool active = btn.Text == tabName;
                btn.Style = active ? PillButtonStyle.SoftMint : PillButtonStyle.Ghost;
                btn.Font = new Font("Segoe UI", 9f, active ? FontStyle.Bold : FontStyle.Regular);
                btn.Invalidate();
            }

            if (activeRoleMode == DashboardRoleMode.Supervisor && supervisorView != null)
            {
                supervisorView.SetActiveNavTab(tabName);
            }
            else if (activeRoleMode == DashboardRoleMode.Collector && collectorView != null)
            {
                collectorView.SetActiveNavTab(tabName);
            }
            else if (activeRoleMode == DashboardRoleMode.Assessor && assessorView != null)
            {
                assessorView.SetActiveNavTab(tabName);
            }
        }

        private void ShowUserProfileMenu()
        {
            string info =
                "Officer: " + session.FullName + "\n" +
                "Username: " + session.Username + "\n" +
                "Role: " + session.Role + "\n" +
                "Session: " + (session.IsBiometricSession ? "Biometric Verified" : "Password Verified") +
                " (" + session.VerifiedAt.ToString("h:mm tt") + ")";
            MessageBox.Show(info, "Active Officer Session", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void LayoutTopNavAndFooter()
        {
            if (topNavBar == null || footerBar == null) return;

            int w = ClientSize.Width;
            int chipWidth = w < 1260 ? 132 : 190;
            userChipPanel.Width = chipWidth;
            lblUserName.Width = chipWidth - 26;
            lblUserRole.Width = chipWidth - 26;

            btnLogout.Location = new Point(w - btnLogout.Width - 20, 15);
            userChipPanel.Location = new Point(btnLogout.Left - userChipPanel.Width - 10, 11);
            bellButton.Location = new Point(userChipPanel.Left - bellButton.Width - 10, 15);

            if (rolePreviewToggle.Visible)
            {
                int toggleRight = bellButton.Left - 14;
                int toggleLeft = toggleRight - rolePreviewToggle.Width;
                if (toggleLeft < navTabsPanel.Right + 6)
                {
                    rolePreviewToggle.Width = Math.Max(186, toggleRight - (navTabsPanel.Right + 6));
                    toggleLeft = toggleRight - rolePreviewToggle.Width;
                }
                else
                {
                    rolePreviewToggle.Width = 228;
                    toggleLeft = toggleRight - rolePreviewToggle.Width;
                }
                rolePreviewToggle.Location = new Point(toggleLeft, 17);
            }

            lblFooterRight.Location = new Point(w - lblFooterRight.Width - 28, 10);
        }
    }
}
