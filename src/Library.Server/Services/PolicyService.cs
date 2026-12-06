using Library.Core;
using Library.Server.Data;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Library.Server.Services;

/// <summary>Provides versioned circulation and annual-fee policy operations for Managers.</summary>
public sealed class PolicyService(IHttpContextAccessor httpContextAccessor, LibraryDbContext db) : IPolicyService
{
    /// <summary>Reads the latest active policy version.</summary>
    public Task<PolicyVersion> GetCurrentPolicyAsync()
        => db.PolicyVersions.AsNoTracking().OrderByDescending(version => version.Id).FirstAsync();

    /// <summary>Validates and versions the policy submitted with the PRD ViewModel.</summary>
    public async Task<OperationResult> UpdatePolicyAsync(PolicyVm model)
    {
        try
        {
            InputValidation.EnsureValid(model);
            var policy = PolicyVersion.Create(new PolicyUpdateDto(model.MaxLoans, model.LoanDays,
                model.BlockIfOverdue, model.MaxRenewals, model.RenewalDays, model.HoldHours,
                model.CardYears, model.AnnualReaderFee, model.LateFinePerDay,
                model.DamagedFineRate, model.LostFineRate, model.ReservationLimit));
            var validation = policy.Validate();
            if (validation != System.ComponentModel.DataAnnotations.ValidationResult.Success)
                return OperationResult.Failed("POLICY_INVALID", validation.ErrorMessage ?? "Thông tin quy định không hợp lệ.");
            var actorId = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new BusinessException("FORBIDDEN", "Không xác định được tài khoản quản lý.");
            policy.CreatedBy = actorId;
            db.PolicyVersions.Add(policy);
            await db.SaveChangesAsync();
            return OperationResult.Succeeded("Đã lưu phiên bản quy định.") with { EntityId = policy.Id };
        }
        catch (BusinessException exception)
        {
            return OperationResult.Failed(exception.Code, exception.Message);
        }
    }
}
