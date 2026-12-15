using System;
using System.Drawing;
using System.Windows.Forms;
using WindowsFormsApp1.Controls;
using WindowsFormsApp1.Models;

namespace WindowsFormsApp1.Dialogs
{
    public class NewCollectionDialog : Form
    {
        private TextBox txtOrNumber;
        private TextBox txtTaxpayer;
        private ComboBox cboCategory;
        private NumericUpDown numAmount;

        public CollectorTransactionItem CreatedTransaction { get; private set; }

        public NewCollectionDialog(string nextOrNumber)
        {
            Text = "Record New Collection";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(420, 340);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9f);

            Label lblTitle = new Label
            {
                Text = "New official receipt collection",
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(24, 20),
                AutoSize = true
            };

            Label lblOr = new Label { Text = "Official Receipt Number", Location = new Point(24, 62), AutoSize = true, ForeColor = VaultifyTheme.TextSecondary };
            txtOrNumber = new TextBox { Text = nextOrNumber, Location = new Point(24, 83), Width = 372, Font = new Font("Segoe UI", 9.5f) };

            Label lblTaxpayer = new Label { Text = "Taxpayer Name", Location = new Point(24, 118), AutoSize = true, ForeColor = VaultifyTheme.TextSecondary };
            txtTaxpayer = new TextBox { Location = new Point(24, 139), Width = 372, Font = new Font("Segoe UI", 9.5f) };

            Label lblCat = new Label { Text = "Collection Category", Location = new Point(24, 174), AutoSize = true, ForeColor = VaultifyTheme.TextSecondary };
            cboCategory = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(24, 195),
                Width = 220,
                Font = new Font("Segoe UI", 9.5f)
            };
            cboCategory.Items.AddRange(new object[]
            {
                "Real Property Tax",
                "Cedula",
                "Local / General Fund",
                "KNS collection"
            });
            cboCategory.SelectedIndex = 0;

            Label lblAmt = new Label { Text = "Amount (PHP)", Location = new Point(260, 174), AutoSize = true, ForeColor = VaultifyTheme.TextSecondary };
            numAmount = new NumericUpDown
            {
                Location = new Point(260, 195),
                Width = 136,
                DecimalPlaces = 2,
                Minimum = 1,
                Maximum = 10000000,
                Value = 500,
                Font = new Font("Segoe UI", 9.5f)
            };

            PillButton btnCancel = new PillButton
            {
                Text = "Cancel",
                Style = PillButtonStyle.Outlined,
                Location = new Point(206, 274),
                Size = new Size(90, 36)
            };
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            PillButton btnSave = new PillButton
            {
                Text = "Record payment",
                Style = PillButtonStyle.PrimaryTeal,
                Location = new Point(304, 274),
                Size = new Size(124, 36)
            };
            btnSave.Location = new Point(272, 274);
            btnCancel.Location = new Point(174, 274);

            btnSave.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtOrNumber.Text) || string.IsNullOrWhiteSpace(txtTaxpayer.Text))
                {
                    MessageBox.Show("Please enter both Official Receipt Number and Taxpayer Name.", "Required Fields", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                CreatedTransaction = new CollectorTransactionItem
                {
                    OfficialReceipt = txtOrNumber.Text.Trim(),
                    Taxpayer = txtTaxpayer.Text.Trim(),
                    Category = cboCategory.SelectedItem.ToString(),
                    Amount = numAmount.Value,
                    TimeText = DateTime.Now.ToString("h:mm tt"),
                    Status = "Recorded"
                };
                DialogResult = DialogResult.OK;
                Close();
            };

            Controls.AddRange(new Control[] { lblTitle, lblOr, txtOrNumber, lblTaxpayer, txtTaxpayer, lblCat, cboCategory, lblAmt, numAmount, btnCancel, btnSave });
        }
    }

    public class NewAssessmentDialog : Form
    {
        private TextBox txtTdPin;
        private TextBox txtOwner;
        private TextBox txtLocation;
        private ComboBox cboClass;
        private NumericUpDown numValue;
        private ComboBox cboStatus;

        public AssessmentRecordItem ResultRecord { get; private set; }

        public NewAssessmentDialog(AssessmentRecordItem existing = null)
        {
            bool isEdit = existing != null;
            Text = isEdit ? "Review Property Assessment" : "New Property Assessment";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(440, 410);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9f);

            Label lblTitle = new Label
            {
                Text = isEdit ? "Review property assessment" : "New property assessment",
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(24, 20),
                AutoSize = true
            };

            Label lblTd = new Label { Text = "TD / PIN Number", Location = new Point(24, 62), AutoSize = true, ForeColor = VaultifyTheme.TextSecondary };
            txtTdPin = new TextBox { Location = new Point(24, 83), Width = 392, Text = isEdit ? existing.TdPin : "TD-09-" + DateTime.Now.ToString("mmss"), ReadOnly = isEdit };

            Label lblOwner = new Label { Text = "Property Owner", Location = new Point(24, 118), AutoSize = true, ForeColor = VaultifyTheme.TextSecondary };
            txtOwner = new TextBox { Location = new Point(24, 139), Width = 392, Text = isEdit ? existing.PropertyOwner : "" };

            Label lblLoc = new Label { Text = "Property Location", Location = new Point(24, 174), AutoSize = true, ForeColor = VaultifyTheme.TextSecondary };
            txtLocation = new TextBox { Location = new Point(24, 195), Width = 392, Text = isEdit ? existing.PropertyLocation : "" };

            Label lblCls = new Label { Text = "Property Class", Location = new Point(24, 230), AutoSize = true, ForeColor = VaultifyTheme.TextSecondary };
            cboClass = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(24, 251),
                Width = 188
            };
            cboClass.Items.AddRange(new object[] { "Residential", "Commercial", "Agricultural", "Industrial / other" });
            cboClass.SelectedItem = isEdit && cboClass.Items.Contains(existing.PropertyClass) ? existing.PropertyClass : "Residential";

            Label lblVal = new Label { Text = "Assessed Value (PHP)", Location = new Point(228, 230), AutoSize = true, ForeColor = VaultifyTheme.TextSecondary };
            numValue = new NumericUpDown
            {
                Location = new Point(228, 251),
                Width = 188,
                DecimalPlaces = 0,
                Minimum = 1000,
                Maximum = 500000000,
                ThousandsSeparator = true,
                Value = isEdit ? Math.Max(1000m, existing.AssessedValue) : 1500000m
            };

            Label lblStat = new Label { Text = "Assessment Status", Location = new Point(24, 286), AutoSize = true, ForeColor = VaultifyTheme.TextSecondary };
            cboStatus = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(24, 307),
                Width = 188
            };
            cboStatus.Items.AddRange(new object[] { "For review", "Reviewed" });
            cboStatus.SelectedItem = isEdit && existing.Status == "Reviewed" ? "Reviewed" : (isEdit ? "Reviewed" : "For review");

            PillButton btnCancel = new PillButton
            {
                Text = "Cancel",
                Style = PillButtonStyle.Outlined,
                Location = new Point(190, 352),
                Size = new Size(92, 36)
            };
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            PillButton btnSave = new PillButton
            {
                Text = isEdit ? "Save review" : "Create assessment",
                Style = PillButtonStyle.PrimaryTeal,
                Location = new Point(290, 352),
                Size = new Size(126, 36)
            };
            btnSave.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtTdPin.Text) || string.IsNullOrWhiteSpace(txtOwner.Text) || string.IsNullOrWhiteSpace(txtLocation.Text))
                {
                    MessageBox.Show("Please fill in TD/PIN, Owner Name, and Property Location.", "Required Fields", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                ResultRecord = new AssessmentRecordItem
                {
                    TdPin = txtTdPin.Text.Trim(),
                    PropertyOwner = txtOwner.Text.Trim(),
                    PropertyLocation = txtLocation.Text.Trim(),
                    PropertyClass = cboClass.SelectedItem.ToString(),
                    AssessedValue = numValue.Value,
                    Status = cboStatus.SelectedItem.ToString(),
                    UpdatedNote = "Updated today"
                };
                DialogResult = DialogResult.OK;
                Close();
            };

            Controls.AddRange(new Control[] { lblTitle, lblTd, txtTdPin, lblOwner, txtOwner, lblLoc, txtLocation, lblCls, cboClass, lblVal, numValue, lblStat, cboStatus, btnCancel, btnSave });
        }
    }
}
