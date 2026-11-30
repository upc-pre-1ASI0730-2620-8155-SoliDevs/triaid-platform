namespace TriAidPlatform.API.Devices.Application.OutboundServices;

/**
 * <summary>
 *     Outbound port used by the Devices bounded context to check the
 *     existence of a triage episode owned by the Patient Registration
 *     bounded context, without coupling to its repositories.
 * </summary>
 */
public interface IEpisodeLookup
{
    /**
     * <summary>
     *     Whether a triage episode with the given identifier exists.
     * </summary>
     * <param name="episodeId">The episode identifier.</param>
     * <param name="cancellationToken">The cancellation token.</param>
     * <returns>True when the episode exists.</returns>
     */
    Task<bool> ExistsByIdAsync(string episodeId, CancellationToken cancellationToken);
}
