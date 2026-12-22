using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>No review records at all, so the tools that read them answer without a database.</summary>
public sealed class EmptyReviewFacts : IReviewFactsReader
{
    public Task<IReadOnlyList<ReviewPropertyRow>> PropertiesAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult<IReadOnlyList<ReviewPropertyRow>>([]);
    public Task<IReadOnlyList<ReviewRecordRow>> RecordsAsync(ReviewScope scope, string reviewCode, CancellationToken ct) => Task.FromResult<IReadOnlyList<ReviewRecordRow>>([]);
    public Task<LeadDeskFacts> LeadsAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new LeadDeskFacts([], [], [], [], []));
    public Task<RenewalDeskFacts> RenewalsAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new RenewalDeskFacts([]));
    public Task<AssuranceFacts> AssuranceAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new AssuranceFacts([], []));
    public Task<ScreeningFacts> ScreeningAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new ScreeningFacts([]));
    public Task<ChangeFacts> ChangesAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new ChangeFacts([]));
    public Task<AssignmentFacts> AssignmentsAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new AssignmentFacts([], [], [], []));
    public Task<DepositFacts> DepositsAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new DepositFacts([], [], []));
    public Task<PaymentFacts> PaymentsAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new PaymentFacts([], [], [], [], []));
    public Task<AddOnFacts> AddOnsAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new AddOnFacts([], [], []));
    public Task<ShortStayFacts> ShortStaysAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new ShortStayFacts([]));
    public Task<TaxFacts> TaxAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new TaxFacts([]));
    public Task<CashFacts> CashAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new CashFacts([], [], [], []));
    public Task<DealFacts> DealsAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new DealFacts([], [], [], []));
    public Task<AgreementFacts> AgreementsAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new AgreementFacts([], [], [], [], []));
    public Task<EmergencyFacts> EmergenciesAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new EmergencyFacts([], [], [], [], []));
    public Task<EnergyFacts> EnergyAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new EnergyFacts([], [], [], []));
    public Task<LicenceFacts> LicencesAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new LicenceFacts([], [], []));
    public Task<UnitConditionFacts> ConditionAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new UnitConditionFacts([], []));
    public Task<FeeFacts> FeeAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new FeeFacts([], [], []));
    public Task<RequestFacts> RequestAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new RequestFacts([]));
    public Task<ProgrammeFacts> ProgrammeAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new ProgrammeFacts([], []));
    public Task<ReputationFacts> ReputationAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new ReputationFacts([], []));
    public Task<ConductFacts> ConductAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new ConductFacts([]));
    public Task<AccommodationFacts> AccommodationAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new AccommodationFacts([]));
    public Task<NetworkFacts> NetworkAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new NetworkFacts([], [], [], []));
    public Task<AccessFacts> AccessAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new AccessFacts([], [], [], []));
    public Task<SharedServiceFacts> SharedServiceAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new SharedServiceFacts([], [], [], []));
    public Task<ControlFacts> ControlAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new ControlFacts([], [], []));
    public Task<SupplyChainFacts> SupplyChainAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new SupplyChainFacts([], [], [], [], [], [], []));
    public Task<IReadOnlyList<UnfilledBedsRow>> UnfilledBedsAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult<IReadOnlyList<UnfilledBedsRow>>([]);
    public Task<IReadOnlyList<BenchmarkRow>> BenchmarkAsync(ReviewScope scope, string measureCode, CancellationToken ct) => Task.FromResult<IReadOnlyList<BenchmarkRow>>([]);
    public Task<CampusSignalFacts> CampusSignalAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new CampusSignalFacts([], [], [], [], [], [], [], [], []));
    public Task<OpeningFacts> OpeningsAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new OpeningFacts([], [], []));
    public Task<MoveDayFacts> MoveDaysAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new MoveDayFacts([], []));
    public Task<ContractFacts> ContractsAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new ContractFacts([], [], [], [], [], []));
    public Task<UtilityFacts> UtilitiesAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new UtilityFacts([], [], [], []));
    public Task<MarketFacts> MarketAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new MarketFacts([], [], []));
    public Task<ExperienceFacts> ExperienceAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new ExperienceFacts([], [], [], [], [], []));
    public Task<CapitalFacts> CapitalAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new CapitalFacts([], [], []));
    public Task<CloseFacts> CloseAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new CloseFacts([], [], [], []));
    public Task<PeopleFacts> PeopleAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new PeopleFacts([], [], []));
    public Task<RiskFacts> RiskAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new RiskFacts([], [], [], [], []));
}
