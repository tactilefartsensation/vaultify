using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using WindowsFormsApp1.Controls;
using WindowsFormsApp1.Models;

namespace WindowsFormsApp1.Dialogs
{
    public class NewCollectionDialog : Form
    {
        private const string LocalGeneralFundName = "Local / General Fund";

        private TextBox txtOrNumber;
        private TextBox txtTaxpayer;
        private ComboBox cboCategory;
        private Label lblFeeCategory;
        private ComboBox cboFeeCategory;
        private Label lblFeeCategoryError;
        private NumericUpDown numAmount;
        private PillButton btnCancel;
        private PillButton btnSave;

        private readonly List<string> allowedCategories;

        public CollectorTransactionItem CreatedTransaction { get; private set; }

        public NewCollectionDialog(string nextOrNumber, IEnumerable<string> generalFundCategories = null)
        {
            allowedCategories = (generalFundCategories ?? Enumerable.Empty<string>())
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .ToList();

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
                LocalGeneralFundName,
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

            lblFeeCategory = new Label
            {
                Text = "Category",
                Location = new Point(24, 232),
                AutoSize = true,
                ForeColor = VaultifyTheme.TextSecondary,
                Visible = false
            };

            cboFeeCategory = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDown,
                AutoCompleteMode = AutoCompleteMode.SuggestAppend,
                AutoCompleteSource = AutoCompleteSource.ListItems,
                MaxDropDownItems = 10,
                DropDownHeight = 220,
                DropDownWidth = 372,
                IntegralHeight = false,
                Location = new Point(24, 253),
                Width = 372,
                Font = new Font("Segoe UI", 9.5f),
                Visible = false
            };
            foreach (string category in allowedCategories)
            {
                cboFeeCategory.Items.Add(category);
            }
            cboFeeCategory.SelectedIndex = -1;

            lblFeeCategoryError = new Label
            {
                Text = "",
                Location = new Point(24, 282),
                AutoSize = true,
                ForeColor = Color.FromArgb(185, 38, 38),
                Font = new Font("Segoe UI", 8f),
                Visible = false
            };

            cboFeeCategory.TextChanged += (s, e) =>
            {
                lblFeeCategoryError.Visible = false;
            };
            cboFeeCategory.SelectedIndexChanged += (s, e) =>
            {
                lblFeeCategoryError.Visible = false;
            };

            btnCancel = new PillButton
            {
                Text = "Cancel",
                Style = PillButtonStyle.Outlined,
                CausesValidation = false,
                Location = new Point(174, 274),
                Size = new Size(90, 36)
            };
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            btnSave = new PillButton
            {
                Text = "Record payment",
                Style = PillButtonStyle.PrimaryTeal,
                Location = new Point(272, 274),
                Size = new Size(124, 36)
            };

            cboCategory.SelectedIndexChanged += (s, e) => UpdateCategoryVisibilityAndClear();

            btnSave.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtOrNumber.Text) || string.IsNullOrWhiteSpace(txtTaxpayer.Text))
                {
                    MessageBox.Show("Please enter both Official Receipt Number and Taxpayer Name.", "Required Fields", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string selectedFund = cboCategory.SelectedItem != null ? cboCategory.SelectedItem.ToString() : "";
                string matchedFeeCategory = null;

                if (string.Equals(selectedFund, LocalGeneralFundName, StringComparison.Ordinal))
                {
                    string enteredText = (cboFeeCategory.Text ?? "").Trim();
                    if (string.IsNullOrWhiteSpace(enteredText))
                    {
                        lblFeeCategoryError.Text = "Please select a Category from the list.";
                        lblFeeCategoryError.Visible = true;
                        MessageBox.Show(
                            "Category is required when Local / General Fund is selected.\nPlease choose a tax or fee category from the list.",
                            "Category Required",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning
                        );
                        cboFeeCategory.Focus();
                        return;
                    }

                    matchedFeeCategory = FindValidCategory(enteredText);
                    if (matchedFeeCategory == null)
                    {
                        lblFeeCategoryError.Text = "Please select a valid Category from the dropdown list.";
                        lblFeeCategoryError.Visible = true;
                        MessageBox.Show(
                            "'" + enteredText + "' is not in the allowed Category list.\nPlease select a valid option from the Category dropdown.",
                            "Invalid Category",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning
                        );
                        cboFeeCategory.Focus();
                        cboFeeCategory.SelectAll();
                        return;
                    }
                }

                CreatedTransaction = new CollectorTransactionItem
                {
                    OfficialReceipt = txtOrNumber.Text.Trim(),
                    Taxpayer = txtTaxpayer.Text.Trim(),
                    Category = selectedFund,
                    FeeCategory = matchedFeeCategory,
                    Amount = numAmount.Value,
                    TimeText = DateTime.Now.ToString("h:mm tt"),
                    Status = "Recorded"
                };

                ClearFeeCategorySelection();
                DialogResult = DialogResult.OK;
                Close();
            };

            Controls.AddRange(new Control[]
            {
                lblTitle, lblOr, txtOrNumber, lblTaxpayer, txtTaxpayer,
                lblCat, cboCategory, lblAmt, numAmount,
                lblFeeCategory, cboFeeCategory, lblFeeCategoryError,
                btnCancel, btnSave
            });

            UpdateCategoryVisibilityAndClear();
        }

        private string FindValidCategory(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            string trimmed = input.Trim();
            foreach (string cat in allowedCategories)
            {
                if (string.Equals(cat, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    return cat;
                }
            }
            return null;
        }

        private void ClearFeeCategorySelection()
        {
            cboFeeCategory.SelectedIndex = -1;
            cboFeeCategory.Text = string.Empty;
            lblFeeCategoryError.Visible = false;
        }

        private void UpdateCategoryVisibilityAndClear()
        {
            ClearFeeCategorySelection();
            bool isLocalFund = string.Equals(
                cboCategory.SelectedItem != null ? cboCategory.SelectedItem.ToString() : "",
                LocalGeneralFundName,
                StringComparison.Ordinal
            );

            lblFeeCategory.Visible = isLocalFund;
            cboFeeCategory.Visible = isLocalFund;

            if (isLocalFund)
            {
                btnCancel.Location = new Point(174, 318);
                btnSave.Location = new Point(272, 318);
                ClientSize = new Size(420, 384);
            }
            else
            {
                btnCancel.Location = new Point(174, 274);
                btnSave.Location = new Point(272, 274);
                ClientSize = new Size(420, 340);
            }
        }
    }

    public class PaymentDetailsDialog : Form
    {
        public PaymentDetailsDialog(CollectorTransactionItem tx, EmployeeSession session, string headingText = "Payment details & official receipt")
        {
            Text = "Official Receipt - " + (tx.OfficialReceipt ?? "");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(460, 410);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9f);

            Label lblTitle = new Label
            {
                Text = headingText,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(24, 20),
                AutoSize = true
            };

            Label lblStatus = new Label
            {
                Text = tx.Status ?? "Recorded",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = VaultifyTheme.PrimaryTeal,
                BackColor = VaultifyTheme.SoftMintBg,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(76, 22),
                Location = new Point(360, 22)
            };

            RoundedPanel receiptCard = new RoundedPanel
            {
                FillColor = Color.FromArgb(248, 250, 251),
                BorderColor = VaultifyTheme.CardBorder,
                CornerRadius = 10,
                Location = new Point(24, 62),
                Size = new Size(412, 274)
            };

            Label lblReceiptHeader = new Label
            {
                Text = "MUNICIPALITY OF SUBIC · OFFICIAL RECEIPT",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = VaultifyTheme.PrimaryTeal,
                Location = new Point(18, 16),
                AutoSize = true
            };

            receiptCard.Controls.Add(lblReceiptHeader);
            AddDetailRow(receiptCard, 48, "Official Receipt #", tx.OfficialReceipt, true);
            AddDetailRow(receiptCard, 80, "Taxpayer", tx.Taxpayer, true);
            AddDetailRow(receiptCard, 112, "Collection Fund", tx.Category, false);
            AddDetailRow(receiptCard, 144, "Category", string.IsNullOrWhiteSpace(tx.FeeCategory) ? "—" : tx.FeeCategory, !string.IsNullOrWhiteSpace(tx.FeeCategory));
            AddDetailRow(receiptCard, 176, "Time Recorded", tx.TimeText, false);
            AddDetailRow(receiptCard, 208, "Collected By", session != null ? session.FullName : "Collection User", false);
            AddDetailRow(receiptCard, 240, "Amount Paid", "₱" + tx.Amount.ToString("N2"), true, VaultifyTheme.PrimaryTeal);

            PillButton btnCopy = new PillButton
            {
                Text = "Copy receipt",
                Style = PillButtonStyle.Outlined,
                Location = new Point(214, 354),
                Size = new Size(116, 36)
            };
            btnCopy.Click += (s, e) =>
            {
                string receiptText =
                    "MUNICIPALITY OF SUBIC - OFFICIAL RECEIPT\r\n" +
                    "OR Number: " + tx.OfficialReceipt + "\r\n" +
                    "Taxpayer: " + tx.Taxpayer + "\r\n" +
                    "Fund: " + tx.Category + "\r\n" +
                    "Category: " + (string.IsNullOrWhiteSpace(tx.FeeCategory) ? "N/A" : tx.FeeCategory) + "\r\n" +
                    "Amount Paid: PHP " + tx.Amount.ToString("N2") + "\r\n" +
                    "Time: " + tx.TimeText + "\r\n" +
                    "Collected By: " + (session != null ? session.FullName : "Collection User") + "\r\n" +
                    "Status: " + (tx.Status ?? "Recorded");
                Clipboard.SetText(receiptText);
                MessageBox.Show("Official receipt details copied to clipboard.", "Receipt Copied", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            PillButton btnClose = new PillButton
            {
                Text = "Close",
                Style = PillButtonStyle.PrimaryTeal,
                Location = new Point(338, 354),
                Size = new Size(98, 36)
            };
            btnClose.Click += (s, e) => Close();

            Controls.AddRange(new Control[] { lblTitle, lblStatus, receiptCard, btnCopy, btnClose });
        }

        private void AddDetailRow(Control parent, int y, string label, string value, bool boldValue, Color? valueColor = null)
        {
            Label lblKey = new Label
            {
                Text = label,
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = VaultifyTheme.TextSecondary,
                Location = new Point(18, y),
                Size = new Size(125, 20)
            };
            Label lblVal = new Label
            {
                Text = value ?? "—",
                Font = new Font("Segoe UI", 8.75f, boldValue ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = valueColor ?? VaultifyTheme.TextPrimary,
                Location = new Point(148, y),
                Size = new Size(246, 20),
                TextAlign = ContentAlignment.MiddleRight,
                AutoEllipsis = true
            };
            parent.Controls.AddRange(new Control[] { lblKey, lblVal });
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

    public enum TaxpayerDialogMode
    {
        Create,
        View,
        Edit
    }

    public class TaxpayerProfileDialog : Form
    {
        private static readonly string[] SubicBarangays = new[]
        {
            "Aningway Sacatihan",
            "Asinan Poblacion",
            "Asinan Proper",
            "Baraca-Camachile",
            "Batiawan",
            "Calapandayan",
            "Calapacuan",
            "Cawag",
            "Ilwas",
            "Mangan-Vaca",
            "Matain",
            "Naugsol",
            "Pamatawan",
            "San Isidro",
            "Santo Tomas",
            "Wawandue"
        };

        private TaxpayerDialogMode currentMode;
        private readonly TaxpayerProfile existingProfile;

        private Label lblTitle;
        private Label lblSubtitle;
        private TextBox txtTaxpayerId;
        private TextBox txtFullName;
        private ComboBox cboTaxpayerType;
        private TextBox txtAddress;
        private ComboBox cboBarangay;
        private DateTimePicker dtpDob;
        private ComboBox cboSex;
        private TextBox txtContact;
        private TextBox txtEmail;
        private TextBox txtDateRegistered;
        private ComboBox cboStatus;
        private PillButton btnCancel;
        private PillButton btnPrimary;

        public TaxpayerProfile ResultProfile { get; private set; }
        public bool IsNewRecord => existingProfile == null;

        public TaxpayerProfileDialog(string generatedTaxpayerId)
            : this(null, TaxpayerDialogMode.Create, generatedTaxpayerId)
        {
        }

        public TaxpayerProfileDialog(TaxpayerProfile existing, TaxpayerDialogMode mode)
            : this(existing, mode, existing != null ? existing.TaxpayerId : "")
        {
        }

        private TaxpayerProfileDialog(TaxpayerProfile existing, TaxpayerDialogMode mode, string taxpayerIdText)
        {
            existingProfile = existing;
            currentMode = mode;

            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(560, 560);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9f);

            lblTitle = new Label
            {
                Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextPrimary,
                Location = new Point(24, 18),
                AutoSize = true
            };

            lblSubtitle = new Label
            {
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = VaultifyTheme.TextSecondary,
                Location = new Point(24, 46),
                AutoSize = true
            };

            // Row 1: Taxpayer ID (read-only) | Date Registered (read-only)
            Label lblId = MakeFieldLabel("Taxpayer ID", 24, 78);
            txtTaxpayerId = new TextBox
            {
                Location = new Point(24, 98),
                Width = 248,
                ReadOnly = true,
                TabStop = false,
                BackColor = Color.FromArgb(244, 247, 248),
                ForeColor = VaultifyTheme.TextPrimary,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Text = taxpayerIdText
            };

            Label lblReg = MakeFieldLabel("Date Registered", 288, 78);
            DateTime regDate = existing != null ? existing.DateRegistered : DateTime.Now;
            txtDateRegistered = new TextBox
            {
                Location = new Point(288, 98),
                Width = 248,
                ReadOnly = true,
                TabStop = false,
                BackColor = Color.FromArgb(244, 247, 248),
                ForeColor = VaultifyTheme.TextSecondary,
                Font = new Font("Segoe UI", 9.5f),
                Text = regDate.ToString("MMM d, yyyy") + " \u00B7 " + regDate.ToString("h:mm tt"),
                Tag = regDate
            };

            // Row 2: Full Name (full width)
            Label lblName = MakeFieldLabel("Full Name *", 24, 134);
            txtFullName = new TextBox
            {
                Location = new Point(24, 154),
                Width = 512,
                Font = new Font("Segoe UI", 9.5f),
                Text = existing != null ? existing.FullName : ""
            };

            // Row 3: Taxpayer Type | Account Status
            Label lblType = MakeFieldLabel("Taxpayer Type *", 24, 190);
            cboTaxpayerType = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(24, 210),
                Width = 248,
                Font = new Font("Segoe UI", 9.5f)
            };
            cboTaxpayerType.Items.AddRange(new object[]
            {
                "Individual",
                "Business",
                "Government / Institutional"
            });
            cboTaxpayerType.SelectedItem = existing != null && cboTaxpayerType.Items.Contains(existing.TaxpayerType)
                ? existing.TaxpayerType
                : "Individual";

            Label lblStatus = MakeFieldLabel("Account Status *", 288, 190);
            cboStatus = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(288, 210),
                Width = 248,
                Font = new Font("Segoe UI", 9.5f)
            };
            cboStatus.Items.AddRange(new object[] { "Active", "Inactive" });
            cboStatus.SelectedItem = existing != null && string.Equals(existing.AccountStatus, "Inactive", StringComparison.OrdinalIgnoreCase)
                ? "Inactive"
                : "Active";

            // Row 4: Complete Address
            Label lblAddress = MakeFieldLabel("Complete Address *", 24, 246);
            txtAddress = new TextBox
            {
                Location = new Point(24, 266),
                Width = 512,
                Height = 46,
                Multiline = true,
                Font = new Font("Segoe UI", 9.5f),
                Text = existing != null ? existing.CompleteAddress : ""
            };

            // Row 5: Barangay (searchable dropdown) | Sex
            Label lblBrgy = MakeFieldLabel("Barangay (type to search) *", 24, 322);
            cboBarangay = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDown,
                AutoCompleteMode = AutoCompleteMode.SuggestAppend,
                AutoCompleteSource = AutoCompleteSource.ListItems,
                Location = new Point(24, 342),
                Width = 248,
                Font = new Font("Segoe UI", 9.5f)
            };
            cboBarangay.Items.AddRange(SubicBarangays);
            if (existing != null && !string.IsNullOrWhiteSpace(existing.Barangay))
            {
                cboBarangay.Text = existing.Barangay;
            }

            Label lblSex = MakeFieldLabel("Sex", 288, 322);
            cboSex = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(288, 342),
                Width = 248,
                Font = new Font("Segoe UI", 9.5f)
            };
            cboSex.Items.AddRange(new object[] { "Male", "Female", "Prefer not to say" });
            cboSex.SelectedItem = existing != null && cboSex.Items.Contains(existing.Sex)
                ? existing.Sex
                : "Prefer not to say";

            // Row 6: Date of Birth | Contact Number
            Label lblDob = MakeFieldLabel("Date of Birth", 24, 378);
            dtpDob = new DateTimePicker
            {
                Location = new Point(24, 398),
                Width = 248,
                Font = new Font("Segoe UI", 9.5f),
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "MMMM d, yyyy",
                ShowCheckBox = true,
                MaxDate = DateTime.Today
            };
            if (existing != null)
            {
                if (existing.DateOfBirth.HasValue)
                {
                    dtpDob.Value = existing.DateOfBirth.Value <= DateTime.Today ? existing.DateOfBirth.Value : DateTime.Today;
                    dtpDob.Checked = true;
                }
                else
                {
                    dtpDob.Value = new DateTime(1990, 1, 1);
                    dtpDob.Checked = false;
                }
            }
            else
            {
                dtpDob.Value = new DateTime(1990, 1, 1);
                dtpDob.Checked = true;
            }

            Label lblContact = MakeFieldLabel("Contact Number", 288, 378);
            txtContact = new TextBox
            {
                Location = new Point(288, 398),
                Width = 248,
                Font = new Font("Segoe UI", 9.5f),
                Text = existing != null ? existing.ContactNumber : ""
            };

            // Row 7: Email Address
            Label lblEmail = MakeFieldLabel("Email Address", 24, 434);
            txtEmail = new TextBox
            {
                Location = new Point(24, 454),
                Width = 512,
                Font = new Font("Segoe UI", 9.5f),
                Text = existing != null ? existing.EmailAddress : ""
            };

            // Divider line
            Panel divider = new Panel
            {
                Location = new Point(24, 494),
                Size = new Size(512, 1),
                BackColor = VaultifyTheme.RowDivider
            };

            // Buttons
            btnCancel = new PillButton
            {
                Style = PillButtonStyle.Outlined,
                Location = new Point(292, 508),
                Size = new Size(106, 36)
            };
            btnCancel.Click += (s, e) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };

            btnPrimary = new PillButton
            {
                Style = PillButtonStyle.PrimaryTeal,
                Location = new Point(406, 508),
                Size = new Size(130, 36)
            };
            btnPrimary.Click += OnPrimaryButtonClick;

            Controls.AddRange(new Control[]
            {
                lblTitle, lblSubtitle,
                lblId, txtTaxpayerId, lblReg, txtDateRegistered,
                lblName, txtFullName,
                lblType, cboTaxpayerType, lblStatus, cboStatus,
                lblAddress, txtAddress,
                lblBrgy, cboBarangay, lblSex, cboSex,
                lblDob, dtpDob, lblContact, txtContact,
                lblEmail, txtEmail,
                divider, btnCancel, btnPrimary
            });

            ApplyModeState();
        }

        private Label MakeFieldLabel(string text, int x, int y)
        {
            return new Label
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true,
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
                ForeColor = VaultifyTheme.TextSecondary
            };
        }

        private void ApplyModeState()
        {
            bool editable = currentMode != TaxpayerDialogMode.View;

            if (currentMode == TaxpayerDialogMode.Create)
            {
                Text = "Create Taxpayer Profile";
                lblTitle.Text = "New taxpayer profile";
                lblSubtitle.Text = "Register a shared taxpayer record accessible to Collectors and Assessors.";
                btnCancel.Text = "Cancel";
                btnPrimary.Text = "Save profile";
            }
            else if (currentMode == TaxpayerDialogMode.View)
            {
                Text = "Taxpayer Profile \u00B7 " + txtTaxpayerId.Text;
                lblTitle.Text = "Taxpayer profile";
                lblSubtitle.Text = "Read-only profile details. Click Edit profile to make changes.";
                btnCancel.Text = "Close";
                btnPrimary.Text = "Edit profile";
            }
            else
            {
                Text = "Edit Taxpayer Profile \u00B7 " + txtTaxpayerId.Text;
                lblTitle.Text = "Edit taxpayer profile";
                lblSubtitle.Text = "Update taxpayer details. Taxpayer ID and Date Registered cannot be changed.";
                btnCancel.Text = "Cancel";
                btnPrimary.Text = "Save changes";
            }

            txtFullName.ReadOnly = !editable;
            cboTaxpayerType.Enabled = editable;
            txtAddress.ReadOnly = !editable;
            cboBarangay.Enabled = editable;
            dtpDob.Enabled = editable;
            cboSex.Enabled = editable;
            txtContact.ReadOnly = !editable;
            txtEmail.ReadOnly = !editable;
            cboStatus.Enabled = editable;

            Color fieldBg = editable ? Color.White : Color.FromArgb(248, 250, 251);
            txtFullName.BackColor = fieldBg;
            txtAddress.BackColor = fieldBg;
            txtContact.BackColor = fieldBg;
            txtEmail.BackColor = fieldBg;
            ActiveControl = editable ? (Control)txtFullName : btnPrimary;
            txtTaxpayerId.SelectionLength = 0;
        }

        private void OnPrimaryButtonClick(object sender, EventArgs e)
        {
            if (currentMode == TaxpayerDialogMode.View)
            {
                currentMode = TaxpayerDialogMode.Edit;
                ApplyModeState();
                txtFullName.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(txtFullName.Text))
            {
                MessageBox.Show("Full Name is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtFullName.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(txtAddress.Text))
            {
                MessageBox.Show("Complete Address is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtAddress.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(cboBarangay.Text))
            {
                MessageBox.Show("Please select or enter a Barangay.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cboBarangay.Focus();
                return;
            }

            string email = txtEmail.Text.Trim();
            if (!string.IsNullOrEmpty(email) && (!email.Contains("@") || !email.Contains(".")))
            {
                MessageBox.Show("Please enter a valid Email Address or leave it blank.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtEmail.Focus();
                return;
            }

            ResultProfile = new TaxpayerProfile
            {
                InternalId = existingProfile != null ? existingProfile.InternalId : 0,
                TaxpayerId = txtTaxpayerId.Text.Trim(),
                FullName = txtFullName.Text.Trim(),
                TaxpayerType = cboTaxpayerType.SelectedItem.ToString(),
                CompleteAddress = txtAddress.Text.Trim(),
                Barangay = cboBarangay.Text.Trim(),
                DateOfBirth = dtpDob.Checked ? (DateTime?)dtpDob.Value.Date : null,
                Sex = cboSex.SelectedItem.ToString(),
                ContactNumber = txtContact.Text.Trim(),
                EmailAddress = email,
                DateRegistered = (DateTime)txtDateRegistered.Tag,
                AccountStatus = cboStatus.SelectedItem.ToString()
            };

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}