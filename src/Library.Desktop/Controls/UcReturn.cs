using Library.Core;
using Library.Desktop.Services;

namespace Library.Desktop.Controls;

/// <summary>Receives returned copies and displays the fine result from the server.</summary>
public sealed class UcReturn : UserControl
{
    private readonly TextBox barcodeBox = new() { Name = "barcodeBox", Width = 260 };
    private readonly ComboBox conditionBox = new() { Name = "conditionBox", Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Button confirmButton = new() { Name = "confirmButton", Text = "Xác nhận trả", Enabled = false, AutoSize = true };
    private readonly Label statusLabel = new() { Name = "statusLabel", AutoSize = true, MaximumSize = new Size(900, 0) };
    private BorrowApiClient? borrowApi;

    /// <summary>Builds the copy-return form and its condition choices.</summary>
    public UcReturn()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(248, 248, 242);
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, WrapContents = true,
            Padding = new Padding(20), FlowDirection = FlowDirection.LeftToRight
        };
        panel.Controls.Add(new Label { Text = "Mã bản sao", AutoSize = true, Padding = new Padding(0, 8, 4, 0) });
        panel.Controls.Add(barcodeBox);
        panel.Controls.Add(new Label { Text = "Tình trạng", AutoSize = true, Padding = new Padding(8, 8, 4, 0) });
        conditionBox.Items.AddRange(["GOOD", "DAMAGED", "LOST"]);
        conditionBox.SelectedIndex = 0;
        panel.Controls.Add(conditionBox);
        panel.Controls.Add(confirmButton);
        panel.Controls.Add(statusLabel);
        Controls.Add(panel);
        barcodeBox.TextChanged += (_, _) => confirmButton.Enabled = !string.IsNullOrWhiteSpace(barcodeBox.Text);
        confirmButton.Click += btnConfirmReturn_Click;
    }

    /// <summary>Connects this return screen to the authenticated server client.</summary>
    internal void Connect(BorrowApiClient client) => borrowApi = client;

    /// <summary>Submits the scanned copy and displays the returned status and calculated fine.</summary>
    private async void btnConfirmReturn_Click(object? sender, EventArgs e)
    {
        await Ui.RunAsync(this, async () =>
        {
            if (!Enum.TryParse<CopyCondition>(conditionBox.Text, ignoreCase: true, out var condition))
                throw new InvalidOperationException("Chọn tình trạng bản sao hợp lệ.");
            var result = await (borrowApi ?? throw new InvalidOperationException("Chưa kết nối BorrowApiClient."))
                .ReturnBookAsync(new ReturnBookDto(barcodeBox.Text.Trim(), condition));
            barcodeBox.Clear();
            statusLabel.Text = $"Đã nhận trả · {result.Status} · tiền phạt {result.FineAmount:N0} đ.";
        }, statusLabel);
    }
}
