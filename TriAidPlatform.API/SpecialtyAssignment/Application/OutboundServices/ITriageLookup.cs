using System.Threading;
using System.Threading.Tasks;

namespace TriAidPlatform.API.SpecialtyAssignment.Application.OutboundServices;

/// <summary>
/// What this context needs to know about triage before referring a patient: whether the
/// episode has been classified and at which NT-158 level. Triage Classification owns the model and answers
/// through its own adapter; no classification entity crosses into this context.
/// </summary>
public interface ITriageLookup
{
    /// <summary>Finds the triage summary of an episode, if it has been classified.</summary>
    /// <param name="episodeId">Episode identifier as stored by the triage context.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<TriageSummary?> FindByEpisodeAsync(string episodeId, CancellationToken cancellationToken = default);
}

/// <summary>Read-only view of a triage classification for the referral flow.</summary>
/// <param name="FinalLevel">NT-158 level confirmed by the staff.</param>
public record TriageSummary(int? FinalLevel);
