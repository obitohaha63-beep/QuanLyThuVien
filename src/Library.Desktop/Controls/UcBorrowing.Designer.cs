#nullable enable
namespace Library.Desktop.Controls;
partial class UcBorrowing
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
    private Label hint = null!;
    private Label readerLabel = null!;
    private TextBox readerSearch = null!;
    private Button findButton = null!;
    private ComboBox readerCombo = null!;
    private Label codesLabel = null!;
    private TextBox codesBox = null!;
    private Button borrowButton = null!;
    private Label receiptLabel = null!;
    private Label statusLabel = null!;

    private void InitializeComponent()
    {
        heading = new Label();
        hint = new Label();
        readerLabel = new Label();
        readerSearch = new TextBox();
        findButton = new Button();
        readerCombo = new ComboBox();
        codesLabel = new Label();
        codesBox = new TextBox();
        borrowButton = new Button();
        receiptLabel = new Label();
        statusLabel = new Label();
        SuspendLayout();
        // 
        // heading
        // 
        heading.AutoEllipsis = true;
        heading.Location = new Point(25, 25);
        heading.Name = "heading";
        heading.Size = new Size(800, 27);
        heading.TabIndex = 0;
        heading.Text = "LẬP PHIẾU MƯỢN TẠI QUẦY";
        // 
        // hint
        // 
        hint.AutoEllipsis = true;
        hint.Location = new Point(25, 65);
        hint.Name = "hint";
        hint.Size = new Size(1000, 27);
        hint.TabIndex = 1;
        hint.Text = "Tìm hồ sơ bạn đọc theo tài khoản, chọn các bản sao rồi xác nhận tạo phiếu mượn.";
        // 
        // readerLabel
        // 
        readerLabel.AutoEllipsis = true;
        readerLabel.Location = new Point(25, 125);
        readerLabel.Name = "readerLabel";
        readerLabel.Size = new Size(300, 27);
        readerLabel.TabIndex = 2;
        readerLabel.Text = "Mã hoặc tên bạn đọc";
        // 
        // readerSearch
        // 
        readerSearch.Location = new Point(25, 155);
        readerSearch.Name = "readerSearch";
        readerSearch.Size = new Size(280, 30);
        readerSearch.TabIndex = 3;
        readerSearch.TextChanged += readerSearch_TextChanged;
        readerSearch.KeyDown += readerSearch_KeyDown;
        // 
        // findButton
        // 
        findButton.BackColor = Color.FromArgb(48, 78, 56);
        findButton.FlatAppearance.BorderSize = 0;
        findButton.FlatStyle = FlatStyle.Flat;
        findButton.ForeColor = Color.White;
        findButton.Location = new Point(325, 152);
        findButton.Name = "findButton";
        findButton.Size = new Size(145, 38);
        findButton.TabIndex = 4;
        findButton.Text = "Tìm bạn đọc";
        findButton.UseVisualStyleBackColor = false;
        findButton.Click += findButton_Click;
        // 
        // readerCombo
        // 
        readerCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        readerCombo.Location = new Point(25, 210);
        readerCombo.Name = "readerCombo";
        readerCombo.Size = new Size(445, 31);
        readerCombo.TabIndex = 5;
        readerCombo.SelectedIndexChanged += readerCombo_SelectedIndexChanged;
        // 
        // codesLabel
        // 
        codesLabel.AutoEllipsis = true;
        codesLabel.Location = new Point(25, 270);
        codesLabel.Name = "codesLabel";
        codesLabel.Size = new Size(650, 27);
        codesLabel.TabIndex = 6;
        codesLabel.Text = "Mã bản sao cần mượn (ví dụ CP001, CP002)";
        // 
        // codesBox
        // 
        codesBox.Location = new Point(25, 305);
        codesBox.Multiline = true;
        codesBox.Name = "codesBox";
        codesBox.Size = new Size(650, 100);
        codesBox.TabIndex = 7;
        codesBox.TextChanged += codesBox_TextChanged;
        // 
        // borrowButton
        // 
        borrowButton.BackColor = Color.FromArgb(48, 78, 56);
        borrowButton.FlatAppearance.BorderSize = 0;
        borrowButton.FlatStyle = FlatStyle.Flat;
        borrowButton.ForeColor = Color.White;
        borrowButton.Location = new Point(25, 425);
        borrowButton.Name = "borrowButton";
        borrowButton.Size = new Size(220, 38);
        borrowButton.TabIndex = 8;
        borrowButton.Text = "Xác nhận mượn";
        borrowButton.UseVisualStyleBackColor = false;
        borrowButton.Click += btnCreateLoan_Click;
        // 
        // receiptLabel
        // 
        receiptLabel.AutoEllipsis = true;
        receiptLabel.Location = new Point(280, 430);
        receiptLabel.Name = "receiptLabel";
        receiptLabel.Size = new Size(700, 27);
        receiptLabel.TabIndex = 9;
        // 
        // statusLabel
        // 
        statusLabel.AutoEllipsis = true;
        statusLabel.Location = new Point(25, 520);
        statusLabel.Name = "statusLabel";
        statusLabel.Size = new Size(1020, 27);
        statusLabel.TabIndex = 15;
        statusLabel.Text = "Sẵn sàng. Chọn tải dữ liệu để bắt đầu.";
        // 
        // UcBorrowing
        // 
        AutoScaleDimensions = new SizeF(9F, 23F);
        AutoScaleMode = AutoScaleMode.Font;
        AutoScroll = true;
        BackColor = Color.FromArgb(248, 248, 242);
        Controls.Add(heading);
        Controls.Add(hint);
        Controls.Add(readerLabel);
        Controls.Add(readerSearch);
        Controls.Add(findButton);
        Controls.Add(readerCombo);
        Controls.Add(codesLabel);
        Controls.Add(codesBox);
        Controls.Add(borrowButton);
        Controls.Add(receiptLabel);
        Controls.Add(statusLabel);
        Font = new Font("Segoe UI", 10F);
        ForeColor = Color.FromArgb(36, 56, 47);
        Name = "UcBorrowing";
        Size = new Size(1080, 740);
        Load += UcBorrowing_Load;
        ResumeLayout(false);
        PerformLayout();
    }
}
