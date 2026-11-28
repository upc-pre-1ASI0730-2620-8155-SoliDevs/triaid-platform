using System.Threading;
using System.Threading.Tasks;
using TriAidPlatform.API.SpecialtyAssignment.Application.OutboundServices;
using TriAidPlatform.API.TriageClassification.Domain.Repositories;

namespace TriAidPlatform.API.TriageClassification.Application.OutboundServices;

/// <summary>
/// Answers triage questions for the specialty assignment context. Implements the port
/// it declares (<see cref="ITriageLookup"/>) with this context's repository.
/// </summary>
/// <param name="classificationRepository">Classification lookup.</param>
public class TriageLookup(IClassificationRepository classificationRepository) : ITriageLookup
{
    /// <inheritdoc />
    public async Task<TriageSummary?> FindByEpisodeAsync(string episodeId, CancellationToken cancellationToken = default)
    {
        var classification = await classificationRepository.FindByEpisodeIdAsync(episodeId, cancellationToken);
        return classification is null ? null : new TriageSummary((int?)classification.FinalLevel);
    }
}
