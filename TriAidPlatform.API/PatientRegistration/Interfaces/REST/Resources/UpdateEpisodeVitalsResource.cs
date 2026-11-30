using System.Text.Json;

namespace TriAidPlatform.API.PatientRegistration.Interfaces.REST.Resources;

/// <summary>Confirmed vital readings of an episode, as sent by the web client.</summary>
public record UpdateEpisodeVitalsResource(JsonElement? Vitals);
