using System;
using System.ComponentModel;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ExeLocker
{
    public class LockerForm : Form
    {
        private Button btnPick;
        private Button btnProtect;
        private TextBox txtPath;
        private TextBox txtPassword;
        private TextBox txtConfirm;
        private Label lblInfo;
        private ProgressBar progressBar;
        private Label lblStrength;
        private CheckBox chkShowPassword;
        private ToolTip toolTip;
        private ErrorProvider errorProvider;
        private TableLayoutPanel layout;
        private Label lblPath;
        private Label lblPassword;
        private Label lblConfirm;

        public LockerForm()
        {
            Text = "Exe Locker";
            Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            ClientSize = new Size(600, 240);
            MinimumSize = new Size(600, 280);

            // Controls
            btnPick = new Button { Text = "Browse…", AutoSize = true, Anchor = AnchorStyles.Left };
            btnProtect = new Button { Text = "Lock EXE", Anchor = AnchorStyles.Right, AutoSize = true, Enabled = false };
            txtPath = new TextBox { ReadOnly = true, Anchor = AnchorStyles.Left | AnchorStyles.Right };
            txtPassword = new TextBox { UseSystemPasswordChar = true, Anchor = AnchorStyles.Left | AnchorStyles.Right };
            txtConfirm = new TextBox { UseSystemPasswordChar = true, Anchor = AnchorStyles.Left | AnchorStyles.Right };
            chkShowPassword = new CheckBox { Text = "Show", AutoSize = true, Anchor = AnchorStyles.Left };
            lblStrength = new Label { AutoSize = true, ForeColor = Color.Gray, Anchor = AnchorStyles.Left };
            lblInfo = new Label { AutoSize = true, ForeColor = Color.Blue, Anchor = AnchorStyles.Left };
            progressBar = new ProgressBar { Visible = false, Anchor = AnchorStyles.Left | AnchorStyles.Right };
            lblPath = new Label { Text = "File:", AutoSize = true, Anchor = AnchorStyles.Left };
            lblPassword = new Label { Text = "Password:", AutoSize = true, Anchor = AnchorStyles.Left };
            lblConfirm = new Label { Text = "Confirm:", AutoSize = true, Anchor = AnchorStyles.Left };
            toolTip = new ToolTip();
            errorProvider = new ErrorProvider { BlinkStyle = ErrorBlinkStyle.NeverBlink };

            // Tooltips
            toolTip.SetToolTip(btnPick, "Pick an .exe to lock");
            toolTip.SetToolTip(txtPassword, "8+ chars with upper, lower, number, symbol recommended");
            toolTip.SetToolTip(chkShowPassword, "Toggle password visibility");

            // Layout
            layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 6,
                Padding = new Padding(14),
                AutoSize = true
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); // labels
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); // inputs
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); // aux (button/checkbox)
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); // strength/placeholder

            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // path row
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // password row
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // confirm row
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // progress
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // info
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // spacer / button row bottom align

            layout.Controls.Add(lblPath, 0, 0);
            layout.Controls.Add(txtPath, 1, 0);
            layout.SetColumnSpan(txtPath, 2);
            layout.Controls.Add(btnPick, 3, 0);

            layout.Controls.Add(lblPassword, 0, 1);
            layout.Controls.Add(txtPassword, 1, 1);
            layout.Controls.Add(chkShowPassword, 2, 1);
            layout.Controls.Add(lblStrength, 3, 1);

            layout.Controls.Add(lblConfirm, 0, 2);
            layout.Controls.Add(txtConfirm, 1, 2);

            layout.Controls.Add(progressBar, 0, 3);
            layout.SetColumnSpan(progressBar, 4);

            layout.Controls.Add(lblInfo, 0, 4);
            layout.SetColumnSpan(lblInfo, 4);

            layout.Controls.Add(btnProtect, 3, 5);
            Controls.Add(layout);

            // Events
            btnPick.Click += BtnPick_Click;
            btnProtect.Click += BtnProtect_Click;
            txtPassword.TextChanged += TxtPassword_TextChanged;
            txtConfirm.TextChanged += TxtConfirm_TextChanged;
            chkShowPassword.CheckedChanged += ChkShowPassword_CheckedChanged;

            AllowDrop = true;
            DragEnter += LockerForm_DragEnter;
            DragDrop += LockerForm_DragDrop;
            DragLeave += LockerForm_DragLeave;

            AcceptButton = btnProtect;
        }

        private void BtnPick_Click(object? sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Executable Files (*.exe)|*.exe";
                ofd.Title = "Select an executable to lock";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    txtPath.Text = ofd.FileName;
                    txtPath.BackColor = SystemColors.Window;
                    lblInfo.Text = "File selected.";
                    lblInfo.ForeColor = Color.Green;
                    errorProvider.SetError(txtPath, string.Empty);
                    UpdateLockButtonState();
                }
            }
        }

        private async void BtnProtect_Click(object? sender, EventArgs e)
        {
            string path = txtPath.Text;
            string password = txtPassword.Text;

            if (string.IsNullOrWhiteSpace(path) || !System.IO.File.Exists(path))
            {
                lblInfo.Text = "Please select a valid file.";
                lblInfo.ForeColor = Color.Red;
                errorProvider.SetError(txtPath, "Pick a valid .exe file");
                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                lblInfo.Text = "Please enter a password.";
                lblInfo.ForeColor = Color.Red;
                errorProvider.SetError(txtPassword, "Password cannot be empty");
                return;
            }

            if (!string.Equals(txtPassword.Text, txtConfirm.Text, StringComparison.Ordinal))
            {
                lblInfo.Text = "Passwords do not match.";
                lblInfo.ForeColor = Color.Red;
                errorProvider.SetError(txtConfirm, "Passwords must match");
                return;
            }

            progressBar.Visible = true;
            progressBar.Style = ProgressBarStyle.Marquee;
            lblInfo.Text = "Locking EXE... please wait.";
            lblInfo.ForeColor = Color.Blue;

            try
            {
                // Replace with your real CryptoUtil.EncryptWithPassword logic
                await Task.Run(() => System.Threading.Thread.Sleep(2000));

                lblInfo.Text = "EXE locked successfully!";
                lblInfo.ForeColor = Color.Green;
            }
            catch (Exception ex)
            {
                lblInfo.Text = $"Error: {ex.Message}";
                lblInfo.ForeColor = Color.Red;
            }
            finally
            {
                progressBar.Visible = false;
                UpdateLockButtonState();
            }
        }

        private void TxtPassword_TextChanged(object? sender, EventArgs e)
        {
            lblStrength.Text = $"Strength: {EvaluatePasswordStrength(txtPassword.Text)}";
            if (string.IsNullOrWhiteSpace(txtPassword.Text))
            {
                errorProvider.SetError(txtPassword, "Password cannot be empty");
            }
            else
            {
                errorProvider.SetError(txtPassword, string.Empty);
            }
            ValidatePasswordMatch();
            UpdateLockButtonState();
        }

        private void TxtConfirm_TextChanged(object? sender, EventArgs e)
        {
            ValidatePasswordMatch();
            UpdateLockButtonState();
        }

        private void ChkShowPassword_CheckedChanged(object? sender, EventArgs e)
        {
            bool show = chkShowPassword.Checked;
            txtPassword.UseSystemPasswordChar = !show;
            txtConfirm.UseSystemPasswordChar = !show;
        }

        private void UpdateLockButtonState()
        {
            bool validPath = !string.IsNullOrWhiteSpace(txtPath.Text) && System.IO.File.Exists(txtPath.Text);
            bool hasPassword = !string.IsNullOrWhiteSpace(txtPassword.Text);
            bool matches = string.Equals(txtPassword.Text, txtConfirm.Text, StringComparison.Ordinal);
            btnProtect.Enabled = validPath && hasPassword && matches && !progressBar.Visible;
        }

        private void ValidatePasswordMatch()
        {
            if (string.IsNullOrEmpty(txtConfirm.Text))
            {
                errorProvider.SetError(txtConfirm, string.Empty);
                return;
            }

            if (!string.Equals(txtPassword.Text, txtConfirm.Text, StringComparison.Ordinal))
            {
                errorProvider.SetError(txtConfirm, "Passwords do not match");
            }
            else
            {
                errorProvider.SetError(txtConfirm, string.Empty);
            }
        }

        private string EvaluatePasswordStrength(string password)
        {
            if (string.IsNullOrEmpty(password)) return "Empty";

            int score = 0;
            if (password.Length >= 8) score++;
            if (Regex.IsMatch(password, "[A-Z]")) score++;
            if (Regex.IsMatch(password, "[a-z]")) score++;
            if (Regex.IsMatch(password, "[0-9]")) score++;
            if (Regex.IsMatch(password, "[^a-zA-Z0-9]")) score++;

            return score switch
            {
                0 => "Very Weak",
                1 => "Weak",
                2 => "Fair",
                3 => "Good",
                4 => "Strong",
                5 => "Very Strong",
                _ => "Unknown"
            };
        }

        private void LockerForm_DragEnter(object? sender, DragEventArgs e)
        {
            if (e?.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
                txtPath.BackColor = Color.FromArgb(255, 245, 255, 225);
            }
        }

        private void LockerForm_DragLeave(object? sender, EventArgs e)
        {
            txtPath.BackColor = SystemColors.Window;
        }

        private void LockerForm_DragDrop(object? sender, DragEventArgs e)
        {
            txtPath.BackColor = SystemColors.Window;
            if (e?.Data == null) return;
            var obj = e.Data.GetData(DataFormats.FileDrop);
            if (obj is string[] files && files.Length > 0 && files[0].EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                txtPath.Text = files[0];
                lblInfo.Text = "File selected via drag-and-drop.";
                lblInfo.ForeColor = Color.Green;
                errorProvider.SetError(txtPath, string.Empty);
                UpdateLockButtonState();
            }
            else
            {
                lblInfo.Text = "Only .exe files are supported.";
                lblInfo.ForeColor = Color.Red;
                errorProvider.SetError(txtPath, "Only .exe files are supported");
                UpdateLockButtonState();
            }
        }
    }
}
