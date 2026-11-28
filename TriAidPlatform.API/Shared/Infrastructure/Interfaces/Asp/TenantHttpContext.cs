using Microsoft.AspNetCore.Http;

namespace TriAidPlatform.API.Shared.Infrastructure.Interfaces.Asp;

/// <summary>
/// Reads the tenant of the request from the authenticated staff member.
/// </summary>
public static class TenantHttpContext
{
    /// <summary>
    /// Institution of the signed-in staff member, or null for anonymous and patient callers.
    /// </summary>
    public static string? StaffInstitution(this HttpContext context) =>
        (context.Items["User"] as Iam.Domain.Model.Aggregates.User)?.Institution is { Length: > 0 } institution ? institution : null;

    /// <summary>Patient identifier of the signed-in portal session, if any.</summary>
    public static int? PatientId(this HttpContext context) =>
        (context.Items["Patient"] as Iam.Domain.Model.Aggregates.PatientSession)?.PatientId;

    /// <summary>Patient identifier of the signed-in portal session; fails when there is none.</summary>
    public static int CurrentPatientId(this HttpContext context) =>
        context.PatientId() ?? throw new UnauthorizedAccessException();
}
