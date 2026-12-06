#nullable enable
namespace Library.Desktop;
partial class FrmMain
{
    private System.ComponentModel.IContainer? components = null;
    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }
    private Label welcomeLabel = null!;
    private Button logoutButton = null!;
    private TabControl tabs = null!;
    private TabPage circulationTab = null!;
    private Controls.UcBorrowing circulationControl = null!;
    private TabPage returnTab = null!;
    private Controls.UcReturn returnControl = null!;
    private TabPage catalogTab = null!;
    private Controls.UcBookManagement catalogControl = null!;
    private TabPage copiesTab = null!;
    private Controls.UcCopyManagement copiesControl = null!;
    private TabPage accountsTab = null!;
    private Controls.UcStaffManagement accountsControl = null!;
    private TabPage operationsTab = null!;
    private Controls.UcReaderManagement readerManagementControl = null!;
    private TabPage historyTab = null!;
    private Controls.UcLoanHistory historyControl = null!;
    private TabPage metadataTab = null!;
    private Controls.MetadataControl metadataControl = null!;
    private TabPage policyTab = null!;
    private Controls.UcPolicyManagement policyControl = null!;

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        SuspendLayout();
        welcomeLabel = new Label();
        welcomeLabel.Name = "welcomeLabel";
        welcomeLabel.Location = new Point(25, 20);
        welcomeLabel.Size = new Size(1000, 27);
        welcomeLabel.Text = "THƯ VIỆN ĐẠI HỌC · BÀN LÀM VIỆC THỦ THƯ";
        welcomeLabel.AutoEllipsis = true;
        welcomeLabel.Size = new Size(850, 27);
        logoutButton = new Button();
        logoutButton.Name = "logoutButton";
        logoutButton.Location = new Point(970, 16);
        logoutButton.Size = new Size(150, 36);
        logoutButton.Text = "Đăng xuất";
        logoutButton.BackColor = Color.FromArgb(48, 78, 56);
        logoutButton.ForeColor = Color.White;
        logoutButton.FlatStyle = FlatStyle.Flat;
        logoutButton.FlatAppearance.BorderSize = 0;
        logoutButton.Click += logoutButton_Click;
        
        tabs = new TabControl();
        tabs.Name = "tabs";
        tabs.Location = new Point(18, 65);
        tabs.Size = new Size(1110, 795);
        tabs.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        circulationTab = new TabPage("Mượn / Trả");
        circulationTab.Name = "circulationTab";
        circulationControl = new Controls.UcBorrowing();
        circulationControl.Dock = DockStyle.Fill;
        circulationTab.Controls.Add(circulationControl);
        tabs.TabPages.Add(circulationTab);
        returnTab = new TabPage("Trả sách");
        returnTab.Name = "returnTab";
        returnControl = new Controls.UcReturn();
        returnControl.Dock = DockStyle.Fill;
        returnTab.Controls.Add(returnControl);
        tabs.TabPages.Add(returnTab);
        catalogTab = new TabPage("Đầu sách");
        catalogTab.Name = "catalogTab";
        catalogControl = new Controls.UcBookManagement();
        catalogControl.Dock = DockStyle.Fill;
        catalogTab.Controls.Add(catalogControl);
        tabs.TabPages.Add(catalogTab);
        copiesTab = new TabPage("Bản sao");
        copiesTab.Name = "copiesTab";
        copiesControl = new Controls.UcCopyManagement();
        copiesControl.Dock = DockStyle.Fill;
        copiesTab.Controls.Add(copiesControl);
        tabs.TabPages.Add(copiesTab);
        accountsTab = new TabPage("Tài khoản");
        accountsTab.Name = "accountsTab";
        accountsControl = new Controls.UcStaffManagement();
        accountsControl.Dock = DockStyle.Fill;
        accountsTab.Controls.Add(accountsControl);
        tabs.TabPages.Add(accountsTab);
        operationsTab = new TabPage("Độc giả / Phí / Báo cáo");
        operationsTab.Name = "operationsTab";
        readerManagementControl = new Controls.UcReaderManagement();
        readerManagementControl.Dock = DockStyle.Fill;
        operationsTab.Controls.Add(readerManagementControl);
        tabs.TabPages.Add(operationsTab);
        historyTab = new TabPage("Lịch sử / Quá hạn");
        historyTab.Name = "historyTab";
        historyControl = new Controls.UcLoanHistory();
        historyControl.Dock = DockStyle.Fill;
        historyTab.Controls.Add(historyControl);
        tabs.TabPages.Add(historyTab);
        metadataTab = new TabPage("Danh mục");
        metadataTab.Name = "metadataTab";
        metadataControl = new Controls.MetadataControl();
        metadataControl.Dock = DockStyle.Fill;
        metadataTab.Controls.Add(metadataControl);
        tabs.TabPages.Add(metadataTab);
        policyTab = new TabPage("Chính sách");
        policyTab.Name = "policyTab";
        policyControl = new Controls.UcPolicyManagement();
        policyControl.Dock = DockStyle.Fill;
        policyTab.Controls.Add(policyControl);
        tabs.TabPages.Add(policyTab);

        AutoScaleMode = AutoScaleMode.Font;
        Font = new Font("Segoe UI", 10F);
        BackColor = Color.FromArgb(248, 248, 242);
        ForeColor = Color.FromArgb(36, 56, 47);
        ClientSize = new Size(1150, 890);
        Name = "FrmMain";
        Text = "Thư viện Đại học";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(900, 760);
        Controls.Add(welcomeLabel);
        Controls.Add(logoutButton);
        Controls.Add(tabs);

        Load += FrmMain_Load;
        tabs.SelectedIndexChanged += tabs_SelectedIndexChanged;
        circulationControl.Name = "circulationControl";
        circulationControl.Load += circulationControl_Load;
        returnControl.Name = "returnControl";
        returnControl.Load += returnControl_Load;
        catalogControl.Name = "catalogControl";
        catalogControl.Load += catalogControl_Load;
        copiesControl.Name = "copiesControl";
        copiesControl.Load += copiesControl_Load;
        accountsControl.Name = "accountsControl";
        accountsControl.Load += accountsControl_Load;
        readerManagementControl.Name = "readerManagementControl";
        readerManagementControl.Load += readerManagementControl_Load;
        historyControl.Name = "historyControl";
        historyControl.Load += historyControl_Load;
        metadataControl.Name = "metadataControl";
        metadataControl.Load += metadataControl_Load;
        policyControl.Name = "policyControl";
        policyControl.Load += policyControl_Load;
        ResumeLayout(false);
        PerformLayout();
    }
}
