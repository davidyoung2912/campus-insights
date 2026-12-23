using System.Data.Common;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Mycroft.Capture;
using CampusInsights.Api.Mycroft.Hosting;
using CampusInsights.Api.Services;
using CampusInsights.Api.Services.Ai;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CampusInsights.Api.Tests;

/// <summary>Runs the real API pipeline (auth, problem details, rate limits, routing) over in-memory stores, so no SQL Server is needed.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string DemoPassword = "CampusInsights-Demo-2026";
    public const string SigningKey = "test-signing-key-test-signing-key-0123456789-abcdef";
    public const string Issuer = "campus-insights-api";
    public const string Audience = "campus-insights-web";

    private static readonly string DemoHash = new Pbkdf2PasswordHasher().Hash(DemoPassword);

    public InMemoryUserStore Users { get; } = new();
    public InMemoryRefreshTokenStore RefreshTokens { get; } = new();
    public FakeIdentityStore Identity { get; }
    public FakeReferenceStore Reference { get; } = new();
    public FakeAnalyticsStore Analytics { get; } = new();
    public CockpitActionStore Actions { get; } = new();
    public FixtureFinanceStore Finance { get; } = new();
    public FixtureCashApplicationStore CashApplications { get; } = new();
    public FixtureAssetInvestmentStore AssetInvestments { get; } = new();
    public FixtureFacilitiesStore Facilities { get; } = new();
    public FixtureMarketingStore Marketing { get; } = new();
    public FixtureRenewalStore Renewals { get; } = new();
    public FixturePipelineStore Pipeline { get; } = new();
    public FixtureEnterpriseStore Enterprise { get; } = new();
    public FixtureExpenseStore Expenses { get; } = new();
    /// <summary>Only user key 107 (demo.development) holds PROJECT grants; the asset manager (108) has the finance and operations permissions and still sees no project.</summary>
    public FixtureDevelopmentStore Development { get; } = new() { Granted = { 107L } };
    /// <summary>Only user key 110 (demo.partner) holds PARTNERSHIP grants; the asset manager (108) holds PARTNER.READ and still sees no agreement.</summary>
    public FixturePartnershipStore Partnerships { get; } = new() { Granted = { 110L } };
    /// <summary>Only user key 111 (demo.investor, one vehicle) and 106 (demo.legal, every vehicle) hold OWNERSHIP_VEHICLE grants; the asset manager (108) holds INVESTOR.READ and still sees no vehicle.</summary>
    public FixtureInvestorStore Investor { get; } = new();
    public FixtureLegalStore Legal { get; } = new();
    public InMemorySavedViewStore SavedViews { get; } = new();
    public InMemoryReportStore Reports { get; } = new();
    public FakeLivingStore Living { get; } = new();
    public FakeConstituentStore Constituents { get; } = new();
    public FakeFamilySharingStore FamilySharing { get; } = new();
    public FakeFamilySupporterStore FamilySupporter { get; } = new();
    public FakeFamilyGuarantorStore FamilyGuarantor { get; } = new();
    public FakeFamilyDelegateStore FamilyDelegate { get; } = new();
    public FakeFamilyPayerStore FamilyPayer { get; } = new();
    public FakeFamilyOwnStores FamilyOwn { get; } = new();
    public FakeLeasingPages LeasingPages { get; } = new();
    public FakeTouchpointStore Touchpoints { get; } = new();
    public FakeMoveInStore MoveIn { get; } = new();
    public FakeDailyStore Daily { get; } = new();
    public FakeCommunityStore Community { get; } = new();
    public FakeHouseholdStore Household { get; } = new();
    public FakeDeskStore Desk { get; } = new();
    public FakeAssistantStore Assistant { get; } = new();
    public FakeLivingManagerStore Manager { get; } = new();
    public FakeCommunityLifeStore CommunityLife { get; } = new();
    public FakeLivingRenewalStore LivingRenewal { get; } = new();
    public FakeMoveOutStore MoveOut { get; } = new();
    public FakeResidentCommsStore ResidentComms { get; } = new();
    public FakeMycroftAdminStore MycroftAdmin { get; } = new();
    public FakeSimulatorStore Simulator { get; } = new();
    public FakeCaptureControl MycroftControl { get; } = new();
    public FakeRuntimeSettingStore RuntimeSettingsStore { get; } = new();
    public FakeMycroftConsoleStore MycroftConsole { get; } = new();
    public FakeFindingReader MycroftFindings { get; } = new();
    public FakeChangeStore MycroftChanges { get; } = new();
    public FakeCommChangeStore CommChanges { get; } = new();
    public FakeDataScopeStore DataScope { get; } = new();
    public FakeAnalysisSetStore AnalysisSets { get; } = new();
    public FakeAnalysisStore Analyses { get; } = new();

    public ApiFactory()
    {
        Identity = new FakeIdentityStore(Users);
        Users.Add(Guid.Parse("11111111-1111-1111-1111-111111111111"), "demo.analyst", "Demo Business Analyst", "demo.analyst@campusinsights.local", DemoHash, "ANALYST");
        Users.Add(Guid.Parse("22222222-2222-2222-2222-222222222222"), "demo.coo", "Demo COO", "demo.coo@campusinsights.local", DemoHash, "COO");
        Users.Add(Guid.Parse("33333333-3333-3333-3333-333333333333"), "demo.cfo", "Demo Finance", "demo.cfo@campusinsights.local", DemoHash, "CFO");
        Users.Add(Guid.Parse("44444444-4444-4444-4444-444444444444"), "demo.dataadmin", "Demo Data Administrator", "demo.dataadmin@campusinsights.local", DemoHash, "DATA_ADMIN");
        Users.Add(Guid.Parse("55555555-5555-5555-5555-555555555555"), "demo.facilities", "Demo Facilities", "demo.facilities@campusinsights.local", DemoHash, "FACILITIES");
        Users.Add(Guid.Parse("66666666-6666-6666-6666-666666666666"), "demo.marketing", "Demo Marketing", "demo.marketing@campusinsights.local", DemoHash, "MARKETING");
        Users.Add(Guid.Parse("77777777-7777-7777-7777-777777777777"), "demo.legal", "Demo Legal", "demo.legal@campusinsights.local", DemoHash, "LEGAL_RISK");
        Users.Add(Guid.Parse("99999999-9999-9999-9999-999999999999"), "demo.development", "Demo Development", "demo.development@campusinsights.local", DemoHash, "DEVELOPMENT");
        Users.Add(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), "demo.asset", "Demo Asset Manager", "demo.asset@campusinsights.local", DemoHash, "ASSET_MANAGER");
        Users.Add(Guid.Parse("88888888-8888-8888-8888-888888888888"), "demo.owner", "Demo Owner Reporter", "demo.owner@campusinsights.local", DemoHash, "OWNER_REPORTER");
        Users.Add(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"), "demo.partner", "Demo Partnership Manager", "demo.partner@campusinsights.local", DemoHash, "UNIVERSITY_PARTNERSHIP");
        Users.Add(Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"), "demo.investor", "Demo Investor Reporting", "demo.investor@campusinsights.local", DemoHash, "INVESTOR_REPORTING");
        // Campus Living, the staff side (CL7): two people who may send (a second person is needed to approve a large send) and one who may only read.
        Users.Add(Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"), "demo.comms1", "Demo Comms One", "demo.comms1@campusinsights.local", DemoHash, "COMMS_SENDER");
        Users.Add(Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeef"), "demo.comms2", "Demo Comms Two", "demo.comms2@campusinsights.local", DemoHash, "COMMS_SENDER");
        Users.Add(Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeee0"), "demo.commsread", "Demo Comms Reader", "demo.commsread@campusinsights.local", DemoHash, "COMMS_READER");
        // Campus Living: a resident is in the RESIDENT access domain and holds only LIVING.USE.
        Users.Add(Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"), "demo.living.daily", "Priya", "demo.living.daily@campusinsights.local", DemoHash, "RESIDENT");
        Users.Get("demo.living.daily").AccessDomainCode = "RESIDENT";
        // The Campus apps (CE4): one account for each audience, each in its own access domain and role. The guarantor also gets a second family relationship so switching can be tested.
        foreach (var (guid, name, role, domain, product, code, org, property) in new (string, string, string, string, string, string, string?, string?)[]
        {
            ("f1111111-1111-1111-1111-111111111111", "demo.family.guarantor", "FAMILY_MEMBER", "FAMILY", "family", "GUARANTOR", null, "Harborstone"),
            ("f5555555-5555-5555-5555-555555555555", "demo.family.payer", "FAMILY_MEMBER", "FAMILY", "family", "PAYER", null, "Harborstone"),
            ("f2222222-2222-2222-2222-222222222222", "demo.family.emergency", "FAMILY_MEMBER", "FAMILY", "family", "EMERGENCY", null, "Harborstone"),
            ("f3333333-3333-3333-3333-333333333333", "demo.family.supporter", "FAMILY_MEMBER", "FAMILY", "family", "SUPPORTER", null, "Harborstone"),
            ("f4444444-4444-4444-4444-444444444444", "demo.family.delegate", "FAMILY_MEMBER", "FAMILY", "family", "DELEGATE", null, "Harborstone"),
            ("c1111111-1111-1111-1111-111111111111", "demo.crew.technician", "CREW_MEMBER", "VENDOR", "crew", "TECHNICIAN", "Brightwork Field Services", null),
            ("a1111111-1111-1111-1111-111111111111", "demo.leasing.verified", "PROSPECT", "PROSPECT", "leasing", "VERIFIED", null, null),
            ("a2222222-2222-2222-2222-222222222222", "demo.leasing.applicant", "PROSPECT", "PROSPECT", "leasing", "APPLICANT", null, null),
            ("a3333333-3333-3333-3333-333333333333", "demo.leasing.coapplicant", "PROSPECT", "PROSPECT", "leasing", "CO_APPLICANT", null, null),
            ("a4444444-4444-4444-4444-444444444444", "demo.leasing.supporter", "PROSPECT", "PROSPECT", "leasing", "SUPPORTER", null, null),
            ("a5555555-5555-5555-5555-555555555555", "demo.leasing.consultant", "LSG_CONSULTANT", "LEASING_STAFF", "leasing", "CONSULTANT", null, null),
            ("a6666666-6666-6666-6666-666666666666", "demo.leasing.tours", "LSG_TOUR_COORDINATOR", "LEASING_STAFF", "leasing", "TOUR_COORDINATOR", null, null),
            ("a7777777-7777-7777-7777-777777777777", "demo.leasing.manager", "LSG_MANAGER", "LEASING_STAFF", "leasing", "LEASING_MANAGER", null, null),
            ("a8888888-8888-8888-8888-888888888888", "demo.leasing.marketing", "LSG_MARKETING", "LEASING_STAFF", "leasing", "MARKETING_MANAGER", null, null),
            ("b1111111-1111-1111-1111-111111111111", "demo.living.roommate", "LVG_ROOMMATE", "HOUSEHOLD", "living", "ROOMMATE", null, null),
            ("b2222222-2222-2222-2222-222222222222", "demo.living.assistant", "LVG_ASSIST", "LIVING_STAFF", "living", "COMMUNITY_ASSISTANT", null, null),
            ("b3333333-3333-3333-3333-333333333333", "demo.living.manager", "LVG_MANAGE", "LIVING_STAFF", "living", "COMMUNITY_MANAGER", null, null),
            ("b4444444-4444-4444-4444-444444444444", "demo.living.desk", "LVG_DESK", "LIVING_STAFF", "living", "FRONT_DESK", null, null),
            ("d1111111-1111-1111-1111-111111111111", "demo.connect.director", "CONNECT_PARTNER", "CONNECT", "connect", "DIRECTOR", "Valley University Housing Office", null),
        })
        {
            Users.Add(Guid.Parse(guid), name, name, name + "@campusinsights.local", DemoHash, role);
            Users.Get(name).AccessDomainCode = domain;
            Constituents.Add(Users.Get(name).Id, product, code, Guid.NewGuid(), org, property);
        }
        Living.ResidentKey = Users.Get("demo.living.daily").Id;
        FamilySharing.ResidentKey = Users.Get("demo.living.daily").Id;
        FamilySharing.GranteeKey = Users.Get("demo.family.supporter").Id;
        FamilySupporter.SupporterKey = Users.Get("demo.family.supporter").Id;
        FamilyGuarantor.GuarantorKey = Users.Get("demo.family.guarantor").Id;
        FamilyPayer.PayerKey = Users.Get("demo.family.payer").Id;
        FamilyOwn.GuarantorKey = Users.Get("demo.family.guarantor").Id;
        FamilyOwn.PayerKey = Users.Get("demo.family.payer").Id;
        FamilyOwn.EmergencyKey = Users.Get("demo.family.emergency").Id;
        FamilyOwn.SupporterKey = Users.Get("demo.family.supporter").Id;
        FamilyOwn.DelegateKey = Users.Get("demo.family.delegate").Id;
        FamilySharing.DelegateKey = Users.Get("demo.family.delegate").Id;
        FamilyDelegate.DelegateKey = Users.Get("demo.family.delegate").Id;
        FamilyDelegate.EmergencyKey = Users.Get("demo.family.emergency").Id;
        FamilyDelegate.DeskKey = Users.Get("demo.living.desk").Id;
        FamilyDelegate.ResidentKey = Users.Get("demo.living.daily").Id;
        Touchpoints.OwnerKey = Living.ResidentKey;
        Touchpoints.OtherKey = 90_001; // another resident, who has no sign-in in the fixture: only their items matter
        Touchpoints.Reset();
        MoveIn.ResidentKey = Living.ResidentKey;
        Daily.ResidentKey = Living.ResidentKey;
        Community.ResidentKey = Living.ResidentKey;
        CommunityLife.ResidentKey = Living.ResidentKey;
        LivingRenewal.ResidentKey = Living.ResidentKey;
        MoveOut.ResidentKey = Living.ResidentKey;
        foreach (var store in new[] { Investor.Granted, Legal.Granted })
        {
            store[111L] = [InvestorFixtures.Fund];
            store[106L] = [InvestorFixtures.Fund, InvestorFixtures.Joint, InvestorFixtures.Third, InvestorFixtures.Single];
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Default", "Server=unused;Database=unused");
        builder.UseSetting("Jwt:SigningKey", SigningKey);
        builder.UseSetting("Auth:LoginAttemptsPerMinute", "1000");
        builder.UseSetting("Jobs:RunnerEnabled", "false");
        builder.UseSetting("Jobs:ExceptionRulesEnabled", "false");
        builder.UseSetting("Jobs:LiveHintsEnabled", "false"); // tests push hints themselves
        builder.UseSetting("Jobs:SlackDeliveryEnabled", "false"); // no delivery loop in tests
        builder.UseSetting("Jobs:AppEventsEnabled", "false");
        builder.UseSetting("Mycroft:Enabled", "false"); // no capture workers in tests
        builder.UseSetting("Ai:Enabled", "false"); // the offline assistant answers; no test reaches the paid model
        builder.UseSetting("RateLimit:RequestsPerMinute", "100000");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IUserStore>();
            services.RemoveAll<IRefreshTokenStore>();
            services.RemoveAll<IDataScopeStore>();
            services.AddSingleton<IDataScopeStore>(DataScope);
            services.RemoveAll<IAnalysisSetStore>();
            services.AddSingleton<IAnalysisSetStore>(AnalysisSets);
            services.RemoveAll<IAnalysisStore>();
            services.AddSingleton<IAnalysisStore>(Analyses);
            services.RemoveAll<IAuditLog>();
            services.RemoveAll<IDbConnectionFactory>();
            services.RemoveAll<IIdentityStore>();
            services.RemoveAll<IReferenceStore>();
            services.RemoveAll<IOccupancyStore>();
            services.RemoveAll<ILeasingStore>();
            services.RemoveAll<IActionStore>();
            services.RemoveAll<IResponsibilityStore>();
            services.AddSingleton<IResponsibilityStore>(new FakeResponsibilityStore());
            services.RemoveAll<IDataOpsStore>();
            services.AddSingleton<IDataOpsStore>(new FixtureDatasetStore());
            services.RemoveAll<IDevelopmentGateStore>();
            services.AddSingleton<IDevelopmentGateStore>(new FixtureProjectGateStore());
            services.RemoveAll<IFinanceStore>();
            services.AddSingleton<IFinanceStore>(Finance);
            services.RemoveAll<ICashApplicationStore>();
            services.AddSingleton<ICashApplicationStore>(CashApplications);
            services.RemoveAll<IAssetInvestmentStore>();
            services.AddSingleton<IAssetInvestmentStore>(AssetInvestments);
            services.RemoveAll<IFacilitiesStore>();
            services.RemoveAll<IMarketingStore>();
            services.AddSingleton<IFacilitiesStore>(Facilities);
            services.AddSingleton<IMarketingStore>(Marketing);
            services.RemoveAll<IRenewalStore>();
            services.AddSingleton<IRenewalStore>(Renewals);
            services.RemoveAll<IForecastStore>();
            services.AddSingleton<IForecastStore>(new FixtureForecastStore());
            services.RemoveAll<IPipelineStore>();
            services.AddSingleton<IPipelineStore>(Pipeline);
            services.RemoveAll<IEnterpriseStore>();
            services.AddSingleton<IEnterpriseStore>(Enterprise);
            services.RemoveAll<IExpenseStore>();
            services.AddSingleton<IExpenseStore>(Expenses);
            services.RemoveAll<IDevelopmentStore>();
            services.AddSingleton<IDevelopmentStore>(Development);
            services.RemoveAll<IPartnershipStore>();
            services.AddSingleton<IPartnershipStore>(Partnerships);
            services.RemoveAll<IInvestorStore>();
            services.AddSingleton<IInvestorStore>(Investor);
            services.RemoveAll<ILegalStore>();
            services.AddSingleton<ILegalStore>(Legal);
            services.RemoveAll<IAiUsageStore>();
            services.AddSingleton<IAiUsageStore, InMemoryAiUsageStore>();
            services.RemoveAll<IReviewFactsReader>();
            services.AddSingleton<IReviewFactsReader, EmptyReviewFacts>();
            services.RemoveAll<ITargetStore>();
            services.AddSingleton<ITargetStore, NoTargets>();
            services.RemoveAll<IReportCollabStore>();
            services.AddSingleton<IReportCollabStore, EmptyReportCollabStore>();
            services.RemoveAll<ILeasingPublicService>();
            services.AddSingleton<ILeasingPublicService>(LeasingPages);
            services.RemoveAll<ILeasingProspectService>();
            services.AddSingleton<ILeasingProspectService>(LeasingPages);
            services.RemoveAll<ILeasingApplicationService>();
            services.AddSingleton<ILeasingApplicationService>(LeasingPages);
            services.RemoveAll<ILeasingPartyService>();
            services.AddSingleton<ILeasingPartyService>(LeasingPages);
            services.RemoveAll<ILeasingSupportService>();
            services.AddSingleton<ILeasingSupportService>(LeasingPages);
            services.RemoveAll<IConstituentStore>();
            services.AddSingleton<IConstituentStore>(Constituents);
            services.RemoveAll<IFamilyMoneyStore>();
            services.AddSingleton<IFamilyMoneyStore>(FamilyOwn);
            services.RemoveAll<IFamilyWorkStore>();
            services.AddSingleton<IFamilyWorkStore>(FamilyOwn);
            services.RemoveAll<IFamilyMoveInStore>();
            services.AddSingleton<IFamilyMoveInStore>(FamilyOwn);
            services.RemoveAll<IFamilySharingStore>();
            services.AddSingleton<IFamilySharingStore>(FamilySharing);
            services.RemoveAll<IFamilySupporterStore>();
            services.AddSingleton<IFamilySupporterStore>(FamilySupporter);
            services.RemoveAll<IFamilyGuarantorStore>();
            services.AddSingleton<IFamilyGuarantorStore>(FamilyGuarantor);
            services.RemoveAll<IFamilyPayerStore>();
            services.AddSingleton<IFamilyPayerStore>(FamilyPayer);
            services.RemoveAll<IFamilyDelegateStore>();
            services.AddSingleton<IFamilyDelegateStore>(FamilyDelegate);
            services.RemoveAll<ILivingStore>();
            services.AddSingleton<ILivingStore>(Living);
            services.RemoveAll<ITouchpointStore>();
            services.AddSingleton<ITouchpointStore>(Touchpoints);
            services.RemoveAll<IMoveInStore>();
            services.AddSingleton<IMoveInStore>(MoveIn);
            services.RemoveAll<IAskStore>();
            services.AddSingleton<IAskStore, EmptyAskStore>();
            services.RemoveAll<IDailyStore>();
            services.AddSingleton<IDailyStore>(Daily);
            services.RemoveAll<ICommunityStore>();
            services.AddSingleton<ICommunityStore>(Community);
            services.RemoveAll<IHouseholdStore>();
            services.AddSingleton<IHouseholdStore>(Household);
            services.RemoveAll<IDeskStore>();
            services.AddSingleton<IDeskStore>(Desk);
            services.RemoveAll<IAssistantStore>();
            services.AddSingleton<IAssistantStore>(Assistant);
            services.RemoveAll<ILivingManagerStore>();
            services.AddSingleton<ILivingManagerStore>(Manager);
            services.RemoveAll<ICommunityLifeStore>();
            services.AddSingleton<ICommunityLifeStore>(CommunityLife);
            services.RemoveAll<ILivingRenewalStore>();
            services.AddSingleton<ILivingRenewalStore>(LivingRenewal);
            services.RemoveAll<IMoveOutStore>();
            services.AddSingleton<IMoveOutStore>(MoveOut);
            services.RemoveAll<ICrewPerformanceStore>();
            services.AddSingleton<ICrewPerformanceStore, EmptyCrewPerformanceStore>();
            services.RemoveAll<ICrewReviewStore>();
            services.AddSingleton<ICrewReviewStore, EmptyCrewReviewStore>();
            services.RemoveAll<IInsightStore>();
            services.AddSingleton<IInsightStore, EmptyInsightStore>();
            services.RemoveAll<IAccessStore>();
            services.AddSingleton(EmptyStore.Of<IAccessStore>());
            services.RemoveAll<IGovernanceStore>();
            services.AddSingleton(EmptyStore.Of<IGovernanceStore>());
            services.RemoveAll<IMeetingStore>();
            services.AddSingleton(EmptyStore.Of<IMeetingStore>());
            services.RemoveAll<ITeamworkStore>();
            services.AddSingleton(EmptyStore.Of<ITeamworkStore>());
            services.RemoveAll<IFollowThroughStore>();
            services.AddSingleton(EmptyStore.Of<IFollowThroughStore>());
            services.RemoveAll<CampusInsights.Api.Services.Slack.ISlackHealthReader>();
            services.AddSingleton<CampusInsights.Api.Services.Slack.ISlackHealthReader, EmptySlack>();
            services.RemoveAll<CampusInsights.Api.Services.Slack.ISlackShareListReader>();
            services.AddSingleton<CampusInsights.Api.Services.Slack.ISlackShareListReader, EmptySlack>();
            services.RemoveAll<IInboxStore>();
            services.AddSingleton(EmptyStore.Of<IInboxStore>());
            services.RemoveAll<ICollaborationStore>();
            services.AddSingleton(EmptyStore.Of<ICollaborationStore>());
            services.RemoveAll<IReviewStore>();
            services.AddSingleton(EmptyStore.Of<IReviewStore>());
            services.RemoveAll<ICaseStore>();
            services.AddSingleton(EmptyStore.Of<ICaseStore>());
            services.RemoveAll<IBlockerStore>();
            services.AddSingleton(EmptyStore.Of<IBlockerStore>());
            services.RemoveAll<ICycleStore>();
            services.AddSingleton(EmptyStore.Of<ICycleStore>());
            services.RemoveAll<IRollOutStore>();
            services.AddSingleton(EmptyStore.Of<IRollOutStore>());
            services.RemoveAll<IOutcomeStore>();
            services.AddSingleton(EmptyStore.Of<IOutcomeStore>());
            services.RemoveAll<ICommentaryStore>();
            services.AddSingleton(EmptyStore.Of<ICommentaryStore>());
            services.RemoveAll<IDecisionAskStore>();
            services.AddSingleton(EmptyStore.Of<IDecisionAskStore>());
            services.RemoveAll<IAnnouncementStore>();
            services.AddSingleton(EmptyStore.Of<IAnnouncementStore>());
            services.RemoveAll<IIncidentStore>();
            services.AddSingleton(EmptyStore.Of<IIncidentStore>());
            services.RemoveAll<IResidentNoticeStore>();
            services.AddSingleton(EmptyStore.Of<IResidentNoticeStore>());
            services.RemoveAll<IDayStore>();
            services.AddSingleton(EmptyStore.Of<IDayStore>());
            services.RemoveAll<IFieldCheckStore>();
            services.AddSingleton(EmptyStore.Of<IFieldCheckStore>());
            services.RemoveAll<IPlaceStore>();
            services.AddSingleton(EmptyStore.Of<IPlaceStore>());
            services.RemoveAll<IThreadStore>();
            services.AddSingleton(EmptyStore.Of<IThreadStore>());
            services.RemoveAll<IEarlyWarningStore>();
            services.AddSingleton(EmptyStore.Of<IEarlyWarningStore>());
            services.RemoveAll<IPublicationStore>();
            services.AddSingleton(EmptyStore.Of<IPublicationStore>());
            services.RemoveAll<IHandoverStore>();
            services.AddSingleton(EmptyStore.Of<IHandoverStore>());
            services.RemoveAll<IKnowledgeStore>();
            services.AddSingleton(EmptyStore.Of<IKnowledgeStore>());
            services.RemoveAll<IAutomationStore>();
            services.AddSingleton<IAutomationStore, EmptyAutomationStore>();
            services.RemoveAll<IPredictionStore>();
            services.AddSingleton<IPredictionStore, EmptyPredictionStore>();
            services.RemoveAll<ISeasonStore>();
            services.AddSingleton<ISeasonStore, EmptySeasonStore>();
            services.RemoveAll<IResidentCommsStore>();
            services.AddSingleton<IResidentCommsStore>(ResidentComms);
            services.RemoveAll<IMycroftAdminStore>();
            services.AddSingleton<IMycroftAdminStore>(MycroftAdmin);
            services.RemoveAll<IRuntimeSettingStore>();
            services.AddSingleton<IRuntimeSettingStore>(RuntimeSettingsStore);
            services.RemoveAll<IMycroftConsoleStore>();
            services.AddSingleton<IMycroftConsoleStore>(MycroftConsole);
            services.RemoveAll<ISimulatorStore>();
            services.AddSingleton<ISimulatorStore>(Simulator);
            services.RemoveAll<IMycroftActivityStore>();
            services.AddSingleton<IMycroftActivityStore, FakeActivityStore>();
            services.RemoveAll<IMycroftFindingReader>();
            services.AddSingleton<IMycroftFindingReader>(MycroftFindings);
            services.RemoveAll<IMycroftChangeStore>();
            services.AddSingleton<IMycroftChangeStore>(MycroftChanges);
            services.RemoveAll<ICommChangeStore>();
            services.AddSingleton<ICommChangeStore>(CommChanges);
            services.RemoveAll<IMycroftHostStore>();
            services.AddSingleton<IMycroftHostStore, FakeHostStore>();
            services.RemoveAll<IChangeCaptureProvider>();
            services.AddSingleton<IChangeCaptureProvider>(new FakeCaptureProvider("mycroft_FactWorkOrder", ["PublicId"]));
            services.RemoveAll<SimulatedCaptureProvider>();
            services.RemoveAll<ISimulatedCaptureControl>();
            services.AddSingleton<ISimulatedCaptureControl>(MycroftControl);
            services.RemoveAll<ISavedViewStore>();
            services.RemoveAll<IReportStore>();
            services.AddSingleton<ISavedViewStore>(SavedViews);
            services.AddSingleton<IReportStore>(Reports);
            services.AddSingleton<IActionStore>(Actions);
            services.AddSingleton<IIdentityStore>(Identity);
            services.AddSingleton<IReferenceStore>(Reference);
            services.AddSingleton<IOccupancyStore>(Analytics);
            services.AddSingleton<ILeasingStore>(Analytics);
            services.AddSingleton<IUserStore>(Users);
            services.AddSingleton<IRefreshTokenStore>(RefreshTokens);
            services.AddSingleton<IAuditLog, NoAudit>();
            services.AddSingleton<IDbConnectionFactory, UnavailableDatabase>();
        });
    }
}

public sealed class NoTargets : ITargetStore
{
    public Task<IReadOnlyList<ApprovedTargetRow>> ApprovedAsync(long userKey, DateTime now, string academicYearCode, CancellationToken ct) => Task.FromResult<IReadOnlyList<ApprovedTargetRow>>([]);
}

public sealed class NoAudit : IAuditLog
{
    public Task WriteAsync(string actorSubject, string eventType, string resourceType, Guid? resourcePublicId, string outcome, object? metadata, CancellationToken ct) => Task.CompletedTask;
}

public sealed class UnavailableDatabase : IDbConnectionFactory
{
    public Task<DbConnection> OpenAsync(CancellationToken ct = default) => throw new InvalidOperationException("no database in tests; secret detail that must not leak");
}

public sealed class InMemoryUserStore : IUserStore
{
    private readonly List<UserRecord> _users = [];
    private readonly Dictionary<long, string[]> _roles = [];
    private long _next = 100;

    public void Add(Guid publicId, string subject, string name, string email, string hash, params string[] roles)
    {
        var id = _next++;
        _users.Add(new UserRecord { Id = id, PublicId = publicId, ExternalSubject = subject, DisplayName = name, EmailAddress = email, UserStatusCode = "ACTIVE", PasswordHash = hash });
        _roles[id] = roles;
    }

    public UserRecord Get(string subject) => _users.Single(u => u.ExternalSubject == subject);

    public Task<UserRecord?> FindByIdentifierAsync(string identifier, CancellationToken ct)
        => Task.FromResult(_users.SingleOrDefault(u => u.EmailAddress == identifier || u.ExternalSubject == identifier));
    public Task<UserRecord?> FindByPublicIdAsync(Guid publicId, CancellationToken ct) => Task.FromResult(_users.SingleOrDefault(u => u.PublicId == publicId));
    public Task<UserRecord?> FindByIdAsync(long id, CancellationToken ct) => Task.FromResult(_users.SingleOrDefault(u => u.Id == id));
    public Task<string[]> RolesAsync(long userId, DateTime now, CancellationToken ct) => Task.FromResult(_roles.GetValueOrDefault(userId) ?? []);

    public Task RecordLoginFailureAsync(long userId, int maxFailures, DateTime lockedUntilUtc, CancellationToken ct)
    {
        var u = _users.Single(x => x.Id == userId);
        if (u.FailedLoginCount + 1 >= maxFailures) { u.LockedUntilUtc = lockedUntilUtc; u.FailedLoginCount = 0; }
        else u.FailedLoginCount++;
        return Task.CompletedTask;
    }

    public Task RecordLoginSuccessAsync(long userId, DateTime now, CancellationToken ct)
    {
        var u = _users.Single(x => x.Id == userId);
        u.FailedLoginCount = 0;
        u.LockedUntilUtc = null;
        u.LastLoginAtUtc = now;
        return Task.CompletedTask;
    }
}

public sealed class InMemoryRefreshTokenStore : IRefreshTokenStore
{
    private readonly List<(RefreshTokenRecord Record, string Hash)> _rows = [];
    private long _next = 1;
    private readonly object _gate = new();

    public Task AddAsync(long userId, Guid familyId, byte[] tokenHash, DateTime now, DateTime expiresAtUtc, string? deviceLabel, CancellationToken ct)
    {
        lock (_gate) _rows.Add((new RefreshTokenRecord { Id = _next++, UserId = userId, FamilyPublicId = familyId, ExpiresAtUtc = expiresAtUtc }, Convert.ToHexString(tokenHash)));
        return Task.CompletedTask;
    }

    public Task<RefreshTokenRecord?> FindByHashAsync(byte[] tokenHash, CancellationToken ct)
    {
        lock (_gate) return Task.FromResult(_rows.Where(r => r.Hash == Convert.ToHexString(tokenHash)).Select(r => r.Record).SingleOrDefault());
    }

    public Task<bool> TryMarkUsedAsync(long id, DateTime now, CancellationToken ct)
    {
        lock (_gate)
        {
            var r = _rows.Single(x => x.Record.Id == id).Record;
            if (r.UsedAtUtc is not null || r.RevokedAtUtc is not null) return Task.FromResult(false);
            r.UsedAtUtc = now;
            return Task.FromResult(true);
        }
    }

    public Task RevokeFamilyAsync(long userId, Guid familyId, DateTime now, CancellationToken ct)
    {
        lock (_gate) foreach (var r in _rows.Select(x => x.Record).Where(x => x.UserId == userId && x.FamilyPublicId == familyId && x.RevokedAtUtc is null)) r.RevokedAtUtc = now;
        return Task.CompletedTask;
    }
}
