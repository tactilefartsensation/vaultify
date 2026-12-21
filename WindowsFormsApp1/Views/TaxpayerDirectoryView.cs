using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using WindowsFormsApp1.Controls;
using WindowsFormsApp1.Dialogs;
using WindowsFormsApp1.Models;
using WindowsFormsApp1.Services;

namespace WindowsFormsApp1.Views
{
    public class TaxpayerDirectoryView : UserControl
    {
        private readonly DashboardRepository repository;
        private List<TaxpayerProfile> allTaxpayers = new List<TaxpayerProfile>();

        private RoundedPanel cardPanel;
        private Label lblTitle;
        private Label lblDesc;
        private PillButton btnBack;
        private SearchBoxPanel searchBox;
        private ComboBox cboStatusFilter;
        private PillButton btnNewTaxpayer;
        private DashboardTableControl table;
        private Label lblCount;

        public event Action BackRequested;

        public TaxpayerDirectoryView(DashboardRepository repository)
        {
            this.repository = repository;
            DoubleBuffered = true;
            BackColor = VaultifyTheme.PageBg;

            BuildUi();
            repository.TaxpayersChanged += OnTaxpayersChanged;
            Disposed += (s, e) => repository.TaxpayersChanged -= OnTaxpayersChanged;
            Resize += (s, e) => LayoutControls();

            Reload();
        }

        private void OnTaxpayersChanged(object sender, EventArgs e)
        {
            if (IsDisposed) return;
            Reload();
        }

        private void BuildUi()
        {
            cardPanel = new RoundedPanel
            {
                FillColor = Color.White,
                BorderColor = VaultifyTheme.CardBorder,
                CornerRadius = 12,
                Location = new Point(0, 0)
            };

            lblTitle = new Label
            {
                Text = "Taxpayer profiles",
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                BackColor = Color.White,
                Location = new Point(22, 18),
                AutoSize = true
            };

            lblDesc = new Label
            {
                Text = "Shared taxpayer records accessible to Collectors and Assessors. Click any row to view or edit.",
                Font = new Font("Segoe UI", 9f),
                ForeColor = VaultifyTheme.TextSecondary,
                BackColor = Color.White,
                Location = new Point(22, 46),
                AutoSize = true
            };

            btnBack = new PillButton
            {
                Text = "←  Back to Dashboard",
                Style = PillButtonStyle.Outlined,
                Size = new Size(165, 34)
            };
            btnBack.Click += (s, e) => BackRequested?.Invoke();

            searchBox = new SearchBoxPanel
            {
                Placeholder = "Search Taxpayer ID, name, barangay, contact, or email",
                Height = 34
            };
            searchBox.SearchTextChanged += (s, e) => ApplyFilter();

            cboStatusFilter = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 8.75f),
                Width = 136
            };
            cboStatusFilter.Items.AddRange(new object[] { "All statuses", "Active", "Inactive" });
            cboStatusFilter.SelectedIndex = 0;
            cboStatusFilter.SelectedIndexChanged += (s, e) => ApplyFilter();

            btnNewTaxpayer = new PillButton
            {
                Text = "+  New taxpayer",
                Style = PillButtonStyle.PrimaryTeal,
                Size = new Size(140, 34),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold)
            };
            btnNewTaxpayer.Click += (s, e) => OpenCreateDialog();

            table = new DashboardTableControl
            {
                Columns = new List<TableColumnDef>
                {
                    new TableColumnDef { Header = "Taxpayer ID", Weight = 1.15f },
                    new TableColumnDef { Header = "Full name", Weight = 1.75f, IsBold = true },
                    new TableColumnDef { Header = "Type", Weight = 0.95f },
                    new TableColumnDef { Header = "Barangay", Weight = 1.15f },
                    new TableColumnDef { Header = "Contact", Weight = 1.1f },
                    new TableColumnDef { Header = "Date registered", Weight = 1.05f },
                    new TableColumnDef { Header = "Status", Weight = 0.85f, IsStatusPill = true }
                },
                HeaderHeight = 32,
                RowHeight = 40,
                BackColor = Color.White
            };
            table.RowClicked += (s, row) =>
            {
                if (row?.Tag is TaxpayerProfile profile)
                {
                    OpenViewEditDialog(profile);
                }
            };

            lblCount = new Label
            {
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = VaultifyTheme.TextMuted,
                BackColor = Color.White,
                AutoSize = true
            };

            cardPanel.Controls.AddRange(new Control[]
            {
                lblTitle, lblDesc, btnBack,
                searchBox, cboStatusFilter, btnNewTaxpayer,
                table, lblCount
            });
            Controls.Add(cardPanel);
        }

        public void Reload()
        {
            allTaxpayers = repository.LoadTaxpayers();
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            IEnumerable<TaxpayerProfile> filtered = allTaxpayers;

            string statusFilter = cboStatusFilter.SelectedItem != null ? cboStatusFilter.SelectedItem.ToString() : "All statuses";
            if (statusFilter != "All statuses")
            {
                filtered = filtered.Where(t => string.Equals(t.AccountStatus, statusFilter, StringComparison.OrdinalIgnoreCase));
            }

            string q = searchBox.SearchText;
            if (!string.IsNullOrWhiteSpace(q))
            {
                string lower = q.Trim().ToLowerInvariant();
                filtered = filtered.Where(t =>
                    (t.TaxpayerId ?? "").ToLowerInvariant().Contains(lower) ||
                    (t.FullName ?? "").ToLowerInvariant().Contains(lower) ||
                    (t.TaxpayerType ?? "").ToLowerInvariant().Contains(lower) ||
                    (t.Barangay ?? "").ToLowerInvariant().Contains(lower) ||
                    (t.CompleteAddress ?? "").ToLowerInvariant().Contains(lower) ||
                    (t.ContactNumber ?? "").ToLowerInvariant().Contains(lower) ||
                    (t.EmailAddress ?? "").ToLowerInvariant().Contains(lower));
            }

            var list = filtered.ToList();
            table.Rows = list.Select(t => new TableRowData
            {
                Cells = new[]
                {
                    t.TaxpayerId,
                    t.FullName,
                    t.TaxpayerType,
                    t.Barangay,
                    string.IsNullOrWhiteSpace(t.ContactNumber) ? "—" : t.ContactNumber,
                    t.DateRegistered.ToString("MMM d, yyyy"),
                    t.AccountStatus
                },
                Tag = t
            }).ToList();

            lblCount.Text = $"Showing {list.Count} of {allTaxpayers.Count} taxpayer profile{(allTaxpayers.Count == 1 ? "" : "s")}";
        }

        private void OpenCreateDialog()
        {
            string nextId = repository.GenerateNextTaxpayerId();
            using (var dlg = new TaxpayerProfileDialog(nextId))
            {
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK && dlg.ResultProfile != null)
                {
                    string err;
                    bool savedToDb = repository.TrySaveTaxpayer(dlg.ResultProfile, true, out err);
                    if (!savedToDb)
                    {
                        System.Diagnostics.Debug.WriteLine("Saved taxpayer in shared session list (DB offline): " + err);
                    }
                    Reload();
                }
            }
        }

        private void OpenViewEditDialog(TaxpayerProfile existing)
        {
            using (var dlg = new TaxpayerProfileDialog(existing, TaxpayerDialogMode.View))
            {
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK && dlg.ResultProfile != null)
                {
                    string err;
                    bool savedToDb = repository.TrySaveTaxpayer(dlg.ResultProfile, false, out err);
                    if (!savedToDb)
                    {
                        System.Diagnostics.Debug.WriteLine("Updated taxpayer in shared session list (DB offline): " + err);
                    }
                    Reload();
                }
            }
        }

        private void LayoutControls()
        {
            int w = Math.Max(400, ClientSize.Width);
            int h = Math.Max(360, ClientSize.Height);

            cardPanel.Size = new Size(w, h);
            btnBack.Location = new Point(w - btnBack.Width - 22, 20);

            int toolbarY = 82;
            btnNewTaxpayer.Location = new Point(w - btnNewTaxpayer.Width - 22, toolbarY);
            cboStatusFilter.Location = new Point(btnNewTaxpayer.Left - cboStatusFilter.Width - 10, toolbarY + 4);
            searchBox.Location = new Point(22, toolbarY);
            searchBox.Width = Math.Max(180, cboStatusFilter.Left - 32);

            table.Location = new Point(22, toolbarY + 48);
            table.Size = new Size(w - 44, Math.Max(180, h - toolbarY - 94));

            lblCount.Location = new Point(22, h - 32);
        }
    }
}
