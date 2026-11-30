using TriAidPlatform.API.Devices.Application.OutboundServices;
using TriAidPlatform.API.PatientRegistration.Domain.Repositories;

namespace TriAidPlatform.API.PatientRegistration.Application.Internal.OutboundServices;

/**
 * <summary>
 *     Adapter implemented by Patient Registration for the Devices
 *     bounded context episode lookup port.
 * </summary>
 */
public class EpisodeLookup(ITriageEpisodeRepository episodeRepository) : IEpisodeLookup
{
    /**
     * <summary>
     *     Whether a triage episode with the given identifier exists.
     *     Delegates to the episode repository of Patient Registration.
     * </summary>
     */
    public async Task<bool> ExistsByIdAsync(string episodeId, CancellationToken cancellationToken)
    {
        if (!int.TryParse(episodeId, out var id)) return false;
        var episode = await episodeRepository.FindByIdAsync(id, cancellationToken);
        return episode is not null;
    }
}
