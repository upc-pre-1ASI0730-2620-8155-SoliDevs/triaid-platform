using System.Threading;
using System.Threading.Tasks;

namespace TriAidPlatform.API.PatientRegistration.Application.OutboundServices;

/// <summary>
/// Notifies the specialty assignment context that the patient was finally seen, so the
/// referral leaves the waiting queue and the patients behind move up one place.
/// Patient Registration only knows this contract; the referral itself stays in its context.
/// </summary>
public interface IReferralCloser
{
    /// <summary>Closes the open referral of an episode, if it has one.</summary>
    /// <param name="episodeId">Episode identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True when a waiting referral was closed.</returns>
    Task<bool> CloseAsync(int episodeId, CancellationToken cancellationToken = default);
}
