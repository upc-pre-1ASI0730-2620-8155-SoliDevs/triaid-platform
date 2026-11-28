using System.Threading;
using System.Threading.Tasks;
using TriAidPlatform.API.PatientRegistration.Application.OutboundServices;
using TriAidPlatform.API.SpecialtyAssignment.Domain.Repositories;

namespace TriAidPlatform.API.SpecialtyAssignment.Application.OutboundServices;

/// <summary>
/// Closes the referral of an attended episode. Implements the port Patient Registration
/// declares (<see cref="IReferralCloser"/>) with this context's own repository, so the
/// transition is applied by the context that owns the referral.
/// </summary>
/// <param name="referralRepository">Referral lookup.</param>
public class ReferralCloser(IReferralRepository referralRepository) : IReferralCloser
{
    /// <inheritdoc />
    public async Task<bool> CloseAsync(int episodeId, CancellationToken cancellationToken = default)
    {
        var referral = await referralRepository.FindByEpisodeIdAsync(episodeId.ToString(), cancellationToken);
        if (referral is not { State: "waiting" }) return false;
        referral.MarkAttended();
        referralRepository.Update(referral);
        return true;
    }
}
