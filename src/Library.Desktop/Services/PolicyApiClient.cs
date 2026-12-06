using Library.Core;

namespace Library.Desktop.Services;

/// <summary>Provides typed access to the current policy and Manager policy updates.</summary>
public sealed class PolicyApiClient(LibraryApiClient api) : ApiClientBase(api)
{
    /// <summary>Loads the current policy version for the policy-management screen.</summary>
    public Task<PolicyVm> GetCurrentPolicyAsync() => Api.GetAsync<PolicyVm>("api/policies");

    /// <summary>Creates the next policy version from the Manager form.</summary>
    public async Task<OperationResult> UpdatePolicyAsync(PolicyVm model)
        => ReadResult<OperationResult>(await Api.SaveAsync("api/policies", model));
}
