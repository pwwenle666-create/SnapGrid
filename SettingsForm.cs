using System;
using System.Drawing;
using System.Windows.Forms;

namespace SnapGrid
{
    public class SettingsForm : Form
    {
        private readonly AppConfig config;
        private ComboBox cboGrid;
        private ComboBox cboGap;
        private ComboBox cboOverlayHotkey;
        private CheckBox chkEnableOverlayHotkey;
        private CheckBox chkEnableAltMouseDrag;
        private CheckBox chkEnableAltA;
        private CheckBox chkAutoStart;
        private ListBox lstSnapshots;
        private Button btnDeleteSnap;

        public SettingsForm(AppConfig config)
        {
            this.config = config;
            InitializeUi();
            LoadValues();
        }

        private void InitializeUi()
        {
            Text = "SnapGrid 灵动分屏 - 设置";
            Size = new Size(460, 500);
            try
            {
                Icon appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (appIcon != null)
                {
                    Icon = appIcon;
                }
            }
            catch
            {
            }
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            TopMost = true;
            Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular);
            BackColor = Color.FromArgb(248, 250, 252);

            int lblX = 24;
            int ctrlX = 160;
            int y = 24;

            Label lblGrid = new Label();
            lblGrid.Text = "自由网格密度：";
            lblGrid.Location = new Point(lblX, y + 4);
            lblGrid.AutoSize = true;

            cboGrid = new ComboBox();
            cboGrid.DropDownStyle = ComboBoxStyle.DropDownList;
            cboGrid.Location = new Point(ctrlX, y);
            cboGrid.Width = 250;
            cboGrid.Items.Add("6 × 4（推荐，灵活顺手）");
            cboGrid.Items.Add("8 × 4（宽屏推荐）");
            cboGrid.Items.Add("12 × 6（精细分屏）");
            y += 40;

            Label lblGap = new Label();
            lblGap.Text = "窗口留白间隙：";
            lblGap.Location = new Point(lblX, y + 4);
            lblGap.AutoSize = true;

            cboGap = new ComboBox();
            cboGap.DropDownStyle = ComboBoxStyle.DropDownList;
            cboGap.Location = new Point(ctrlX, y);
            cboGap.Width = 250;
            cboGap.Items.Add("0 px（无缝紧贴）");
            cboGap.Items.Add("4 px（微距）");
            cboGap.Items.Add("6 px（推荐）");
            cboGap.Items.Add("12 px（舒展留白）");
            y += 42;

            Label lblHotkey = new Label();
            lblHotkey.Text = "呼出画框热键：";
            lblHotkey.Location = new Point(lblX, y + 4);
            lblHotkey.AutoSize = true;

            cboOverlayHotkey = new ComboBox();
            cboOverlayHotkey.DropDownStyle = ComboBoxStyle.DropDownList;
            cboOverlayHotkey.Location = new Point(ctrlX, y);
            cboOverlayHotkey.Width = 250;
            cboOverlayHotkey.Items.Add("Alt + Space（默认）");
            cboOverlayHotkey.Items.Add("Alt + Q（避免与系统菜单冲突）");
            y += 38;

            chkEnableOverlayHotkey = new CheckBox();
            chkEnableOverlayHotkey.Text = "启用呼出画框网格快捷键";
            chkEnableOverlayHotkey.Location = new Point(lblX, y);
            chkEnableOverlayHotkey.AutoSize = true;
            y += 30;

            chkEnableAltMouseDrag = new CheckBox();
            chkEnableAltMouseDrag.Text = "启用 Alt + 鼠标中键/右键 随手画框（推荐）";
            chkEnableAltMouseDrag.Location = new Point(lblX, y);
            chkEnableAltMouseDrag.AutoSize = true;
            y += 30;

            chkEnableAltA = new CheckBox();
            chkEnableAltA.Text = "启用快捷键 Alt + A（一键自动拼图并循环布局）";
            chkEnableAltA.Location = new Point(lblX, y);
            chkEnableAltA.AutoSize = true;
            y += 30;

            chkAutoStart = new CheckBox();
            chkAutoStart.Text = "开机自动启动 SnapGrid（静默驻留托盘）";
            chkAutoStart.Location = new Point(lblX, y);
            chkAutoStart.AutoSize = true;
            y += 40;

            Label lblSnaps = new Label();
            lblSnaps.Text = "已保存的布局快照：";
            lblSnaps.Location = new Point(lblX, y);
            lblSnaps.AutoSize = true;
            y += 26;

            lstSnapshots = new ListBox();
            lstSnapshots.Location = new Point(lblX, y);
            lstSnapshots.Size = new Size(288, 92);

            btnDeleteSnap = new Button();
            btnDeleteSnap.Text = "删除选中";
            btnDeleteSnap.Location = new Point(324, y);
            btnDeleteSnap.Size = new Size(88, 32);
            btnDeleteSnap.Click += BtnDeleteSnap_Click;
            y += 108;

            Button btnSave = new Button();
            btnSave.Text = "保存并生效";
            btnSave.DialogResult = DialogResult.OK;
            btnSave.Location = new Point(216, y);
            btnSave.Size = new Size(104, 34);
            btnSave.Click += BtnSave_Click;

            Button btnCancel = new Button();
            btnCancel.Text = "取消";
            btnCancel.DialogResult = DialogResult.Cancel;
            btnCancel.Location = new Point(330, y);
            btnCancel.Size = new Size(82, 34);

            Controls.Add(lblGrid);
            Controls.Add(cboGrid);
            Controls.Add(lblGap);
            Controls.Add(cboGap);
            Controls.Add(lblHotkey);
            Controls.Add(cboOverlayHotkey);
            Controls.Add(chkEnableOverlayHotkey);
            Controls.Add(chkEnableAltMouseDrag);
            Controls.Add(chkEnableAltA);
            Controls.Add(chkAutoStart);
            Controls.Add(lblSnaps);
            Controls.Add(lstSnapshots);
            Controls.Add(btnDeleteSnap);
            Controls.Add(btnSave);
            Controls.Add(btnCancel);

            AcceptButton = btnSave;
            CancelButton = btnCancel;
        }

        private void LoadValues()
        {
            if (config.GridCols == 8 && config.GridRows == 4)
            {
                cboGrid.SelectedIndex = 1;
            }
            else if (config.GridCols == 12 && config.GridRows == 6)
            {
                cboGrid.SelectedIndex = 2;
            }
            else
            {
                cboGrid.SelectedIndex = 0;
            }

            if (config.GapPx == 0) cboGap.SelectedIndex = 0;
            else if (config.GapPx == 4) cboGap.SelectedIndex = 1;
            else if (config.GapPx == 12) cboGap.SelectedIndex = 3;
            else cboGap.SelectedIndex = 2;

            cboOverlayHotkey.SelectedIndex = (config.OverlayHotkey == "Alt+Q") ? 1 : 0;
            chkEnableOverlayHotkey.Checked = config.EnableOverlayHotkey;
            chkEnableAltMouseDrag.Checked = config.EnableAltMouseDrag;
            chkEnableAltA.Checked = config.EnableAltA;
            chkAutoStart.Checked = AppConfig.GetAutoStart();

            ReloadSnapshotList();
        }

        private void ReloadSnapshotList()
        {
            lstSnapshots.Items.Clear();
            for (int i = 0; i < config.Snapshots.Count; i++)
            {
                LayoutSnapshot s = config.Snapshots[i];
                lstSnapshots.Items.Add(string.Format("{0}（{1} 个窗口）", s.Name, s.Items.Count));
            }
            btnDeleteSnap.Enabled = config.Snapshots.Count > 0;
        }

        private void BtnDeleteSnap_Click(object sender, EventArgs e)
        {
            int idx = lstSnapshots.SelectedIndex;
            if (idx >= 0 && idx < config.Snapshots.Count)
            {
                config.Snapshots.RemoveAt(idx);
                ReloadSnapshotList();
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (cboGrid.SelectedIndex == 1)
            {
                config.GridCols = 8;
                config.GridRows = 4;
            }
            else if (cboGrid.SelectedIndex == 2)
            {
                config.GridCols = 12;
                config.GridRows = 6;
            }
            else
            {
                config.GridCols = 6;
                config.GridRows = 4;
            }

            switch (cboGap.SelectedIndex)
            {
                case 0: config.GapPx = 0; break;
                case 1: config.GapPx = 4; break;
                case 3: config.GapPx = 12; break;
                default: config.GapPx = 6; break;
            }

            config.OverlayHotkey = (cboOverlayHotkey.SelectedIndex == 1) ? "Alt+Q" : "Alt+Space";
            config.EnableOverlayHotkey = chkEnableOverlayHotkey.Checked;
            config.EnableAltMouseDrag = chkEnableAltMouseDrag.Checked;
            config.EnableAltA = chkEnableAltA.Checked;
            config.Save();
            AppConfig.SetAutoStart(chkAutoStart.Checked);
        }
    }
}
