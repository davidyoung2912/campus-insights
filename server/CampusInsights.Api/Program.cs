using System.Threading.RateLimiting;
using CampusInsights.Api;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Endpoints;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Mycroft;
using CampusInsights.Api.Mycroft.Capture;
using CampusInsights.Api.Mycroft.Findings;
using CampusInsights.Api.Mycroft.Hosting;
using CampusInsights.Api.Mycroft.Rules;
using CampusInsights.Api.Services;
using CampusInsights.Api.Services.Ai;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;

// Manual remote deploy: paste values between the quotes before publishing from VS, and never commit them. Empty (the default) means not used.
// A random 48+ character key.
const string RemoteJwtSigningKeyOverride = "";
// Host names the site answers to, ';'-separated (for example "myapp.example.com" or "*"). Without a real host here the base file's "localhost" makes every remote request a 400.
const string RemoteAllowedHostsOverride = "";
// A full connection string.
const string RemoteConnectionStringOverride = "";
// Browser origins allowed to call the API, ';'-separated, no trailing slash (for example "https://myapp.vercel.app").
const string RemoteCorsOriginsOverride = "";
// The Anthropic API key for Winston and Mycroft. When set it wins over Ai:ApiKey and ANTHROPIC_API_KEY (the order is in ClaudeKey).
const string RemoteAnthropicApiKeyOverride = "";
if (RemoteAllowedHostsOverride.Length > 0) builder.Configuration["AllowedHosts"] = RemoteAllowedHostsOverride;

// Required configuration: the API refuses to start without it. Secrets come from user-secrets or environment variables, never a tracked file.
var connectionString = RemoteConnectionStringOverride.Length > 0 ? RemoteConnectionStringOverride : builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("ConnectionStrings:Default is not set. Use: dotnet user-secrets set \"ConnectionStrings:Default\" \"<connection string>\" --project server/CampusInsights.Api");

services.AddOptions<JwtOptions>().BindConfiguration(JwtOptions.Section).ValidateDataAnnotations().ValidateOnStart();
if (RemoteJwtSigningKeyOverride.Length > 0) services.PostConfigure<JwtOptions>(o => o.SigningKey = RemoteJwtSigningKeyOverride);
services.AddOptions<AuthOptions>().BindConfiguration(AuthOptions.Section).ValidateDataAnnotations().ValidateOnStart();

DapperSetup.Register();

services.ConfigureHttpJsonOptions(o => o.SerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull);

services.AddHttpContextAccessor();
// Mycroft real time (M5): one hub that only pushes hints (a public id and a fixed code); the browser reads the authorised view over REST, and its change cursor covers any hint it misses.
services.AddSignalR();
services.AddSingleton<Microsoft.AspNetCore.SignalR.IUserIdProvider, CampusInsights.Api.Mycroft.Live.MycroftUserIdProvider>();
services.AddSingleton<CampusInsights.Api.Mycroft.Live.IMycroftConnections, CampusInsights.Api.Mycroft.Live.MycroftConnections>();
services.AddScoped<IMycroftChangeStore, DapperMycroftChangeStore>();
services.AddSingleton<RequestMetrics>();
services.AddSingleton<DemoDate>();
services.AddSingleton<IClock, SystemClock>();
services.AddSingleton(SlackOptions.From(builder.Configuration["Slack:Mode"], builder.Configuration["Slack:AppBaseUrl"], builder.Configuration["Slack:SigningSecret"]));
services.AddSingleton<ICommHub, CommHub>();
services.AddSingleton<CampusInsights.Api.Live.ILiveConnections, CampusInsights.Api.Live.LiveConnections>();
services.AddSingleton<IDbConnectionFactory>(new SqlConnectionFactory(connectionString));
services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
services.AddSingleton<ITokenService, TokenService>();
services.AddScoped<IUserStore, DapperUserStore>();
services.AddScoped<IRefreshTokenStore, DapperRefreshTokenStore>();
services.AddScoped<IAuditLog, DapperAuditLog>();
services.AddScoped<ICurrentUser, CurrentUser>();
services.AddScoped<IAuthService, AuthService>();
services.AddScoped<IIdentityStore, DapperIdentityStore>();
services.AddScoped<IReferenceStore, DapperReferenceStore>();
services.AddScoped<IOccupancyStore, DapperOccupancyStore>();
services.AddScoped<IInventoryMixStore, DapperInventoryMixStore>();
services.AddScoped<IOccupancyService, OccupancyService>();
services.AddScoped<ILeasingStore, DapperLeasingStore>();
services.AddScoped<ILeasingService, LeasingService>();
services.AddScoped<IDashboardService, DashboardService>();
services.AddScoped<IFinanceStore, DapperFinanceStore>();
services.AddScoped<IFinanceService, FinanceService>();
services.AddScoped<IAssetDashboardService, AssetDashboardService>();
services.AddScoped<IAssetInvestmentStore, DapperAssetInvestmentStore>();
services.AddScoped<IAssetInvestmentService, AssetInvestmentService>();
services.AddScoped<ICashApplicationStore, DapperCashApplicationStore>();
services.AddScoped<ICashApplicationService, CashApplicationService>();
services.AddScoped<IFinanceDashboardService, FinanceDashboardService>();
services.AddScoped<IExpenseStore, DapperExpenseStore>();
services.AddScoped<IExpenseService, ExpenseService>();
services.AddScoped<IProcurementDashboardService, ProcurementDashboardService>();
services.AddScoped<IEnterpriseStore, DapperEnterpriseStore>();
services.AddScoped<IEnterpriseService, EnterpriseService>();
services.AddScoped<IPipelineStore, DapperPipelineStore>();
services.AddScoped<IPipelineService, PipelineService>();
services.AddScoped<IRenewalStore, DapperRenewalStore>();
services.AddScoped<IRenewalService, RenewalService>();
services.AddScoped<IFacilitiesStore, DapperFacilitiesStore>();
services.AddScoped<IFacilitiesService, FacilitiesService>();
services.AddScoped<IMarketingStore, DapperMarketingStore>();
services.AddScoped<IMarketingService, MarketingService>();
services.AddScoped<IFacilitiesDashboardService, FacilitiesDashboardService>();
services.AddScoped<IDevelopmentStore, DapperDevelopmentStore>();
services.AddScoped<IDevelopmentService, DevelopmentService>();
services.AddScoped<IDevelopmentDashboardService, DevelopmentDashboardService>();
services.AddScoped<IPartnershipStore, DapperPartnershipStore>();
services.AddScoped<IPartnershipService, PartnershipService>();
services.AddScoped<IPartnershipDashboardService, PartnershipDashboardService>();
services.AddScoped<IInvestorStore, DapperInvestorStore>();
services.AddScoped<IInvestorService, InvestorService>();
services.AddScoped<IInvestorDashboardService, InvestorDashboardService>();
services.AddScoped<ILegalStore, DapperLegalStore>();
services.AddScoped<ILegalService, LegalService>();
services.AddScoped<ILegalDashboardService, LegalDashboardService>();
services.AddScoped<IForecastStore, DapperForecastStore>();
services.AddScoped<IForecastService, ForecastService>();
services.AddScoped<IForecastVersionStore, DapperForecastVersionStore>();
services.AddScoped<IForecastActualsStore, DapperForecastActualsStore>();
services.AddScoped<IForecastAccuracyService, ForecastAccuracyService>();
services.AddScoped<IScenarioStore, DapperScenarioStore>();
services.AddScoped<IScenarioReader>(sp => sp.GetRequiredService<IScenarioStore>());
services.AddScoped<IScenarioService, ScenarioService>();
services.AddScoped<IToolService, ToolService>();
services.AddScoped<ITargetStore, DapperTargetStore>();
services.AddScoped<IPlaybookStore, DapperPlaybookStore>();
services.AddScoped<IRecommendationService, RecommendationService>();
services.AddScoped<IOutcomeStore, DapperOutcomeStore>();
services.AddScoped<IOutcomeService, OutcomeService>();
services.AddScoped<IOutcomeReader>(sp => sp.GetRequiredService<IOutcomeService>());
services.AddScoped<IChartLoopStore, DapperChartLoopStore>();
services.AddScoped<IChartLoopCounter, ChartLoopCounter>();
services.AddSingleton<OfflineRecommendationWording>();
services.AddScoped<IRecommendationWording, ModelRecommendationWording>();
services.AddScoped<IKpiService, KpiService>();
services.AddOptions<AiOptions>().BindConfiguration(AiOptions.Section);
if (RemoteAnthropicApiKeyOverride.Length > 0) services.PostConfigure<AiOptions>(o => { o.ApiKey = RemoteAnthropicApiKeyOverride; o.ApiKeyIsOverride = true; });
services.AddSingleton<IClaudeClientFactory, ClaudeClientFactory>();
services.AddSingleton<AnthropicAiModel>();
services.AddOptions<WinstonOptions>().BindConfiguration(WinstonOptions.Section);
services.AddScoped<IWinstonProposalStore, DapperWinstonProposalStore>();
services.AddScoped<IWinstonOutcomeStore, DapperWinstonOutcomeStore>();
services.AddSingleton<OfflineAiModel>();
services.AddScoped<Func<IAiToolbox>>(sp => () => ActivatorUtilities.CreateInstance<AiToolbox>(sp));
services.AddScoped<IAiUsageStore, DapperAiUsageStore>();
services.AddScoped<IDataOpsStore, DapperDataOpsStore>();
services.AddScoped<IDataOpsService, DataOpsService>();
services.AddScoped<IDatasetReader>(sp => sp.GetRequiredService<IDataOpsService>());
services.AddScoped<IExceptionRuleStore, DapperExceptionRuleStore>();
services.AddScoped<IExceptionRuleService, ExceptionRuleService>();
services.AddScoped<IGovernanceStore, DapperGovernanceStore>();
services.AddScoped<IGovernanceService, GovernanceService>();
services.AddScoped<IGovernanceReader>(sp => sp.GetRequiredService<IGovernanceService>());
services.AddScoped<IAccessStore, DapperAccessStore>();
services.AddScoped<IAccessAdminService, AccessAdminService>();
services.AddScoped<IAccessReviewReader>(sp => sp.GetRequiredService<IAccessAdminService>());
services.AddScoped<IPropertyStructureStore, DapperPropertyStructureStore>();
services.AddScoped<IPropertyStructureService, PropertyStructureService>();
services.AddScoped<IPropertyStructureReader>(sp => sp.GetRequiredService<IPropertyStructureService>());
services.AddScoped<IAnnotationStore, DapperAnnotationStore>();
services.AddScoped<IAnnotationService, AnnotationService>();
services.AddScoped<IThreadStore, DapperThreadStore>();
services.AddScoped<IThreadService, ThreadService>();
services.AddScoped<IThreadReader>(sp => sp.GetRequiredService<IThreadService>());
services.AddSingleton<Presence>();
services.AddScoped<IReportCollabStore, DapperReportCollabStore>();
services.AddScoped<IReportCollabService, ReportCollabService>();
services.AddScoped<IReportRecipientReader>(sp => sp.GetRequiredService<IReportCollabService>());
services.AddScoped<IMeetingPackReader>(sp => sp.GetRequiredService<IReportCollabService>());
services.AddScoped<IPartnerWorkStore, DapperPartnerWorkStore>();
services.AddScoped<IPartnerOutcomeStore, DapperPartnerOutcomeStore>();
services.AddScoped<IPartnerOutcomeService, PartnerOutcomeService>();
services.AddScoped<IPartnerWorkService, PartnerWorkService>();
services.AddScoped<IDevelopmentGateStore, DapperDevelopmentGateStore>();
services.AddScoped<IDevelopmentGateService, DevelopmentGateService>();
services.AddScoped<IProjectGateReader>(sp => sp.GetRequiredService<IDevelopmentGateService>());
services.AddScoped<ICollectionsForecastService, CollectionsForecastService>();
services.AddScoped<IAiOrchestrator, AiOrchestrator>();
services.AddScoped<IWinstonBriefingService, WinstonBriefingService>();
services.AddScoped<IWinstonStarterService, WinstonStarterService>();
services.AddScoped<IHomeScorecardService, HomeScorecardService>();
services.AddScoped<IWinstonProposalCheck, WinstonProposalCheck>();
services.AddScoped<ISavedViewStore, DapperSavedViewStore>();
services.AddScoped<IReportStore, DapperReportStore>();
services.AddScoped<IReportReader>(sp => sp.GetRequiredService<IReportStore>());
services.AddScoped<IScreenTables, ScreenTables>();
services.AddScoped<IExportService, ExportService>();
if (builder.Configuration.GetValue("Jobs:RunnerEnabled", true)) services.AddHostedService<ExportJobRunner>();
if (builder.Configuration.GetValue("Jobs:ExceptionRulesEnabled", true)) services.AddHostedService<ExceptionRuleRunner>();
services.AddScoped<IAppEventStore, DapperAppEventStore>();
if (builder.Configuration.GetValue("Jobs:AppEventsEnabled", true)) services.AddHostedService<AppEventRunner>();

// Mycroft (M2): the capture stage. The provider is the simulation unless Mycroft:Capture:Provider is Cdc; the workers start only when Mycroft:Enabled is true (the tests turn it off).
services.AddOptions<MycroftOptions>().BindConfiguration(MycroftOptions.Section);
var mycroftOptions = builder.Configuration.GetSection(MycroftOptions.Section).Get<MycroftOptions>() ?? new MycroftOptions();
// Mycroft (M7): the in-app demonstration reset. One gate is the workers' pause and the maintenance switch; the scripts are embedded from db/ at build time (see the csproj).
services.AddOptions<DemoOptions>().BindConfiguration(DemoOptions.Section);
services.AddSingleton<DemoResetGate>();
services.AddSingleton<IDemoResetGate>(sp => sp.GetRequiredService<DemoResetGate>());
services.AddSingleton<IResetScripts, EmbeddedResetScripts>();
services.AddSingleton<IResetExecutor>(_ => new SqlResetExecutor(builder.Configuration["Demo:ResetConnectionString"] is { Length: > 0 } resetCs ? resetCs : connectionString));
services.AddScoped<IDemoResetStore, DapperDemoResetStore>();
services.AddSingleton<IDemoResetService, DemoResetService>();
services.AddScoped<IMycroftResetService, MycroftResetService>();
services.AddScoped<IMycroftCaptureStore, DapperMycroftCaptureStore>();
services.AddScoped<IMycroftHostStore, DapperMycroftHostStore>();
services.AddScoped<IMycroftAdminStore, DapperMycroftAdminStore>();
services.AddScoped<IMycroftAdminService, MycroftAdminService>();
services.AddScoped<IMycroftHealthReader>(sp => sp.GetRequiredService<IMycroftAdminService>());
// Mycroft (M8): live settings (the administrator's changes over the configuration), the console reads and event replay.
services.AddScoped<IRuntimeSettingStore, DapperRuntimeSettingStore>();
services.AddSingleton<IRuntimeSettings, RuntimeSettings>();
services.AddScoped<IMycroftConfigService, MycroftConfigService>();
services.AddScoped<IMycroftSettingsReader>(sp => sp.GetRequiredService<IMycroftConfigService>());
services.AddScoped<IMycroftConsoleStore, DapperMycroftConsoleStore>();
services.AddScoped<IMycroftConsoleService, MycroftConsoleService>();
services.AddScoped<IMycroftConsoleReader>(sp => sp.GetRequiredService<IMycroftConsoleService>());
// Mycroft (M4): the Simulator (four fixed procedures change demonstration facts) and the activity timeline.
services.AddScoped<ISimulatorStore, DapperSimulatorStore>();
services.AddScoped<ISeasonStore, DapperSeasonStore>();
services.AddScoped<IPredictionStore, DapperPredictionStore>();
services.AddScoped<IAutomationStore, DapperAutomationStore>();
services.AddScoped<IAutomationService, AutomationService>();
services.AddScoped<IAutomationReader>(sp => sp.GetRequiredService<IAutomationService>());
services.AddScoped<ISeasonReader>(sp => sp.GetRequiredService<ISeasonService>());
services.AddScoped<IPredictionReader, PredictionService>();
services.AddScoped<ISeasonService, SeasonService>();
services.AddHostedService<SeasonDateRestore>();
services.AddScoped<ISimulatorService, SimulatorService>();
services.AddScoped<ISimulatorReader>(sp => sp.GetRequiredService<ISimulatorService>());
services.AddScoped<IRebaselineService, RebaselineService>();
services.AddScoped<IMycroftActivityStore, DapperMycroftActivityStore>();
services.AddScoped<IMycroftActivityService, MycroftActivityService>();
services.AddScoped<IMycroftActivityReader>(sp => sp.GetRequiredService<IMycroftActivityService>());
services.AddScoped<CaptureCycle>();
// Mycroft (M3): the rule engine. Evaluators are scoped (they read through scoped stores); a new rule is an evaluator class registered here, a rule version in the seed and a fixture.
services.AddScoped<DapperMycroftRuleStore>();
services.AddScoped<IMycroftRuleStore>(sp => sp.GetRequiredService<DapperMycroftRuleStore>());
services.AddScoped<IRuleSourceReader>(sp => sp.GetRequiredService<DapperMycroftRuleStore>());
services.AddScoped<IMycroftFindingStore, DapperMycroftFindingStore>();
services.AddScoped<IMycroftFindingReader, DapperMycroftFindingReader>();
services.AddScoped<IRuleEvaluator, StageAgingEvaluator>();
services.AddScoped<IRuleEvaluator, WorkOrderAgingEvaluator>();
services.AddScoped<IRuleEvaluator, PaceShortfallEvaluator>();
services.AddScoped<IRuleEvaluator, StageConversionEvaluator>();
services.AddScoped<IRuleEvaluator, TurnReadinessEvaluator>();
services.AddScoped<IRuleEvaluator, BacklogAgeEvaluator>();
services.AddScoped<IRuleEvaluator, CrewReworkEvaluator>();
services.AddScoped<IRuleEvaluator, CrewMeasureEvaluator>();
services.AddScoped<IRuleEvaluator, PeerOutlierEvaluator>();
services.AddScoped<IRuleEvaluator, NoiBehindBudgetEvaluator>();
services.AddScoped<IRuleEvaluator, BudgetVarianceEvaluator>();
services.AddScoped<IRuleEvaluator, DatasetFreshnessEvaluator>();
services.AddScoped<IRuleEvaluator, CaptureLagEvaluator>();
services.AddScoped<EvaluatorRegistry>();
services.AddScoped<FindingEngine>();
services.AddScoped<IMycroftFindingService, MycroftFindingService>();
services.AddScoped<IMycroftRuleListReader>(sp => sp.GetRequiredService<IMycroftFindingService>());
if (mycroftOptions.Capture.IsSimulated)
{
    services.AddScoped<SimulatedCaptureProvider>();
    services.AddScoped<IChangeCaptureProvider>(sp => sp.GetRequiredService<SimulatedCaptureProvider>());
    services.AddScoped<ISimulatedCaptureControl>(sp => sp.GetRequiredService<SimulatedCaptureProvider>());
}
else services.AddScoped<IChangeCaptureProvider, SqlServerCdcProvider>();
if (mycroftOptions.Enabled)
{
    services.AddHostedService<CaptureWorker>();
    services.AddHostedService<PlannerWorker>();
    services.AddHostedService<EvaluatorWorker>();
    services.AddHostedService<CampusInsights.Api.Mycroft.Live.HintWorker>();
    if (mycroftOptions.Capture.IsSimulated) services.AddHostedService<SimulatedCaptureAgentWorker>();
}
services.AddScoped<IActionStore, DapperActionStore>();
services.AddScoped<IResponsibilityStore, DapperResponsibilityStore>();
services.AddScoped<IResponsibilityService, ResponsibilityService>();
services.AddScoped<IDutyOverviewReader>(sp => sp.GetRequiredService<IResponsibilityService>());
services.AddScoped<IInboxStore, DapperInboxStore>();
services.AddScoped<IInboxService, InboxService>();
services.AddScoped<IInboxReader>(sp => sp.GetRequiredService<IInboxService>());
services.AddScoped<IDutyHandoffStore, DapperDutyHandoffStore>();
services.AddScoped<IDutyHandoffService, DutyHandoffService>();
services.AddScoped<ICaseStore, DapperCaseStore>();
services.AddScoped<ICaseService, CaseService>();
services.AddScoped<IHandoverStore, DapperHandoverStore>();
services.AddScoped<IHandoverService, HandoverService>();
services.AddScoped<IHandoverReader>(sp => sp.GetRequiredService<IHandoverService>());
services.AddScoped<IKnowledgeStore, DapperKnowledgeStore>();
services.AddScoped<IKnowledgeService, KnowledgeService>();
services.AddScoped<IKnowledgeReader>(sp => sp.GetRequiredService<IKnowledgeService>());
services.AddScoped<IRollOutStore, DapperRollOutStore>();
services.AddScoped<IRollOutService, RollOutService>();
services.AddScoped<IRollOutReader>(sp => sp.GetRequiredService<IRollOutService>());
services.AddScoped<IHealthMeasureStore, DapperHealthMeasureStore>();
services.AddScoped<ICollaborationHealthService, CollaborationHealthService>();
services.AddScoped<IBlockerStore, DapperBlockerStore>();
services.AddScoped<IBlockerService, BlockerService>();
services.AddScoped<IFigureQuestionStore, DapperFigureQuestionStore>();
services.AddScoped<IFigureQuestionService, FigureQuestionService>();
services.AddScoped<IPlaceStore, DapperPlaceStore>();
services.AddScoped<IPlaceService, PlaceService>();
services.AddScoped<IPlaceReader>(sp => sp.GetRequiredService<IPlaceService>());
services.AddScoped<IAnnouncementStore, DapperAnnouncementStore>();
services.AddScoped<IAnnouncementService, AnnouncementService>();
services.AddScoped<IAnnouncementReader>(sp => sp.GetRequiredService<IAnnouncementService>());
services.AddScoped<IDayStore, DapperDayStore>();
services.AddScoped<IFieldCheckStore, DapperFieldCheckStore>();
services.AddScoped<IFieldCheckService, FieldCheckService>();
services.AddScoped<IFieldCheckReader>(sp => sp.GetRequiredService<IFieldCheckService>());
services.AddScoped<IDayService, DayService>();
services.AddScoped<IDayReader>(sp => sp.GetRequiredService<IDayService>());
services.AddScoped<IIncidentStore, DapperIncidentStore>();
services.AddScoped<IIncidentService, IncidentService>();
services.AddScoped<IIncidentReader>(sp => sp.GetRequiredService<IIncidentService>());
services.AddScoped<IResidentNoticeStore, DapperResidentNoticeStore>();
services.AddScoped<ISlackIncidentStore, DapperSlackIncidentStore>();
services.AddScoped<ISlackInteractiveStore, DapperSlackInteractiveStore>();
services.AddScoped<CampusInsights.Api.Services.Slack.ISlackInteractive, CampusInsights.Api.Services.Slack.SlackInteractive>();
services.AddScoped<IResidentNoticeService, ResidentNoticeService>();
services.AddScoped<IResidentNoticeReader>(sp => sp.GetRequiredService<IResidentNoticeService>());
services.AddScoped<IEarlyWarningStore, DapperEarlyWarningStore>();
services.AddScoped<IEarlyWarningService, EarlyWarningService>();
services.AddScoped<IHorizonReader>(sp => sp.GetRequiredService<IEarlyWarningService>());
services.AddScoped<ICycleStore, DapperCycleStore>();
services.AddScoped<ICycleService, CycleService>();
services.AddScoped<ICycleReader>(sp => sp.GetRequiredService<ICycleService>());
services.AddScoped<ICommentaryStore, DapperCommentaryStore>();
services.AddScoped<ICommentaryService, CommentaryService>();
services.AddScoped<ICommentaryReader>(sp => sp.GetRequiredService<ICommentaryService>());
services.AddScoped<IPublicationStore, DapperPublicationStore>();
services.AddScoped<IPublicationService, PublicationService>();
services.AddScoped<IPublicationReader>(sp => sp.GetRequiredService<IPublicationService>());
services.AddScoped<IMeetingStore, DapperMeetingStore>();
services.AddScoped<IMeetingService, MeetingService>();
services.AddScoped<IMeetingReader>(sp => sp.GetRequiredService<IMeetingService>());
services.AddScoped<IDecisionAskStore, DapperDecisionAskStore>();
services.AddScoped<IDecisionAskService, DecisionAskService>();
services.AddScoped<IDecisionReader>(sp => sp.GetRequiredService<IDecisionAskService>());
services.AddScoped<ICommChangeStore, DapperCommChangeStore>();
// Slack, simulated (collaboration SL1): no real adapter exists, so anything but Slack:Mode=Simulated sends nothing.
services.AddScoped<ISlackOutboxStore, DapperSlackOutboxStore>();
services.AddScoped<ISlackAdminStore, DapperSlackAdminStore>();
services.AddScoped<ISlackSimStore, DapperSlackSimStore>();
services.AddScoped<ISlackInboundStore, DapperSlackInboundStore>();
services.AddScoped<ISlackLinkStore, DapperSlackLinkStore>();
services.AddScoped<ISlackFollowStore, DapperSlackFollowStore>();
services.AddScoped<ISlackDigestStore, DapperSlackDigestStore>();
services.AddScoped<ISlackShareStore, DapperSlackShareStore>();
services.AddScoped<ISlackConnectStore, DapperSlackConnectStore>();
services.AddScoped<CampusInsights.Api.Services.Slack.ISlackConnectService, CampusInsights.Api.Services.Slack.SlackConnectService>();
services.AddScoped<CampusInsights.Api.Services.Slack.ISlackShareListReader>(sp => sp.GetRequiredService<CampusInsights.Api.Services.Slack.ISlackConnectService>());
services.AddScoped<CampusInsights.Api.Services.Slack.ISlackShareService, CampusInsights.Api.Services.Slack.SlackShareService>();
services.AddScoped<CampusInsights.Api.Services.Slack.ISlackReceiver, CampusInsights.Api.Services.Slack.SlackReceiver>();
services.AddScoped<CampusInsights.Api.Services.Slack.ISlackActionHandler, CampusInsights.Api.Services.Slack.SlackActionHandler>();
services.AddScoped<CampusInsights.Api.Services.Slack.ISlackLinkService, CampusInsights.Api.Services.Slack.SlackLinkService>();
services.AddScoped<CampusInsights.Api.Services.Slack.ISlackAdminService, CampusInsights.Api.Services.Slack.SlackAdminService>();
services.AddScoped<CampusInsights.Api.Services.Slack.ISlackHealthReader>(sp => sp.GetRequiredService<CampusInsights.Api.Services.Slack.ISlackAdminService>());
services.AddScoped<CampusInsights.Api.Services.Slack.ISlackApi, CampusInsights.Api.Services.Slack.SimulatedSlackApi>();
if (string.Equals(builder.Configuration["Slack:Mode"], SlackOptions.SimulatedMode, StringComparison.OrdinalIgnoreCase) && builder.Configuration.GetValue("Jobs:SlackDeliveryEnabled", true))
    services.AddHostedService<CampusInsights.Api.Services.Slack.SlackDeliveryWorker>();
services.AddScoped<ILiveService, LiveService>();
if (builder.Configuration.GetValue("Jobs:LiveHintsEnabled", true)) services.AddHostedService<CampusInsights.Api.Live.LiveHintWorker>();
services.AddScoped<IActionService, ActionService>();
services.AddScoped<IWorkReader>(sp => sp.GetRequiredService<IActionService>());
services.AddScoped<IWorkItemReader>(sp => sp.GetRequiredService<IActionService>());
services.AddScoped<ICaseReader>(sp => sp.GetRequiredService<ICaseService>());
services.AddScoped<IBlockerReader>(sp => sp.GetRequiredService<IBlockerService>());
services.AddScoped<IDutyReader>(sp => sp.GetRequiredService<IResponsibilityService>());
services.AddScoped<IFindingReader>(sp => sp.GetRequiredService<IMycroftFindingService>());
services.AddScoped<ICollaborationStore, DapperCollaborationStore>();
services.AddScoped<ICollaborationService, CollaborationService>();
services.AddScoped<IApprovalReader>(sp => sp.GetRequiredService<ICollaborationService>());
services.AddScoped<IPricingStore, DapperPricingStore>();
services.AddScoped<IPricingService, PricingService>();
services.AddScoped<IResidentCollectionsStore, DapperResidentCollectionsStore>();
services.AddScoped<IResidentCollectionsService, ResidentCollectionsService>();
services.AddScoped<ITurnStore, DapperTurnStore>();
services.AddScoped<IRecordStore, DapperRecordStore>();
services.AddScoped<IRecordService, RecordService>();
services.AddScoped<IPlannerStore, DapperPlannerStore>();
services.AddScoped<IPlannerService, PlannerService>();
services.AddScoped<IInsightStore, DapperInsightStore>();
services.AddScoped<IInsightService, InsightService>();
services.AddScoped<IProcessTimeReader>(sp => sp.GetRequiredService<IInsightService>());
services.AddScoped<IValueRecordReader>(sp => sp.GetRequiredService<IInsightService>());
services.AddScoped<ITurnService, TurnService>();
services.AddScoped<IReviewStore, DapperReviewStore>();
services.AddScoped<IReviewFactsReader>(sp => sp.GetRequiredService<IReviewStore>());
services.AddScoped<IPricingReader>(sp => sp.GetRequiredService<IPricingService>());
services.AddScoped<ICollectionsReader>(sp => sp.GetRequiredService<IResidentCollectionsService>());
services.AddScoped<ITurnReader>(sp => sp.GetRequiredService<ITurnService>());
services.AddScoped<ITeamworkStore, DapperTeamworkStore>();
services.AddScoped<ITeamworkService, TeamworkService>();
services.AddScoped<ITeamworkReader>(sp => sp.GetRequiredService<ITeamworkService>());
services.AddScoped<IStudioService, StudioService>();
services.AddScoped<IReviewService, ReviewService>();
services.AddScoped<IFollowThroughStore, DapperFollowThroughStore>();
services.AddScoped<IFollowThroughService, FollowThroughService>();
services.AddScoped<ISnapshotReader>(sp => sp.GetRequiredService<IFollowThroughService>());
services.AddSingleton<IIdempotencyGuard, IdempotencyGuard>();
services.AddSingleton(new LivingOptions(builder.Configuration.GetValue<bool>("Living:DemoControls")));
services.AddScoped<ILivingStore, DapperLivingStore>();
services.AddScoped<ILivingService, LivingService>();
services.AddScoped<IConstituentStore, DapperConstituentStore>();
services.AddScoped<IConstituentService, ConstituentService>();
services.AddScoped<IFamilyInvitationStore, DapperFamilyInvitationStore>();
services.AddScoped<IFamilyInvitationService, FamilyInvitationService>();
services.AddScoped<ILeasingPublicStore, DapperLeasingPublicStore>();
services.AddScoped<ILeasingPublicService, LeasingPublicService>();
services.AddScoped<ILeasingProspectStore, DapperLeasingProspectStore>();
services.AddScoped<ILeasingProspectService, LeasingProspectService>();
services.AddScoped<ILeasingApplicationStore, DapperLeasingApplicationStore>();
services.AddScoped<ILeasingApplicationService, LeasingApplicationService>();
services.AddScoped<ILeasingPartyStore, DapperLeasingPartyStore>();
services.AddScoped<ILeasingPartyService, LeasingPartyService>();
services.AddScoped<ILeasingSupportStore, DapperLeasingSupportStore>();
services.AddScoped<ILeasingSupportService, LeasingSupportService>();
services.AddScoped<ILeasingDeskStore, DapperLeasingDeskStore>();
services.AddScoped<ILeasingDeskService, LeasingDeskService>();
services.AddScoped<ILeasingTourDayStore, DapperLeasingTourDayStore>();
services.AddScoped<ILeasingTourDayService, LeasingTourDayService>();
services.AddScoped<ILeasingManagerStore, DapperLeasingManagerStore>();
services.AddScoped<ILeasingManagerService, LeasingManagerService>();
services.AddScoped<ILeasingMarketingStore, DapperLeasingMarketingStore>();
services.AddScoped<ILeasingMarketingService, LeasingMarketingService>();
// The simulated bot check's signing key: set Leasing:ChallengeKey to keep tokens valid across restarts; otherwise a key is made at start-up (nothing is stored or committed).
services.AddSingleton(sp => LeadChallenge.Create(sp.GetRequiredService<IConfiguration>()["Leasing:ChallengeKey"]));
services.AddScoped<IFamilyWorkStore, DapperFamilyWorkStore>();
services.AddScoped<IFamilyWorkService, FamilyWorkService>();
services.AddScoped<IFamilyMoneyStore, DapperFamilyMoneyStore>();
services.AddScoped<IFamilyMoneyService, FamilyMoneyService>();
services.AddScoped<IFamilyMoveInStore, DapperFamilyMoveInStore>();
services.AddScoped<IFamilyMoveInService, FamilyMoveInService>();
services.AddScoped<IFamilySharingStore, DapperFamilySharingStore>();
services.AddScoped<IFamilySharingService, FamilySharingService>();
services.AddScoped<IFamilySupporterStore, DapperFamilySupporterStore>();
services.AddScoped<IFamilyGuarantorStore, DapperFamilyGuarantorStore>();
services.AddScoped<IFamilyGuarantorService, FamilyGuarantorService>();
services.AddScoped<IFamilySupporterService, FamilySupporterService>();
services.AddScoped<IFamilyPayerStore, DapperFamilyPayerStore>();
services.AddScoped<IFamilyPayerService, FamilyPayerService>();
services.AddScoped<IFamilyDelegateStore, DapperFamilyDelegateStore>();
services.AddScoped<IFamilyDelegateService, FamilyDelegateService>();
services.AddScoped<IVendorStore, DapperVendorStore>();
services.AddScoped<IVendorService, VendorService>();
services.AddScoped<IConnectStore, DapperConnectStore>();
services.AddScoped<IConnectService, ConnectService>();
services.AddScoped<IConnectPackageStore, DapperConnectPackageStore>();
services.AddScoped<IConnectReportingService, ConnectReportingService>();
services.AddScoped<IConnectObligationStore, DapperConnectObligationStore>();
services.AddScoped<IConnectObligationService, ConnectObligationService>();
services.AddScoped<IConnectRelayStore, DapperConnectRelayStore>();
services.AddScoped<IConnectRelayService, ConnectRelayService>();
services.AddScoped<IConnectRoomStore, DapperConnectRoomStore>();
services.AddScoped<IConnectRoomService, ConnectRoomService>();
services.AddScoped<ICrewJobStore, DapperCrewJobStore>();
services.AddScoped<ICrewJobService, CrewJobService>();
services.AddScoped<ICrewFieldStore, DapperCrewFieldStore>();
services.AddScoped<ICrewFieldService, CrewFieldService>();
services.AddScoped<ICrewReviewStore, DapperCrewReviewStore>();
services.AddScoped<ICrewReviewService, CrewReviewService>();
services.AddScoped<ICrewReviewReader>(sp => sp.GetRequiredService<ICrewReviewService>());
services.AddScoped<ICrewPerformanceStore, DapperCrewPerformanceStore>();
services.AddScoped<ICrewPerformanceService, CrewPerformanceService>();
services.AddScoped<ILeasingFunnelStore, DapperLeasingFunnelStore>();
services.AddScoped<ILeasingFunnelService, LeasingFunnelService>();
services.AddScoped<ICrewBatchStore, DapperCrewBatchStore>();
services.AddScoped<ICrewBatchService, CrewBatchService>();
services.AddScoped<ITouchpointStore, DapperTouchpointStore>();
services.AddScoped<ITouchpointService, TouchpointService>();
services.AddScoped<IMoveInStore, DapperMoveInStore>();
services.AddScoped<IMoveInService, MoveInService>();
services.AddScoped<IAskStore, DapperAskStore>();
services.AddScoped<IAskService, AskService>();
services.AddScoped<IDailyStore, DapperDailyStore>();
services.AddScoped<IDailyService, DailyService>();
services.AddScoped<ICommunityStore, DapperCommunityStore>();
services.AddScoped<ICommunityService, CommunityService>();
services.AddScoped<IHouseholdStore, DapperHouseholdStore>();
services.AddScoped<IHouseholdService, HouseholdService>();
services.AddScoped<IDeskStore, DapperDeskStore>();
services.AddScoped<IDeskService, DeskService>();
services.AddScoped<IAssistantStore, DapperAssistantStore>();
services.AddScoped<IAssistantService, AssistantService>();
services.AddScoped<ILivingManagerStore, DapperLivingManagerStore>();
services.AddScoped<ILivingManagerService, LivingManagerService>();
services.AddScoped<ICommunityLifeStore, DapperCommunityLifeStore>();
services.AddScoped<ICommunityLifeService, CommunityLifeService>();
services.AddScoped<ILivingRenewalStore, DapperLivingRenewalStore>();
services.AddScoped<ILivingRenewalService, LivingRenewalService>();
services.AddScoped<IMoveOutStore, DapperMoveOutStore>();
services.AddScoped<IMoveOutService, MoveOutService>();
services.AddScoped<ILivingToolService, LivingToolService>();
services.AddScoped<ITeamToolService, TeamToolService>();
services.AddScoped<IFamilyToolService, FamilyToolService>();
services.AddScoped<ILeasingToolService, LeasingToolService>();
services.AddScoped<ILeasingTeamToolService, LeasingTeamToolService>();
services.AddScoped<ILivingRecordsService, LivingRecordsService>();
services.AddScoped<IResidentCommsStore, DapperResidentCommsStore>();
services.AddScoped<IResidentCommsService, ResidentCommsService>();
services.AddScoped<IResidentCommsReader>(sp => sp.GetRequiredService<IResidentCommsService>());
services.AddScoped<IAccessService, AccessService>();
services.AddScoped<IDataScopeStore, DapperDataScopeStore>();
services.AddScoped<IDataScopeService, DataScopeService>();
services.AddScoped<IPartnerDataScopeService, PartnerDataScopeService>();
services.AddSingleton<IAnalysisDrafter, ClaudeAnalysisDrafter>();
services.AddSingleton<IResultSummariser, ClaudeResultSummariser>();
services.AddScoped<IDataScopeAskService, DataScopeAskService>();
services.AddScoped<IAnalysisSetStore, DapperAnalysisSetStore>();
services.AddScoped<IAnalysisSetService, AnalysisSetService>();
services.AddScoped<IAnalysisStore, DapperAnalysisStore>();
services.AddScoped<IAnalysisService, AnalysisService>();
services.AddScoped<IDataScopeExportService, DataScopeExportService>();
services.AddScoped<IScheduledAnalysisService, ScheduledAnalysisService>();
services.AddScoped<IWorkspaceService, WorkspaceService>();

services.AddExceptionHandler<ApiExceptionHandler>();
services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx => Problems.Normalise(ctx.HttpContext, ctx.ProblemDetails));

services.ConfigureOptions<ConfigureJwtBearer>();
services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
// Secure by default: every endpoint needs a signed-in user unless it says AllowAnonymous. Route guards in the client are only UX.
services.AddAuthorizationBuilder().SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.OnRejected = (ctx, _) => new ValueTask(Problems.Write(ctx.HttpContext, ErrorCodes.RateLimited, "Too many requests. Try again shortly.", StatusCodes.Status429TooManyRequests));
});
services.AddOptions<RateLimiterOptions>().Configure<IOptions<AuthOptions>>((o, auth) =>
{
    o.AddPolicy(AuthEndpoints.LoginLimiter, http =>
        RateLimitPartition.GetFixedWindowLimiter(http.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = auth.Value.LoginAttemptsPerMinute,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        }));
});
services.AddOptions<RateLimiterOptions>().Configure<IConfiguration>((o, config) =>
{
    // Anonymous read-only browsing has its own budget so it cannot use up sign-in attempts (starting value, untuned).
    var browsePerMinute = config.GetValue("RateLimit:PublicBrowsePerMinute", 120);
    o.AddPolicy(AuthEndpoints.BrowseLimiter, http =>
        RateLimitPartition.GetFixedWindowLimiter(http.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = browsePerMinute,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        }));
    var perMinute = config.GetValue("RateLimit:RequestsPerMinute", 300);
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http =>
        http.Request.Path.StartsWithSegments("/health")
            ? RateLimitPartition.GetNoLimiter("health")
            : RateLimitPartition.GetFixedWindowLimiter(http.User.FindFirst(Claims.Subject)?.Value ?? http.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = perMinute,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }));
});

builder.WebHost.ConfigureKestrel(k =>
{
    k.AddServerHeader = false;
    k.Limits.MaxRequestBodySize = builder.Configuration.GetValue("Limits:MaxRequestBodyBytes", 1_048_576L);
    k.Limits.MaxRequestHeadersTotalSize = 32 * 1024;
    k.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(15);
});

var origins = RemoteCorsOriginsOverride.Length > 0
    ? RemoteCorsOriginsOverride.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    : builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials().WithExposedHeaders(Correlation.Header)));

// Brotli and gzip for JSON. HTTPS compression is on: responses never echo secrets next to attacker-chosen text.
services.AddResponseCompression(o =>
{
    o.EnableForHttps = true;
    o.MimeTypes = o.MimeTypes.Concat(["application/problem+json"]);
});

services.AddEndpointsApiExplorer();
services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo { Title = "Campus Insights API", Version = "v1" });
    o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Paste the accessToken from POST /api/v1/auth/login.",
    });
    o.AddSecurityRequirement(doc => new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", doc)] = [] });
});

var app = builder.Build();

app.UseMiddleware<CorrelationMiddleware>();
app.UseMiddleware<RequestTimingMiddleware>();
app.UseApiSecurityHeaders();
app.UseResponseCompression();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseExceptionHandler();
app.UseStatusCodePages();
// Swagger is on in every environment, production included (the API serves only synthetic demo data). Set Swagger:Enabled to false to switch it off.
if (app.Configuration.GetValue("Swagger:Enabled", true))
{
    app.UseSwagger();
    app.UseSwaggerUI(o => o.SwaggerEndpoint("/swagger/v1/swagger.json", "Campus Insights API v1"));
}
app.UseCors();
app.UseMiddleware<DemoMaintenanceMiddleware>();
app.UseMiddleware<AppSwitchMiddleware>();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapHealthEndpoints();
app.MapHub<CampusInsights.Api.Mycroft.Live.MycroftHub>(CampusInsights.Api.Mycroft.Live.MycroftHub.Path);
app.MapHub<CampusInsights.Api.Live.LiveHub>(CampusInsights.Api.Live.LiveHub.Path);
var v1 = app.MapGroup("/api/v1");
v1.MapAuthEndpoints();
v1.MapIdentityEndpoints();
v1.MapReferenceEndpoints();
v1.MapAnalyticsEndpoints();
v1.MapDashboardEndpoints();
v1.MapFinanceEndpoints();
v1.MapFacilitiesEndpoints();
v1.MapDataScopeEndpoints();
v1.MapRenewalEndpoints();
v1.MapPipelineEndpoints();
v1.MapEnterpriseEndpoints();
v1.MapExpenseEndpoints();
v1.MapDevelopmentEndpoints();
v1.MapPartnershipEndpoints();
v1.MapInvestorEndpoints();
v1.MapReportEndpoints();
v1.MapForecastEndpoints();
v1.MapScenarioEndpoints();
v1.MapToolEndpoints();
v1.MapAppToolEndpoints();
v1.MapKpiEndpoints();
v1.MapRecommendationEndpoints();
v1.MapOutcomeEndpoints();
v1.MapChartLoopEndpoints();
v1.MapAiEndpoints();
v1.MapOpsEndpoints();
v1.MapDataOpsEndpoints();
v1.MapMycroftAdminEndpoints();
v1.MapMycroftFindingEndpoints();
v1.MapMycroftConsoleEndpoints();
v1.MapSimulatorEndpoints();
v1.MapDemoResetEndpoints();
v1.MapExceptionRuleEndpoints();
v1.MapGovernanceEndpoints();
v1.MapAccessEndpoints();
v1.MapPropertyStructureEndpoints();
v1.MapAnnotationEndpoints();
v1.MapThreadEndpoints();
v1.MapCaseEndpoints();
v1.MapHandoverEndpoints();
v1.MapKnowledgeEndpoints();
v1.MapRollOutEndpoints();
v1.MapPlaceEndpoints();
v1.MapAnnouncementEndpoints();
v1.MapDayEndpoints();
v1.MapFieldCheckEndpoints();
v1.MapIncidentEndpoints();
v1.MapResidentNoticeEndpoints();
v1.MapEarlyWarningEndpoints();
v1.MapCycleEndpoints();
v1.MapCommentaryEndpoints();
v1.MapDecisionAskEndpoints();
v1.MapMeetingEndpoints();
v1.MapPublicationEndpoints();
v1.MapReportCollabEndpoints();
v1.MapPartnerWorkEndpoints();
v1.MapDevelopmentGateEndpoints();
v1.MapActionEndpoints();
v1.MapResponsibilityEndpoints();
v1.MapInboxEndpoints();
v1.MapSlackEndpoints();
app.MapSlackInbound();
v1.MapLiveEndpoints();
v1.MapCollaborationEndpoints();
v1.MapPricingEndpoints();
v1.MapResidentCollectionsEndpoints();
v1.MapTurnEndpoints();
v1.MapReviewEndpoints();
v1.MapWorklistDashboardEndpoints();
v1.MapTeamworkEndpoints();
v1.MapFollowThroughEndpoints();
v1.MapDemoDateEndpoints();
v1.MapLivingEndpoints();
v1.MapConstituentEndpoints();
v1.MapFamilyInvitationEndpoints();
v1.MapLeasingPublicEndpoints();
v1.MapLeasingProspectEndpoints();
v1.MapLeasingApplicationEndpoints();
v1.MapLeasingPartyEndpoints();
v1.MapLeasingSupportEndpoints();
v1.MapLeasingDeskEndpoints();
v1.MapLeasingTourDayEndpoints();
v1.MapLeasingManagerEndpoints();
v1.MapLeasingMarketingEndpoints();
v1.MapFamilyWorkEndpoints();
v1.MapFamilyMoneyEndpoints();
v1.MapFamilyMoveInEndpoints();
v1.MapFamilySharingEndpoints();
v1.MapFamilySupporterEndpoints();
v1.MapFamilyGuarantorEndpoints();
v1.MapFamilyDelegateEndpoints();
v1.MapFamilyPayerEndpoints();
v1.MapVendorEndpoints();
v1.MapConnectEndpoints();
v1.MapCrewJobEndpoints();
v1.MapCrewFieldEndpoints();
v1.MapCrewReviewEndpoints();
v1.MapCrewPerformanceEndpoints();
v1.MapLeasingFunnelEndpoints();
v1.MapCrewBatchEndpoints();
v1.MapTouchpointEndpoints();
v1.MapMoveInEndpoints();
v1.MapAskEndpoints();
v1.MapDailyEndpoints();
v1.MapCommunityEndpoints();
v1.MapHouseholdMemberEndpoints();
v1.MapLivingDeskEndpoints();
v1.MapLivingAssistantEndpoints();
v1.MapLivingManagerEndpoints();
v1.MapCommunityLifeEndpoints();
v1.MapLivingRenewalEndpoints();
v1.MapMoveOutEndpoints();
v1.MapResidentCommsEndpoints();
v1.MapRecordEndpoints();
v1.MapPlannerEndpoints();
v1.MapSeasonEndpoints();
v1.MapPredictionEndpoints();
v1.MapAutomationEndpoints();
v1.MapInsightEndpoints();

// A start-up line written straight to the console rather than through the logger, so it always shows whatever the log level is (logging is Warning and above).
app.Lifetime.ApplicationStarted.Register(() =>
{
    var urls = app.Urls.Count > 0 ? string.Join(", ", app.Urls) : "no addresses reported";
    Console.WriteLine($"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}] Campus Insights API started ({app.Environment.EnvironmentName}), listening on {urls}");
});

app.Run();

/// <summary>Makes the entry point visible to the integration tests.</summary>
public partial class Program;
