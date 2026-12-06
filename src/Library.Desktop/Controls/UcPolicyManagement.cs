using Library.Core;
using Library.Desktop.Services;
namespace Library.Desktop.Controls;
public partial class UcPolicyManagement : UserControl
{
    private PolicyApiClient? policyApi;
    private bool ready;
    private bool fillingForm;
    private readonly Dictionary<string, NumericUpDown> extraFields = new();

    /// <summary>Creates the visual policy form and adds configurable rules for fees, fines, renewals, and holds.</summary>
    public UcPolicyManagement() { InitializeComponent(); AddExtendedPolicyFields(); }
    internal void Connect(PolicyApiClient client) => policyApi = client;

    /// <summary>Adds simple numeric inputs for the extended values in the policy version.</summary>
    private void AddExtendedPolicyFields()
    {
        AddPolicyField("MaxRenewals", "Số lần gia hạn tối đa", 1, 0, 20, 520, 115);
        AddPolicyField("RenewalDays", "Số ngày cho mỗi lần gia hạn", 7, 1, 365, 800, 115);
        AddPolicyField("HoldHours", "Thời hạn giữ sách (giờ)", 72, 1, 1440, 520, 205);
        AddPolicyField("CardYears", "Thời hạn thẻ (năm)", 1, 1, 10, 800, 205);
        AddPolicyField("ReservationLimit", "Số đặt trước tối đa / độc giả", 3, 0, 50, 520, 295);
        AddPolicyField("AnnualReaderFee", "Phí thẻ mỗi năm (đồng)", 50000, 0, 10000000, 800, 295);
        AddPolicyField("LateFinePerDay", "Phạt trễ mỗi ngày (đồng)", 1000, 0, 1000000, 520, 385);
        AddPolicyField("DamagedFineRate", "Mức phạt sách hư hỏng (đồng)", 50000, 0, 100000000, 800, 385);
        AddPolicyField("LostFineRate", "Mức phạt sách mất (đồng)", 200000, 0, 100000000, 520, 475);
        versionLabel.Location = new Point(25, 565);
        statusLabel.Location = new Point(25, 640);
    }

    /// <summary>Builds one labelled numeric input with limits that match the API validation rules.</summary>
    private void AddPolicyField(string name, string caption, decimal initialValue, decimal minimum,
        decimal maximum, int left, int top)
    {
        var label = new Label { Text = caption, Location = new Point(left, top), Size = new Size(250, 25), AutoEllipsis = true };
        var input = new NumericUpDown { Name = $"{name}Box", Location = new Point(left, top + 30), Size = new Size(220, 30),
            Minimum = minimum, Maximum = maximum, Value = initialValue, ThousandsSeparator = true };
        input.ValueChanged += extraPolicy_ValueChanged;
        extraFields.Add(name, input);
        Controls.Add(label);
        Controls.Add(input);
    }

    /// <summary>Reuses the standard hint when an extended rule changes.</summary>
    private void extraPolicy_ValueChanged(object? sender, EventArgs e) => ShowPolicyHint();
    private void UcPolicyManagement_Load(object? sender, EventArgs e)
    {
        ready = true;
        statusLabel.Text = "Tải chính sách hiện tại trước khi thay đổi. Chỉ Manager được lưu.";
    }
    private void ShowPolicyHint()
    {
        if (!ready || fillingForm) return;
        statusLabel.Text = $"Tối đa {limitBox.Value} bản · mượn {daysBox.Value} ngày · gia hạn {extraFields["MaxRenewals"].Value} lần · phí thẻ {extraFields["AnnualReaderFee"].Value:N0} đ/năm. Bấm Lưu để tạo phiên bản.";
    }
    private void limitBox_ValueChanged(object? sender, EventArgs e) => ShowPolicyHint();
    private void daysBox_ValueChanged(object? sender, EventArgs e) => ShowPolicyHint();
    private void overdueCheck_CheckedChanged(object? sender, EventArgs e) => ShowPolicyHint();
    private async void loadButton_Click(object? sender, EventArgs e)
    {
        await Ui.RunAsync(this, async () =>
        {
            var policy = await (policyApi ?? throw new InvalidOperationException("Chưa kết nối PolicyApiClient."))
                .GetCurrentPolicyAsync();
            fillingForm = true;
            try
            {
                limitBox.Value = policy.MaxLoans;
                daysBox.Value = policy.LoanDays;
                overdueCheck.Checked = policy.BlockIfOverdue;
                extraFields["MaxRenewals"].Value = policy.MaxRenewals;
                extraFields["RenewalDays"].Value = policy.RenewalDays;
                extraFields["HoldHours"].Value = policy.HoldHours;
                extraFields["CardYears"].Value = policy.CardYears;
                extraFields["AnnualReaderFee"].Value = policy.AnnualReaderFee;
                extraFields["LateFinePerDay"].Value = policy.LateFinePerDay;
                extraFields["DamagedFineRate"].Value = policy.DamagedFineRate;
                extraFields["LostFineRate"].Value = policy.LostFineRate;
                extraFields["ReservationLimit"].Value = policy.ReservationLimit;
                versionLabel.Text = $"Phiên bản #{policy.Id} · {policy.CreatedAt.AddHours(7):dd/MM/yyyy HH:mm}";
            }
            finally { fillingForm = false; }
        }, statusLabel);
    }
    private async void saveButton_Click(object? sender, EventArgs e)
    {
        await Ui.RunAsync(this, async () =>
        {
            var model = new PolicyVm((int)limitBox.Value, (int)daysBox.Value, overdueCheck.Checked,
                (int)extraFields["MaxRenewals"].Value, (int)extraFields["RenewalDays"].Value,
                (int)extraFields["HoldHours"].Value, (int)extraFields["CardYears"].Value,
                extraFields["AnnualReaderFee"].Value, extraFields["LateFinePerDay"].Value,
                extraFields["DamagedFineRate"].Value, extraFields["LostFineRate"].Value,
                (int)extraFields["ReservationLimit"].Value);
            var result = await (policyApi ?? throw new InvalidOperationException("Chưa kết nối PolicyApiClient."))
                .UpdatePolicyAsync(model);
            if (!result.Success) throw new InvalidOperationException(result.Message);
            versionLabel.Text = "Đã tạo phiên bản mới. Hạn trả của các phiếu cũ được giữ nguyên.";
        }, statusLabel);
    }
}
