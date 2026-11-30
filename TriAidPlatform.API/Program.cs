using Microsoft.Extensions.Options;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using TriAidPlatform.API.Iam.Application.Acl;
using TriAidPlatform.API.Iam.Application.CommandServices;
using TriAidPlatform.API.Iam.Application.Internal.CommandServices;
using TriAidPlatform.API.Iam.Application.Internal.OutboundServices;
using TriAidPlatform.API.Iam.Application.Internal.QueryServices;
using TriAidPlatform.API.Iam.Application.QueryServices;
using TriAidPlatform.API.Iam.Domain.Repositories;
using TriAidPlatform.API.Iam.Infrastructure.Hashing.BCrypt.Services;
using TriAidPlatform.API.Iam.Infrastructure.Pipeline.Middleware.Extensions;
using TriAidPlatform.API.Iam.Infrastructure.Persistence.EntityFrameworkCore.Repositories;
using TriAidPlatform.API.Iam.Infrastructure.Tokens.Jwt.Configuration;
using TriAidPlatform.API.Iam.Infrastructure.Tokens.Jwt.Services;
using TriAidPlatform.API.Iam.Interfaces.Acl;
using TriAidPlatform.API.PatientRegistration.Application.Internal;
using TriAidPlatform.API.PatientRegistration.Domain.Repositories;
using TriAidPlatform.API.PatientRegistration.Domain.Services;
using TriAidPlatform.API.PatientRegistration.Infrastructure.Persistence.EntityFrameworkCore.Repositories;
using TriAidPlatform.API.Shared.Application.Internal.SeedService;
using TriAidPlatform.API.Devices.Domain.Repositories;
using TriAidPlatform.API.Devices.Infrastructure.Persistence.EntityFrameworkCore.Repositories;
using TriAidPlatform.API.Incidents.Application.CommandServices;
using TriAidPlatform.API.Incidents.Application.Internal.CommandServices;
using TriAidPlatform.API.Incidents.Application.Internal.QueryServices;
using TriAidPlatform.API.Incidents.Application.QueryServices;
using TriAidPlatform.API.Incidents.Domain.Repositories;
using TriAidPlatform.API.Incidents.Infrastructure.Persistence.EntityFrameworkCore.Repositories;
using TriAidPlatform.API.Incidents.Infrastructure.Persistence.EntityFrameworkCore.Schema;
using TriAidPlatform.API.PatientRegistration.Infrastructure.Persistence.EntityFrameworkCore.Schema;
using TriAidPlatform.API.Shared.Domain.Repositories;
using System.Globalization;
using Microsoft.Extensions.Localization;
using TriAidPlatform.API.Shared.Infrastructure.Email;
using TriAidPlatform.API.Shared.Infrastructure.Localization;
using TriAidPlatform.API.Shared.Resources.Messages;
using TriAidPlatform.API.Shared.Infrastructure.Interfaces.Asp.Configuration;
using TriAidPlatform.API.Shared.Infrastructure.Interfaces.Asp.Configuration.OpenApi;
using TriAidPlatform.API.Shared.Infrastructure.Persistence.EntityFrameworkCore.Configuration;
using TriAidPlatform.API.Shared.Infrastructure.Persistence.EntityFrameworkCore.Repositories;
using TriAidPlatform.API.SpecialtyAssignment.Application.Internal.CommandServices;
using TriAidPlatform.API.SpecialtyAssignment.Domain.Repositories;
using TriAidPlatform.API.SpecialtyAssignment.Domain.Services;
using TriAidPlatform.API.SpecialtyAssignment.Infrastructure.Persistence.EntityFrameworkCore.Configuration.Extensions;
using TriAidPlatform.API.SpecialtyAssignment.Infrastructure.Persistence.EntityFrameworkCore.Repositories;
using TriAidPlatform.API.Subscription.Application.Internal.CommandServices;
using TriAidPlatform.API.Subscription.Application.Internal.QueryServices;
using TriAidPlatform.API.Subscription.Domain.Repositories;
using TriAidPlatform.API.Subscription.Domain.Services;
using TriAidPlatform.API.Subscription.Infrastructure.Gateway.Simulated;
using TriAidPlatform.API.Devices.Application.OutboundServices;
using TriAidPlatform.API.PatientRegistration.Application.Internal.OutboundServices;
using TriAidPlatform.API.Subscription.Infrastructure.Persistence.EntityFrameworkCore.Repositories;
using TriAidPlatform.API.TriageClassification.Application.Internal.CommandServices;
using TriAidPlatform.API.TriageClassification.Application.Internal.QueryServices;
using TriAidPlatform.API.TriageClassification.Domain.Repositories;
using TriAidPlatform.API.TriageClassification.Domain.Services;
using TriAidPlatform.API.TriageClassification.Infrastructure.Persistence.EntityFrameworkCore.Configuration.Extensions;
using TriAidPlatform.API.TriageClassification.Infrastructure.Persistence.EntityFrameworkCore.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Database connection
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySQL(builder.Configuration.GetConnectionString("DefaultConnection")!));

// Shared bounded context
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IInstitutionRepository, InstitutionRepository>();
builder.Services.AddScoped<TriAidPlatform.API.Devices.Application.OutboundServices.IEpisodeLookup, TriAidPlatform.API.PatientRegistration.Application.Internal.OutboundServices.EpisodeLookup>();

// Patient Registration bounded context
builder.Services.AddScoped<IPatientRepository, PatientRepository>();
builder.Services.AddScoped<IPatientRegistrationService, PatientRegistrationService>();
builder.Services.AddScoped<TriAidPlatform.API.PatientRegistration.Domain.Services.IPortalCodeHasher, TriAidPlatform.API.PatientRegistration.Infrastructure.Hashing.BCryptPortalCodeHasher>();
// Context boundaries: each context answers the others through the ports they declare.
builder.Services.AddScoped<TriAidPlatform.API.PatientRegistration.Application.OutboundServices.IReferralCloser, TriAidPlatform.API.SpecialtyAssignment.Application.OutboundServices.ReferralCloser>();
builder.Services.AddScoped<TriAidPlatform.API.SpecialtyAssignment.Application.OutboundServices.IAdmissionLookup, TriAidPlatform.API.PatientRegistration.Application.OutboundServices.AdmissionLookup>();
builder.Services.AddScoped<TriAidPlatform.API.SpecialtyAssignment.Application.OutboundServices.ITriageLookup, TriAidPlatform.API.TriageClassification.Application.OutboundServices.TriageLookup>();
// Patient portal read model: the lookups are implemented by the contexts that own the data.
builder.Services.AddScoped<TriAidPlatform.API.PatientRegistration.Application.OutboundServices.IClassificationLookup, TriAidPlatform.API.TriageClassification.Application.OutboundServices.ClassificationLookup>();
builder.Services.AddScoped<TriAidPlatform.API.PatientRegistration.Application.OutboundServices.IReferralLookup, TriAidPlatform.API.SpecialtyAssignment.Application.OutboundServices.ReferralLookup>();
builder.Services.AddScoped<TriAidPlatform.API.PatientRegistration.Application.Internal.IPortalOverviewService, TriAidPlatform.API.PatientRegistration.Application.Internal.PortalOverviewService>();
builder.Services.AddScoped<TriAidPlatform.API.Iam.Application.Internal.OutboundServices.IPatientDirectory, TriAidPlatform.API.PatientRegistration.Application.Internal.OutboundServices.PatientDirectory>();
builder.Services.AddScoped<TriAidPlatform.API.Iam.Application.Internal.CommandServices.IPatientSignInService, TriAidPlatform.API.Iam.Application.Internal.CommandServices.PatientSignInService>();
builder.Services.AddScoped<ITriageEpisodeRepository, TriageEpisodeRepository>();
builder.Services.AddScoped<ITriageEpisodeService, TriageEpisodeService>();

// Localized API messages (en base, es) following the request culture
builder.Services.AddLocalization(options => options.ResourcesPath = "");   // the marker type lives next to its .resx
builder.Services.AddSingleton<IStringLocalizer<ApiMessages>, StringLocalizer<ApiMessages>>();
builder.Services.AddSingleton<IApiMessages, ApiMessagesAccessor>();

// Transactional e-mail (Resend)
builder.Services.AddHttpClient<IEmailSender, ResendEmailSender>();

// Incident bounded context
builder.Services.AddScoped<IIncidentRepository, IncidentRepository>();
builder.Services.AddScoped<IIncidentCommandService, IncidentCommandService>();
builder.Services.AddScoped<IIncidentQueryService, IncidentQueryService>();

// Devices bounded context (vital-signs-capture)
builder.Services.AddScoped<IDeviceRepository, DeviceRepository>();
builder.Services.AddScoped<IVitalSignsReadingRepository, VitalSignsReadingRepository>();

// IAM bounded context
builder.Services.Configure<TokenSettings>(builder.Configuration.GetSection("TokenSettings"));
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IHashingService, HashingService>();
builder.Services.AddSingleton<ITokenService, TokenService>();
builder.Services.AddSingleton(sp => new TriAidPlatform.API.Shared.Infrastructure.Security.VoucherCodeCipher(sp.GetRequiredService<IOptions<TokenSettings>>().Value.Secret));
builder.Services.AddScoped<IUserCommandService, UserCommandService>();
builder.Services.AddScoped<IUserQueryService, UserQueryService>();
builder.Services.AddScoped<IIamContextFacade, IamContextFacade>();

// Subscription bounded context
builder.Services.AddScoped<PlanRepository>();
builder.Services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
builder.Services.AddSingleton<IPaymentGateway, SimulatedPaymentGateway>();
builder.Services.AddScoped<ISubscriptionCommandService, SubscriptionCommandService>();
builder.Services.AddScoped<ISubscriptionQueryService, SubscriptionQueryService>();
builder.Services.AddScoped<SubscriptionQueryService>();

// Triage Classification bounded context
builder.Services.AddScoped<IClassificationRepository, ClassificationRepository>();
builder.Services.AddScoped<IClassificationService, ClassificationCommandService>();
builder.Services.AddScoped<ClassificationQueryService>();

// Specialty Assignment bounded context
builder.Services.AddScoped<ISpecialtyRepository, SpecialtyRepository>();
builder.Services.AddScoped<IReferralRepository, ReferralRepository>();
builder.Services.AddScoped<IVoucherRepository, VoucherRepository>();
builder.Services.AddScoped<ISpecialtyAssignmentService, SpecialtyAssignmentService>();

builder.Services.AddRouting(options => options.LowercaseUrls = true);
builder.Services.AddControllers(options =>
    {
        options.Conventions.Insert(0, new RoutePrefixConvention("api/v1"));
        options.Conventions.Add(new KebabCaseRouteNamingConvention());
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
    });

// OpenAPI / Scalar documentation (no Swagger UI)
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAllPolicy",
        policy => policy.AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader());
});

var app = builder.Build();

// Behind Render's TLS proxy the app only sees http; trust X-Forwarded-* so OpenAPI/Scalar
// advertise the public https address instead of a mixed-content http one.
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor
                   | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto
                   | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedHost,
    // Render's proxy is not on loopback: trust the headers it forwards.
    KnownNetworks = { },
    KnownProxies = { }
});

// OpenAPI and Scalar documentation are exposed in every environment for public access
app.MapOpenApi();
// Answer in the client's language: Accept-Language (then ?culture=), English by default.
var supportedCultures = new[] { "en", "es" };
app.UseRequestLocalization(options => options
    .SetDefaultCulture(supportedCultures[0])
    .AddSupportedCultures(supportedCultures)
    .AddSupportedUICultures(supportedCultures)
    .RequestCultureProviders.Insert(0, new Microsoft.AspNetCore.Localization.AcceptLanguageHeaderRequestCultureProvider()));

app.MapScalarApiReference();

// Upgrade legacy tables, then create the database schema if it does not exist yet
using (var scope = app.Services.CreateScope())
{
    await IncidentsSchema.UpgradeAsync(scope.ServiceProvider);
    await RegistrationSchema.UpgradeAsync(scope.ServiceProvider);
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    context.Database.EnsureCreated();
}

// Catalog seeds (idempotent, run after the host is ready)
await CatalogSeed.SeedAsync(app.Services);
await SpecialtySeed.SeedAsync(app.Services);

app.UseHttpsRedirection();
app.UseCors("AllowAllPolicy");

// IAM request authorization: resolves the Bearer token into the user
app.UseRequestAuthorization();

app.UseAuthorization();

app.MapControllers();

app.Run();
