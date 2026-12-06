using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Library.Core;

/// <summary>Stores a library card profile separately from its Identity login account.</summary>
public class Reader
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [NotMapped] public Guid ReaderId { get => Id; set => Id = value; }
    [Required, MaxLength(450)] public string AccountId { get; set; } = "";
    [Required, MaxLength(40)] public string CardCode { get; set; } = "";
    [Required, MaxLength(120)] public string FullName { get; set; } = "";
    [Required, MaxLength(256)] public string Email { get; set; } = "";
    [MaxLength(30)] public string Phone { get; set; } = "";
    [MaxLength(300)] public string Address { get; set; } = "";
    public DateOnly? CardExpiry { get; set; }
    [Required, MaxLength(30)] public string CardStatus { get; set; } = "PENDING_ACTIVATION";
    public bool Active { get; set; } = true;

    /// <summary>Creates the pending library-card profile after the Identity user is created.</summary>
    /// <param name="userId">Identity user ID (string) from UserManager.CreateAsync.</param>
    public static Reader CreatePending(string userId, RegisterVm model)
    {
        var id = Guid.TryParse(userId, out var parsed) ? parsed : Guid.NewGuid();
        return new Reader
        {
            Id = id,
            CardCode = "TV" + Guid.NewGuid().ToString("N")[..18].ToUpperInvariant(),
            FullName = model.FullName.Trim(),
            Email = model.Email.Trim(),
            Phone = model.PhoneNumber.Trim(),
            Address = model.Address.Trim(),
            CardStatus = "PENDING_ACTIVATION",
            Active = true
        };
    }

    /// <summary>Updates the reader's contact phone and postal address.</summary>
    public void UpdateProfile(string phone, string address)
    {
        Phone = phone.Trim();
        Address = address.Trim();
    }

    /// <summary>Updates only the reader's editable contact details.</summary>
    public void UpdateProfile(ProfileUpdateRequest model)
    {
        FullName = model.FullName.Trim();
        Phone = model.PhoneNumber.Trim();
        Address = model.Address.Trim();
    }

    /// <summary>Extends the card to the new expiry date after a fee payment is recorded.</summary>
    public void ExtendCardExpiry(DateOnly expiryDate)
    {
        CardExpiry = expiryDate;
        if (CardStatus != "LOCKED") CardStatus = "ACTIVE";
    }

    /// <summary>Extends card validity using the DateTime signature in the PRD class diagram.</summary>
    public void ExtendCardExpiry(DateTime expiryDate) => ExtendCardExpiry(DateOnly.FromDateTime(expiryDate));

    /// <summary>Checks account, card, fee, fine, and loan-limit eligibility using the PRD signature.</summary>
    public ValidationResult CanBorrow(PolicyVersion policy, bool hasUnpaidFee, bool hasUnpaidFine,
        int activeLoanCount)
        => CanBorrow(policy, hasUnpaidFee, hasUnpaidFine, activeLoanCount, hasOverdueLoan: false,
            new BusinessClock().Today);

    /// <summary>Returns a validation result when a reader is blocked from borrowing.</summary>
    public ValidationResult CanBorrow(PolicyVersion policy, bool hasUnpaidFee, bool hasUnpaidFine,
        int activeLoanCount, bool hasOverdueLoan, DateOnly today)
    {
        if (!Active || CardStatus != "ACTIVE" || CardExpiry < today)
            return new ValidationResult("Thẻ độc giả chưa được kích hoạt hoặc đã hết hạn.");
        if (hasUnpaidFee) return new ValidationResult("Phí sử dụng thẻ năm hiện tại chưa được thanh toán.");
        if (hasUnpaidFine) return new ValidationResult("Còn tiền phạt chưa thanh toán.");
        if (activeLoanCount >= policy.MaxLoans) return new ValidationResult($"Vượt giới hạn {policy.MaxLoans} bản đang mượn.");
        if (hasOverdueLoan && policy.BlockIfOverdue) return new ValidationResult("Còn sách quá hạn chưa trả.");
        return ValidationResult.Success!;
    }
}
