#nullable enable
namespace Library.Desktop.Controls;
partial class UcLoanHistory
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
    private Label heading = null!;
    private CheckBox overdueCheck = null!;
    private CheckBox activeCheck = null!;
    private CheckBox dateCheck = null!;
    private DateTimePicker fromDate = null!;
    private DateTimePicker toDate = null!;
    private Button searchButton = null!;
    private TextBox searchBox = null!;
    private DataGridView grid = null!;
    private Button prevButton = null!;
    private Button nextButton = null!;
    private Button renewButton = null!;
    private Label pageLabel = null!;
    private Label statusLabel = null!;

    private void InitializeComponent()
    {
        heading = new Label();
        overdueCheck = new CheckBox();
        activeCheck = new CheckBox();
        dateCheck = new CheckBox();
        fromDate = new DateTimePicker();
        toDate = new DateTimePicker();
        searchButton = new Button();
        searchBox = new TextBox();
        grid = new DataGridView();
        prevButton = new Button();
        nextButton = new Button();
        pageLabel = new Label();
        renewButton = new Button();
        statusLabel = new Label();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        SuspendLayout();
        // 
        // heading
        // 
        heading.AutoEllipsis = true;
        heading.Location = new Point(25, 20);
        heading.Name = "heading";
        heading.Size = new Size(900, 27);
        heading.TabIndex = 0;
        heading.Text = "LỊCH SỬ GIAO DỊCH VÀ SÁCH QUÁ HẠN";
        // 
        // overdueCheck
        // 
        overdueCheck.Location = new Point(25, 65);
        overdueCheck.Name = "overdueCheck";
        overdueCheck.Size = new Size(160, 28);
        overdueCheck.TabIndex = 1;
        overdueCheck.Text = "Chỉ quá hạn";
        overdueCheck.CheckedChanged += overdueCheck_CheckedChanged;
        // 
        // activeCheck
        // 
        activeCheck.Location = new Point(205, 65);
        activeCheck.Name = "activeCheck";
        activeCheck.Size = new Size(200, 28);
        activeCheck.TabIndex = 2;
        activeCheck.Text = "Chỉ đang mượn";
        activeCheck.CheckedChanged += activeCheck_CheckedChanged;
        // 
        // dateCheck
        // 
        dateCheck.Location = new Point(25, 100);
        dateCheck.Name = "dateCheck";
        dateCheck.Size = new Size(180, 28);
        dateCheck.TabIndex = 3;
        dateCheck.Text = "Lọc ngày mượn";
        dateCheck.CheckedChanged += dateCheck_CheckedChanged;
        // 
        // fromDate
        // 
        fromDate.Format = DateTimePickerFormat.Short;
        fromDate.Location = new Point(220, 100);
        fromDate.Name = "fromDate";
        fromDate.Size = new Size(210, 27);
        fromDate.TabIndex = 4;
        fromDate.ValueChanged += fromDate_ValueChanged;
        // 
        // toDate
        // 
        toDate.Format = DateTimePickerFormat.Short;
        toDate.Location = new Point(450, 100);
        toDate.Name = "toDate";
        toDate.Size = new Size(210, 27);
        toDate.TabIndex = 5;
        toDate.ValueChanged += toDate_ValueChanged;
        // 
        // searchButton
        // 
        searchButton.BackColor = Color.FromArgb(48, 78, 56);
        searchButton.FlatAppearance.BorderSize = 0;
        searchButton.FlatStyle = FlatStyle.Flat;
        searchButton.ForeColor = Color.White;
        searchButton.Location = new Point(700, 85);
        searchButton.Name = "searchButton";
        searchButton.Size = new Size(200, 38);
        searchButton.TabIndex = 6;
        searchButton.Text = "Tìm / tải lại";
        searchButton.UseVisualStyleBackColor = false;
        searchButton.Click += searchButton_Click;
        // 
        // searchBox
        // 
        searchBox.Location = new Point(25, 140);
        searchBox.Name = "searchBox";
        searchBox.PlaceholderText = "Độc giả, mã phiếu, mã bản sao, tên sách…";
        searchBox.Size = new Size(650, 27);
        searchBox.TabIndex = 7;
        searchBox.KeyDown += searchBox_KeyDown;
        // 
        // grid
        // 
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.None;
        grid.ColumnHeadersHeight = 25;
        grid.Location = new Point(25, 185);
        grid.MultiSelect = false;
        grid.Name = "grid";
        grid.ReadOnly = true;
        grid.RowHeadersVisible = false;
        grid.RowHeadersWidth = 45;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.Size = new Size(1020, 365);
        grid.TabIndex = 8;
        grid.CellContentClick += grid_CellContentClick;
        // 
        // prevButton
        // 
        prevButton.BackColor = Color.FromArgb(48, 78, 56);
        prevButton.FlatAppearance.BorderSize = 0;
        prevButton.FlatStyle = FlatStyle.Flat;
        prevButton.ForeColor = Color.White;
        prevButton.Location = new Point(25, 580);
        prevButton.Name = "prevButton";
        prevButton.Size = new Size(110, 38);
        prevButton.TabIndex = 9;
        prevButton.Text = "← Trước";
        prevButton.UseVisualStyleBackColor = false;
        prevButton.Click += prevButton_Click;
        // 
        // nextButton
        // 
        nextButton.BackColor = Color.FromArgb(48, 78, 56);
        nextButton.FlatAppearance.BorderSize = 0;
        nextButton.FlatStyle = FlatStyle.Flat;
        nextButton.ForeColor = Color.White;
        nextButton.Location = new Point(145, 580);
        nextButton.Name = "nextButton";
        nextButton.Size = new Size(110, 38);
        nextButton.TabIndex = 10;
        nextButton.Text = "Sau →";
        nextButton.UseVisualStyleBackColor = false;
        nextButton.Click += nextButton_Click;
        // 
        // pageLabel
        // 
        pageLabel.AutoEllipsis = true;
        pageLabel.Location = new Point(280, 585);
        pageLabel.Name = "pageLabel";
        pageLabel.Size = new Size(324, 27);
        pageLabel.TabIndex = 11;
        pageLabel.Text = "Trang 1";
        // 
        // renewButton
        // 
        renewButton.BackColor = Color.FromArgb(48, 78, 56);
        renewButton.Enabled = false;
        renewButton.FlatAppearance.BorderSize = 0;
        renewButton.FlatStyle = FlatStyle.Flat;
        renewButton.ForeColor = Color.White;
        renewButton.Location = new Point(700, 580);
        renewButton.Name = "renewButton";
        renewButton.Size = new Size(220, 38);
        renewButton.TabIndex = 12;
        renewButton.Text = "Gia hạn cho độc giả";
        renewButton.UseVisualStyleBackColor = false;
        renewButton.Click += renewButton_Click;
        // 
        // statusLabel
        // 
        statusLabel.AutoEllipsis = true;
        statusLabel.Location = new Point(25, 680);
        statusLabel.Name = "statusLabel";
        statusLabel.Size = new Size(1020, 27);
        statusLabel.TabIndex = 13;
        statusLabel.Text = "Sẵn sàng. Chọn tải dữ liệu để bắt đầu.";
        // 
        // UcLoanHistory
        // 
        AutoScaleDimensions = new SizeF(8F, 20F);
        AutoScaleMode = AutoScaleMode.Font;
        AutoScroll = true;
        BackColor = Color.FromArgb(248, 248, 242);
        Controls.Add(heading);
        Controls.Add(overdueCheck);
        Controls.Add(activeCheck);
        Controls.Add(dateCheck);
        Controls.Add(fromDate);
        Controls.Add(toDate);
        Controls.Add(searchButton);
        Controls.Add(searchBox);
        Controls.Add(grid);
        Controls.Add(prevButton);
        Controls.Add(nextButton);
        Controls.Add(pageLabel);
        Controls.Add(renewButton);
        Controls.Add(statusLabel);
        Font = new Font("Segoe UI", 10F);
        ForeColor = Color.FromArgb(36, 56, 47);
        Name = "UcLoanHistory";
        Size = new Size(1080, 740);
        Load += UcLoanHistory_Load;
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }
}
