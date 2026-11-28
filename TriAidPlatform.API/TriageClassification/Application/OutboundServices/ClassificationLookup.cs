using System;
using System.Threading;
using System.Threading.Tasks;
using TriAidPlatform.API.PatientRegistration.Application.OutboundServices;
using TriAidPlatform.API.TriageClassification.Domain.Repositories;

namespace TriAidPlatform.API.TriageClassification.Application.OutboundServices;

/// <summary>
/// Adapter that lets the patient portal read classifications without touching the
/// triage model. The specialty assignment and patient registration contexts only see
/// <see cref="ClassificationSummary"/>; the <c>Classification</c> aggregate stays here.
/// </summary>
/// <param name="classificationRepository">Classification lookup.</param>
public class ClassificationLookup(IClassificationRepository classificationRepository) : IClassificationLookup
{
    /// <inheritdoc />
    public async Task<ClassificationSummary?> FindByEpisodeAsync(string episodeId, CancellationToken cancellationToken = default)
    {
        var classification = await classificationRepository.FindByEpisodeIdAsync(episodeId, cancellationToken);
        return classification is null
            ? null
            : new ClassificationSummary(
                (int)classification.FinalLevel,
                (int)classification.SuggestedLevel,
                classification.State.ToString(),
                classification.ConfirmedAt);
    }
}
