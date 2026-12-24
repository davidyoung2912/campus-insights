import { http } from '../auth/instance'
import type { MycroftConfiguration, MycroftDeliveryData, MycroftReplayResult, MycroftAdminFindingDetail, MycroftRuleDetail, WinstonBriefingAdmin, WinstonEvaluationData, DemoResetStatusData, MycroftResetResult, MycroftActivityList, MycroftActivitySummary, MycroftAdminFinding, LiveChangeFeed, MycroftChangeFeed, MycroftFindingDetail, MycroftFindingSummary, MycroftChartMarkers, Recommendation, MycroftRebaselineResult, MycroftRuleSummary, SimulatorOverview, SimulatorRunData, SimulatorRunRequest, WinstonAdminOverview } from './types'
import type {
  DutyWho, ExceptionOwnership, ResponsibilityOverview, ResponsibilitySetRequest, ActionAssignee, ActionCounts, ActionComment, ActionOutcome, ActionCreateRequest, ActionItem, ActionUpdateRequest, DashboardData, Envelope, ExceptionCreateRequest, ExceptionDetail, ExceptionPlan, ExceptionSummary, ExceptionUpdateRequest,
  CollectionsForecastData, DevelopmentComparisonData, ProjectGatesData, PartnershipsData, PartnerPackData, PartnerIssueData, CommitmentsData, PartnerOutcomesData, RecipientData, DeliveryData, MeetingPackData, MeetingPackRequest, AnnotationData, AnnotationCreateRequest, MetricDefinition, SearchData, PropertyStructureData, LifecycleChangeRequest, TargetProposalRequest, AccessDomainData, AccessReviewData, DelegationCreateRequest, DelegationData, PersonData,
  UserPreferences, KpiDetailData, InventoryMixData, InventoryRegionData, AiAnswerData, AiCatalogueData, WinstonPagesData, WinstonBriefingData, WinstonStarterData, WinstonProposalRequest, ProposalPreviewData, ProposalOutcomeRequest, WinstonUseData, ChartLoopData, AssumptionListData, CertificationCalendarData, DataGovernanceData, DatasetGovernanceUpdateRequest, GlossaryData, LineageData, MappingCreateRequest, MappingListData, ScorecardData, ServiceNoticeCreateRequest, ServiceNoticeData, SourceContract, ExceptionRuleData, ExceptionRuleRunData, ExceptionRuleUpdateRequest, DataHealthData, DataOpsChangeData, DataOpsScenario, MycroftEvent, MycroftOverview, MycroftQuarantineItem, MycroftSource, DataQualityResultData, MetricCertificationData, PipelineRunData, CreateForecastVersionRequest, ExportJob, FilterContextData, ForecastAnalysisData, ForecastVersionData, ForecastVersionDetailData, OccupancyForecastData, PaceForecastData, ForecastAccuracyData, ScenarioData, ScenarioRequest, ScenarioSummary, WidgetLibraryData, ServerToolList, ToolRunRequest, ToolResultData, RenewalSummaryData, RenewalIntentionsData, RentRealizationData, Notification, Page, ReportDefinition, ReportSchedule, SavedView, UserContext, WorkspaceData,
} from './types'

/** Typed reads of the identity and reference endpoints. Each returns the whole envelope, so screens can show the response's own freshness. */
export const getMe = (signal?: AbortSignal) => http.get<Envelope<UserContext>>('/me', { signal })

export const getWorkspace = (personaCode: string | null, signal?: AbortSignal) =>
  http.get<Envelope<WorkspaceData>>('/workspace', { query: { personaCode: personaCode ?? undefined }, signal })

/** `PUT` replaces the person's whole set, so a writer reads first and sends the others back unchanged. */
export const getPreferences = (signal?: AbortSignal) => http.get<Envelope<UserPreferences>>('/me/preferences', { signal })
export const savePreferences = (body: UserPreferences) => http.put<Envelope<UserPreferences>>('/me/preferences', body)

export const getFilterContext = (signal?: AbortSignal) => http.get<Envelope<FilterContextData>>('/filters/context', { signal })

/** A composite dashboard page (`leasing`, `regional`, `property`, `executive`, `operations` or `finance`): one call per page. The server ignores filters it does not use. */
export type DashboardPage = 'resident-comms' | 'leasing' | 'regional' | 'property' | 'executive' | 'operations' | 'finance' | 'facilities' | 'marketing' | 'procurement' | 'asset' | 'development' | 'partnerships' | 'investor' | 'legal' | 'platform' | 'pricing' | 'collections' | 'turns' | 'contracts' | 'utilities' | 'market' | 'experience' | 'capital' | 'close' | 'people' | 'risk'
export const getDashboard = (page: DashboardPage, filters: Record<string, string>, signal?: AbortSignal) =>
  http.get<Envelope<DashboardData>>(`/dashboards/${page}`, { query: filters, signal })

/** Renewals and rent realization (Phase 12.5): two analytics reads shown as cards on the leasing and regional views. */
export const getRenewalSummary = (filters: Record<string, string>, signal?: AbortSignal) => http.get<Envelope<RenewalSummaryData>>('/analytics/renewals/summary', { query: filters, signal })
/** What Campus Living residents have said about renewing, as counts for the scope (CL11). */
export const getRenewalIntentions = (filters: Record<string, string>, signal?: AbortSignal) => http.get<Envelope<RenewalIntentionsData>>('/analytics/renewals/intentions', { query: filters, signal })
/** One property's beds by building and floor plan (the drill below the property). */
export const getKpiDetail = (metricCode: string, filters: Record<string, string>, signal?: AbortSignal) => http.get<Envelope<KpiDetailData>>(`/kpis/${encodeURIComponent(metricCode)}`, { query: filters, signal })
export const getInventoryMix = (filters: Record<string, string>, signal?: AbortSignal) => http.get<Envelope<InventoryMixData>>('/analytics/occupancy/inventory-mix', { query: filters, signal })
export const getInventoryRegions = (filters: Record<string, string>, signal?: AbortSignal) => http.get<Envelope<InventoryRegionData>>('/analytics/occupancy/inventory-regions', { query: filters, signal })
export const getRentRealization = (filters: Record<string, string>, signal?: AbortSignal) => http.get<Envelope<RentRealizationData>>('/analytics/leasing/rent-realization', { query: filters, signal })

/** Forecast quality (FIN-014, FIN-016..018): shown as cards beneath the finance dashboard. */
export const getForecastQuality = (filters: Record<string, string>, signal?: AbortSignal) => http.get<Envelope<ForecastAnalysisData>>('/analytics/finance/forecast-quality', { query: filters, signal })

/** Baseline forecasts and forecast versions (Phase 13). A baseline is computed live and labelled BASELINE; a version is a stored, reviewed and published snapshot of one. */
export const getLeasingPaceForecast = (filters: Record<string, string>, signal?: AbortSignal) => http.get<Envelope<PaceForecastData>>('/forecasts/baselines/leasing-pace', { query: filters, signal })
export const getOccupancyForecast = (filters: Record<string, string>, signal?: AbortSignal) => http.get<Envelope<OccupancyForecastData>>('/forecasts/baselines/occupancy', { query: filters, signal })
export const listForecastVersions = (signal?: AbortSignal) => http.get<Envelope<{ items: ForecastVersionData[] }>>('/forecasts/versions', { signal })
export const getForecastVersion = (id: string, signal?: AbortSignal) => http.get<Envelope<ForecastVersionDetailData>>(`/forecasts/versions/${id}`, { signal })
export const createForecastVersion = (body: CreateForecastVersionRequest) => http.post<Envelope<ForecastVersionData>>('/forecasts/versions', body)
export const reviewForecastVersion = (id: string) => http.post<Envelope<ForecastVersionData>>(`/forecasts/versions/${id}/review`)
export const publishForecastVersion = (id: string) => http.post<Envelope<ForecastVersionData>>(`/forecasts/versions/${id}/publish`)
export const discardForecastVersion = (id: string) => http.post<Envelope<ForecastVersionData>>(`/forecasts/versions/${id}/discard`)

/** Scenario workbench (hypothetical) and the accuracy report. A saved scenario keeps its inputs; opening it works the figures out again. */
export const evaluateScenario = (body: ScenarioRequest) => http.post<Envelope<ScenarioData>>('/forecasts/scenarios/evaluate', body)
export const createScenario = (body: ScenarioRequest) => http.post<Envelope<ScenarioData>>('/forecasts/scenarios', body)
export const listScenarios = (signal?: AbortSignal) => http.get<Envelope<{ items: ScenarioSummary[] }>>('/forecasts/scenarios', { signal })
export const getScenario = (id: string, signal?: AbortSignal) => http.get<Envelope<ScenarioData>>(`/forecasts/scenarios/${id}`, { signal })
export const deleteScenario = (id: string) => http.delete<void>(`/forecasts/scenarios/${id}`)
export const getForecastAccuracy = (signal?: AbortSignal) => http.get<Envelope<ForecastAccuracyData>>('/forecasts/accuracy', { signal })

/** The tool drawer's calculating tools: the list holds only what the person may use, and a run changes nothing. */
export const listTools = (signal?: AbortSignal) => http.get<Envelope<ServerToolList>>('/tools', { signal })
export const runTool = (code: string, body: ToolRunRequest, signal?: AbortSignal) => http.post<Envelope<ToolResultData>>(`/tools/${encodeURIComponent(code)}/run`, body, { signal })

/** Actions and exceptions (Phase 7a API). Ids are public GUIDs; a record outside the user's scope is a 404. */
export const listActions = (q: { propertyId?: string; status?: string; assignedToMe?: boolean; pageSize?: number }, signal?: AbortSignal) =>
  http.get<Envelope<Page<ActionItem>>>('/actions', { query: q, signal })
export const getActionSummary = (q: { regionId?: string; propertyId?: string }, signal?: AbortSignal) => http.get<Envelope<ActionCounts>>('/actions/summary', { query: q, signal })
export const getAction = (id: string, signal?: AbortSignal) => http.get<Envelope<ActionItem>>(`/actions/${id}`, { signal })
/** `idempotencyKey` makes a retry of the same submit safe: the server returns the first result instead of a second record. */
export const createAction = (body: ActionCreateRequest, idempotencyKey?: string) =>
  http.post<Envelope<ActionItem>>('/actions', body, idempotencyKey ? { headers: { 'idempotency-key': idempotencyKey } } : undefined)
export const listActionAssignees = (propertyId: string, signal?: AbortSignal) => http.get<Envelope<ActionAssignee[]>>('/actions/assignees', { query: { propertyId }, signal })
export const listActionComments = (id: string, signal?: AbortSignal) => http.get<Envelope<ActionComment[]>>(`/actions/${id}/comments`, { signal })
export const updateAction = (id: string, body: ActionUpdateRequest) => http.patch<Envelope<ActionItem>>(`/actions/${id}`, body)
export const addActionComment = (id: string, commentText: string) => http.post<Envelope<ActionComment>>(`/actions/${id}/comments`, { commentText })
/** The outcome watch on an action (Phase 27 C6): baseline, observation date and, once the date has passed, the verdict. `outcome` is empty when the action is not watched. */
export const getActionOutcome = (id: string, signal?: AbortSignal) => http.get<Envelope<{ outcome?: ActionOutcome | null }>>(`/actions/${id}/outcome`, { signal })
export const watchActionOutcome = (id: string, body: { metricCode: string; playbookCode?: string }) => http.post<Envelope<{ outcome?: ActionOutcome | null }>>(`/actions/${id}/outcome`, body)
export const giveActionOutcomeFeedback = (id: string, reasonCode: string) => http.post<Envelope<{ outcome?: ActionOutcome | null }>>(`/actions/${id}/outcome/feedback`, { reasonCode })

export const listExceptions = (q: { propertyId?: string; status?: string; pageSize?: number }, signal?: AbortSignal) =>
  http.get<Envelope<Page<ExceptionSummary>>>('/exceptions', { query: q, signal })
export const getException = (id: string, signal?: AbortSignal) => http.get<Envelope<ExceptionDetail>>(`/exceptions/${id}`, { signal })
export const getExceptionPlan = (id: string, signal?: AbortSignal) => http.get<Envelope<ExceptionPlan>>(`/exceptions/${id}/plan`, { signal })
export const createException = (body: ExceptionCreateRequest, idempotencyKey?: string) =>
  http.post<Envelope<ExceptionDetail>>('/exceptions', body, idempotencyKey ? { headers: { 'idempotency-key': idempotencyKey } } : undefined)
export const updateException = (id: string, body: ExceptionUpdateRequest) => http.patch<Envelope<ExceptionDetail>>(`/exceptions/${id}`, body)

export const listNotifications = (q: { unreadOnly?: boolean; pageSize?: number }, signal?: AbortSignal) =>
  http.get<Envelope<Page<Notification>>>('/notifications', { query: q, signal })
export const markNotificationRead = (id: string) => http.post<Envelope<Notification>>(`/notifications/${id}/read`)

/** One dashboard table as a file (CSV, XLSX or PDF), built by the server under the caller's permissions and scope. */
export type ExportFormat = 'CSV' | 'XLSX' | 'PDF'
export const downloadTable = (dashboard: string, widget: string, filters: Record<string, string>, format: ExportFormat = 'CSV', signal?: AbortSignal, view?: string) =>
  http.getBlob('/exports/table', { query: { dashboard, widget, format, ...filters, ...(view ? { view } : {}) }, signal })

/** Saved views hold filters only. A shared view belongs to its owner (`isOwner`); others may read it. */
export const listSavedViews = (moduleCode?: string, signal?: AbortSignal) => http.get<Envelope<Page<SavedView>>>('/saved-views', { query: { moduleCode }, signal })
export const createSavedView = (body: { viewName: string; moduleCode: string; filter: Record<string, string>; isShared?: boolean }) => http.post<Envelope<SavedView>>('/saved-views', body)
export const deleteSavedView = (id: string) => http.delete<void>(`/saved-views/${id}`)

/** Reports, approval, schedules and export jobs (Phase 11 and 12). Every id is a public GUID; a report that is not yours is a 404. */
export const listReports = (signal?: AbortSignal) => http.get<Envelope<Page<ReportDefinition>>>('/reports', { query: { pageSize: 100 }, signal })
export const createReport = (body: { reportName: string; moduleCode: string; audienceCode?: string; definition: Record<string, unknown> }) => http.post<Envelope<ReportDefinition>>('/reports', body)
/** Rename a report. The server refuses it (409) for a PARTNER or INVESTOR report that is waiting for approval or approved. */
export const renameReport = (id: string, reportName: string) => http.patch<Envelope<ReportDefinition>>(`/reports/${id}`, { reportName })
export const submitReport = (id: string) => http.post<Envelope<ReportDefinition>>(`/reports/${id}/submit`)
export const listApprovals = (signal?: AbortSignal) => http.get<Envelope<Page<ReportDefinition>>>('/reports/approvals', { query: { pageSize: 100 }, signal })
export const approveReport = (id: string) => http.post<Envelope<ReportDefinition>>(`/reports/${id}/approve`, {})
export const rejectReport = (id: string, reason: string) => http.post<Envelope<ReportDefinition>>(`/reports/${id}/reject`, { reason })
export const createReportExport = (id: string, format: ExportFormat) => http.post<Envelope<ExportJob>>(`/reports/${id}/exports`, { format })
export const listJobs = (signal?: AbortSignal) => http.get<Envelope<Page<ExportJob>>>('/jobs', { query: { pageSize: 20 }, signal })
export const downloadJob = (id: string) => http.getBlob(`/jobs/${id}/download`)
export const getSchedule = (id: string, signal?: AbortSignal) => http.get<Envelope<ReportSchedule>>(`/reports/${id}/schedule`, { signal })
export const updateReportDefinition = (id: string, definition: Record<string, unknown>) => http.patch<Envelope<ReportDefinition>>(`/reports/${id}`, { definition })
export const saveSchedule = (id: string, body: { frequencyCode: string; timeZoneCode: string; isEnabled: boolean; format?: ExportFormat }) =>
  http.put<Envelope<ReportSchedule>>(`/reports/${id}/schedule`, { ...body, deliveryModeCode: 'IN_APP' })

/** The governed assistant (Phase 14). One question, one answer: nothing is kept on the server but a usage count. */
export const askAssistant = (body: { question: string; conversationId?: string; context?: { propertyId?: string; regionId?: string; page?: { pageCode: string; sectionId?: string; findingId?: string }; chart?: { widgetKey?: string; metricCode?: string; periodFrom?: string; periodTo?: string; labels?: string[] }; view?: { termType?: string; comparison?: string; trendMonths?: number }; trail?: { pageCode: string; sectionId?: string }[]; table?: { widgetKey: string; sorts?: { key: string; label: string; dir: 'asc' | 'desc' }[]; filters?: { key: string; label: string; kind: 'VALUES' | 'RANGE' | 'DATES'; values?: string[]; min?: number; max?: number; from?: string; to?: string }[]; shown?: number; of?: number } } }) => http.post<Envelope<AiAnswerData>>('/ai/ask', body)
export const getWinstonPages = (personaCode: string | null, signal?: AbortSignal) => http.get<Envelope<WinstonPagesData>>('/winston/pages', { query: { personaCode: personaCode ?? undefined }, signal })
export const getWinstonBriefing = (personaCode: string | undefined, signal?: AbortSignal) =>
  http.get<Envelope<WinstonBriefingData>>(`/winston/briefing${personaCode ? `?personaCode=${encodeURIComponent(personaCode)}` : ''}`, { signal })
export const getWinstonStarters = (pageCode: string, propertyId: string | undefined, personaCode: string | null, signal?: AbortSignal) =>
  http.get<Envelope<{ pageCode: string; starters: WinstonStarterData[] }>>('/winston/starters', { query: { pageCode, propertyId, personaCode: personaCode ?? undefined }, signal })
export const previewWinstonProposal = (body: WinstonProposalRequest) => http.post<Envelope<ProposalPreviewData>>('/winston/proposals/preview', body)
export const countWinstonProposal = (body: ProposalOutcomeRequest) => http.post<void>('/winston/proposals/outcome', body)
export const getChartLoop = (signal?: AbortSignal) => http.get<Envelope<ChartLoopData>>('/ops/chart-loop', { signal })
export const getWinstonUse = (signal?: AbortSignal) => http.get<Envelope<WinstonUseData>>('/ops/winston-use', { signal })
export const getAiCatalogue = (signal?: AbortSignal) => http.get<Envelope<AiCatalogueData>>('/ai/catalogue', { signal })

/** Data operations (Phase 15a, ADMIN.DATA): health, run history, quality results, metric certification, and the SCN-010 demonstration. */
export const getDataHealth = (signal?: AbortSignal) => http.get<Envelope<DataHealthData>>('/ops/data-health', { signal })
export const listPipelineRuns = (signal?: AbortSignal) => http.get<Envelope<{ items: PipelineRunData[] }>>('/ops/pipeline-runs', { signal })
export const listDataQualityResults = (signal?: AbortSignal) => http.get<Envelope<{ items: DataQualityResultData[] }>>('/ops/data-quality-results', { signal })
export const getMetricCertification = (metricCode: string, signal?: AbortSignal) => http.get<Envelope<MetricCertificationData>>(`/ops/metric-definitions/${encodeURIComponent(metricCode)}/certification`, { signal })
export const simulateDatasetFailure = (datasetCode: string, scenario: DataOpsScenario) => http.post<Envelope<DataOpsChangeData>>(`/ops/dataset-refreshes/${encodeURIComponent(datasetCode)}/simulate-failure`, { scenario })
export const listExceptionRules = (signal?: AbortSignal) => http.get<Envelope<{ items: ExceptionRuleData[] }>>('/ops/exception-rules', { signal })
export const updateExceptionRule = (ruleCode: string, body: ExceptionRuleUpdateRequest) => http.patch<Envelope<ExceptionRuleData>>(`/ops/exception-rules/${encodeURIComponent(ruleCode)}`, body)
export const runExceptionRules = (asOfDate?: string) => http.post<Envelope<ExceptionRuleRunData>>('/ops/exception-rules/run', asOfDate ? { asOfDate } : {})
/** Mycroft administration (M2, ADMIN.DATA; pausing the simulated capture also needs MYCROFT.ADMIN). */
export const getMycroftOverview = (signal?: AbortSignal) => http.get<Envelope<MycroftOverview>>('/admin/mycroft/overview', { signal })
export const listMycroftSources = (signal?: AbortSignal) => http.get<Envelope<{ items: MycroftSource[] }>>('/admin/mycroft/sources', { signal })
export const listMycroftEvents = (query: { sourceCode?: string; categoryCode?: string; limit?: number }, signal?: AbortSignal) =>
  http.get<Envelope<{ items: MycroftEvent[]; limit: number }>>('/admin/mycroft/events', { query, signal })
/** Mycroft findings and the rule registry (M3, ADMIN.DATA): every finding whatever its scope, and the monitors. */
export const listMycroftAdminFindings = (query: { scope?: string; severity?: string; ruleCode?: string; limit?: number }, signal?: AbortSignal) =>
  http.get<Envelope<{ items: MycroftAdminFinding[]; limit: number }>>('/admin/mycroft/findings', { query, signal })
/** What a person does with the findings addressed to them (M3, M5; MYCROFT.READ): read, acknowledge, comment, hand on, and the change cursor. */
export const listMyFindings = (query: { scope?: string; severity?: string; limit?: number }, signal?: AbortSignal) =>
  http.get<Envelope<{ items: MycroftFindingSummary[]; limit: number }>>('/mycroft/findings', { query, signal })
/** Recommended next steps for a measure (Phase 27 C5, LEASING.READ): evidence with labels, and steps chosen from playbooks. Read-only. */
export const getRecommendations = (query: { metricCode: string; propertyId?: string }, signal?: AbortSignal) =>
  http.get<Envelope<Recommendation>>('/recommendations', { query, signal })
/** The marks a chart draws for its measure (Phase 27 C4): findings of the linked monitor this person already hears about. */
export const listChartMarkers = (query: { metricCode: string; propertyId?: string }, signal?: AbortSignal) =>
  http.get<Envelope<MycroftChartMarkers>>('/mycroft/chart-markers', { query, signal })
export const getMycroftFinding = (id: string, signal?: AbortSignal) => http.get<Envelope<MycroftFindingDetail>>(`/mycroft/findings/${id}`, { signal })
export const acknowledgeMycroftFinding = (id: string) => http.post<Envelope<{ id: string; state: string; alreadyAcknowledged: boolean }>>(`/mycroft/findings/${id}/acknowledgements`)
export const commentOnMycroftFinding = (id: string, text: string) => http.post<Envelope<{ id: string; state: string }>>(`/mycroft/findings/${id}/comments`, { text })
export const assignMycroftFinding = (id: string, body: { assigneeId: string; note?: string }) => http.post<Envelope<{ id: string; state: string }>>(`/mycroft/findings/${id}/assignments`, body)
export const listMycroftChanges = (after: string | undefined, signal?: AbortSignal) => http.get<Envelope<MycroftChangeFeed>>('/mycroft/changes', { query: { after }, signal })
export const listMyChanges = (after: string | undefined, signal?: AbortSignal) => http.get<Envelope<LiveChangeFeed>>('/me/changes', { query: { after }, signal })
export const listMycroftRules = (signal?: AbortSignal) => http.get<Envelope<{ items: MycroftRuleSummary[] }>>('/admin/mycroft/rules', { signal })
export const listMycroftQuarantine = (signal?: AbortSignal) => http.get<Envelope<{ items: MycroftQuarantineItem[] }>>('/admin/mycroft/quarantine', { signal })
/** The Simulator, the activity timeline and the Winston setup page (M4, ADMIN.DATA; running or recovering a scenario also needs MYCROFT.SIMULATE). */
export const getMycroftSimulator = (signal?: AbortSignal) => http.get<Envelope<SimulatorOverview>>('/admin/mycroft/simulator', { signal })
export const runMycroftScenario = (body: SimulatorRunRequest) => http.post<Envelope<SimulatorRunData>>('/admin/mycroft/simulator/runs', body)
export const recoverMycroftScenario = (runId: string) => http.post<Envelope<SimulatorRunData>>(`/admin/mycroft/simulator/runs/${runId}/recover`)
export const listMycroftActivity = (query: { kind?: string; windowHours?: number; limit?: number }, signal?: AbortSignal) =>
  http.get<Envelope<MycroftActivityList>>('/admin/mycroft/activity', { query, signal })
export const getMycroftActivitySummary = (signal?: AbortSignal) => http.get<Envelope<MycroftActivitySummary>>('/admin/mycroft/activity/summary', { signal })
export const getWinstonAdminOverview = (signal?: AbortSignal) => http.get<Envelope<WinstonAdminOverview>>('/admin/winston/overview', { signal })
/** The administrator's console (M8): settings with their source, delivery, event replay, finding and monitor detail, Winston's briefing outcomes and evaluation set. Changing needs MYCROFT.ADMIN. */
export const getMycroftConfiguration = (signal?: AbortSignal) => http.get<Envelope<MycroftConfiguration>>('/admin/mycroft/configuration', { signal })
export const setMycroftSetting = (code: string, value: string) => http.put<Envelope<MycroftConfiguration>>(`/admin/mycroft/configuration/${encodeURIComponent(code)}`, { value })
export const clearMycroftSetting = (code: string) => http.delete<Envelope<MycroftConfiguration>>(`/admin/mycroft/configuration/${encodeURIComponent(code)}`)
export const getMycroftDelivery = (windowHours: number, signal?: AbortSignal) => http.get<Envelope<MycroftDeliveryData>>('/admin/mycroft/delivery', { query: { windowHours }, signal })
export const replayMycroftEvent = (eventId: string) => http.post<Envelope<MycroftReplayResult>>(`/admin/mycroft/events/${encodeURIComponent(eventId)}/replay`)
export const getMycroftAdminFinding = (findingId: string, signal?: AbortSignal) => http.get<Envelope<MycroftAdminFindingDetail>>(`/admin/mycroft/findings/${encodeURIComponent(findingId)}`, { signal })
export const getMycroftRule = (ruleCode: string, signal?: AbortSignal) => http.get<Envelope<MycroftRuleDetail>>(`/admin/mycroft/rules/${encodeURIComponent(ruleCode)}`, { signal })
export const getWinstonAdminBriefing = (signal?: AbortSignal) => http.get<Envelope<WinstonBriefingAdmin>>('/admin/winston/briefing', { signal })
export const getWinstonAdminEvaluation = (signal?: AbortSignal) => http.get<Envelope<WinstonEvaluationData>>('/admin/winston/evaluation', { signal })
/** Reset the demonstration data (Mycroft M7). The status is anonymous; the full reset needs ADMIN.DEMO, the Mycroft-only one MYCROFT.SIMULATE. */
export const getDemoStatus = (signal?: AbortSignal) => http.get<Envelope<DemoResetStatusData>>('/demo/status', { anonymous: true, signal })
export const startDemoReset = (confirm: string) => http.post<Envelope<DemoResetStatusData>>('/admin/demo/reset', { confirm })
export const resetMycroftState = (confirm: string) => http.post<Envelope<MycroftResetResult>>('/admin/mycroft/reset', { confirm })
export const rebaselineMycroft = (confirm: string) => http.post<Envelope<MycroftRebaselineResult>>('/admin/mycroft/rebaseline', { confirm })
export const setMycroftCapturePaused = (paused: boolean) => http.post<Envelope<{ agentState: string }>>(`/admin/mycroft/capture/${paused ? 'pause' : 'resume'}`)
export const recoverDataset = (datasetCode: string) => http.post<Envelope<DataOpsChangeData>>(`/ops/dataset-refreshes/${encodeURIComponent(datasetCode)}/recover`)

/** Governance (Phase 16 part C). Active notices are read by everyone signed in; the glossary and assumptions need PORTFOLIO.READ; the rest need ADMIN.DATA. */
export const listActiveServiceNotices = (signal?: AbortSignal) => http.get<Envelope<{ items: ServiceNoticeData[] }>>('/service-notices', { signal })
export const listServiceNotices = (signal?: AbortSignal) => http.get<Envelope<{ items: ServiceNoticeData[] }>>('/ops/service-notices', { signal })
export const createServiceNotice = (body: ServiceNoticeCreateRequest) => http.post<Envelope<ServiceNoticeData>>('/ops/service-notices', body)
export const resolveServiceNotice = (noticeId: string) => http.post<Envelope<ServiceNoticeData>>(`/ops/service-notices/${noticeId}/resolve`)
export const getDataGovernance = (signal?: AbortSignal) => http.get<Envelope<DataGovernanceData>>('/ops/data-governance', { signal })
export const updateFreshnessClass = (classCode: string, body: { maxAgeHours?: number; className?: string }) => http.patch<Envelope<DataGovernanceData>>(`/ops/data-governance/classes/${encodeURIComponent(classCode)}`, body)
export const updateDatasetGovernance = (datasetCode: string, body: DatasetGovernanceUpdateRequest) => http.patch<Envelope<DataGovernanceData>>(`/ops/data-governance/datasets/${encodeURIComponent(datasetCode)}`, body)
export const getCertificationCalendar = (signal?: AbortSignal) => http.get<Envelope<CertificationCalendarData>>('/ops/certification-calendar', { signal })
export const recordMetricReview = (metricCode: string) => http.post<Envelope<CertificationCalendarData>>(`/ops/metric-definitions/${encodeURIComponent(metricCode)}/review`)
export const listAssumptions = (signal?: AbortSignal) => http.get<Envelope<AssumptionListData>>('/governance/assumptions', { signal })
export const updateAssumption = (code: string, statusCode: string) => http.patch<Envelope<AssumptionListData>>(`/ops/assumptions/${encodeURIComponent(code)}`, { statusCode })
export const searchGlossary = (search: string, signal?: AbortSignal) => http.get<Envelope<GlossaryData>>('/governance/glossary', { query: { search: search || undefined }, signal })
export const getLineage = (signal?: AbortSignal) => http.get<Envelope<LineageData>>('/ops/lineage', { signal })
export const listSourceContracts = (signal?: AbortSignal) => http.get<Envelope<{ items: SourceContract[] }>>('/ops/source-contracts', { signal })
export const listMappings = (type: string | undefined, signal?: AbortSignal) => http.get<Envelope<MappingListData>>('/ops/mappings', { query: { type }, signal })
export const createMapping = (body: MappingCreateRequest) => http.post<Envelope<unknown>>('/ops/mappings', body)
export const endMapping = (mappingId: string, effectiveEndDate: string) => http.post<Envelope<MappingListData>>(`/ops/mappings/${mappingId}/end`, { effectiveEndDate })
export const getDataQualityScorecard = (signal?: AbortSignal) => http.get<Envelope<ScorecardData>>('/ops/data-quality-scorecard', { signal })

/** Access (Phase 16 part D): temporary delegation, access review and access domains. Approving, reviewing and domains need ADMIN.ACCESS. */
export const listAccessDelegations = (signal?: AbortSignal) => http.get<Envelope<{ items: DelegationData[] }>>('/access/delegations', { signal })
export const requestAccessDelegation = (body: DelegationCreateRequest) => http.post<Envelope<DelegationData>>('/access/delegations', body)
export const listAccessPeople = (signal?: AbortSignal) => http.get<Envelope<{ items: PersonData[] }>>('/access/people', { signal })
export const decideAccessDelegation = (id: string, approve: boolean, note?: string) =>
  http.post<Envelope<DelegationData>>(`/access/delegations/${encodeURIComponent(id)}/${approve ? 'approve' : 'reject'}`, note ? { note } : {})
export const cancelAccessDelegation = (id: string) => http.post<Envelope<DelegationData>>(`/access/delegations/${encodeURIComponent(id)}/cancel`)
export const revokeAccessDelegation = (id: string) => http.post<Envelope<DelegationData>>(`/access/delegations/${encodeURIComponent(id)}/revoke`)
export const getAccessReview = (signal?: AbortSignal) => http.get<Envelope<AccessReviewData>>('/access/review', { signal })
export const recordAccessReview = (body: { grantId: string; decision: 'CERTIFIED' | 'REVOKED'; note?: string }) => http.post<Envelope<AccessReviewData>>('/access/review', body)
export const listAccessDomains = (signal?: AbortSignal) => http.get<Envelope<{ items: AccessDomainData[] }>>('/access/domains', { signal })

/** A person's saved dashboard layout for one of their roles (ENT-007). The layout is free-form JSON the client defines; the server stores and returns it. */
export type DashboardLayoutPayload = { personaCode: string; layoutCode: string; layout: Record<string, unknown> }
export const getWidgetLibrary = (signal?: AbortSignal) => http.get<Envelope<WidgetLibraryData>>('/me/widgets', { signal })
export const getDashboardLayout = (personaCode: string, layoutCode: string, signal?: AbortSignal) =>
  http.get<Envelope<DashboardLayoutPayload>>(`/me/dashboard-layouts/${encodeURIComponent(personaCode)}?layoutCode=${encodeURIComponent(layoutCode)}`, { signal })
export const saveDashboardLayout = (body: DashboardLayoutPayload) => http.put<Envelope<DashboardLayoutPayload>>(`/me/dashboard-layouts/${encodeURIComponent(body.personaCode)}`, body)

/** Property structure (Phase 16 part E): lifecycle, parties, sites, annual targets, contacts and document records. */
export const getPropertyStructure = (propertyId: string, asOfDate?: string, signal?: AbortSignal) =>
  http.get<Envelope<PropertyStructureData>>(`/properties/${encodeURIComponent(propertyId)}/structure${asOfDate ? `?asOfDate=${encodeURIComponent(asOfDate)}` : ''}`, { signal })
export const recordPropertyLifecycle = (propertyId: string, body: LifecycleChangeRequest) => http.post<Envelope<PropertyStructureData>>(`/properties/${encodeURIComponent(propertyId)}/lifecycle`, body)
export const proposePropertyTarget = (propertyId: string, body: TargetProposalRequest) => http.post<Envelope<PropertyStructureData>>(`/properties/${encodeURIComponent(propertyId)}/targets`, body)
export const decidePropertyTarget = (propertyId: string, targetId: string, approve: boolean, note?: string) =>
  http.post<Envelope<PropertyStructureData>>(`/properties/${encodeURIComponent(propertyId)}/targets/${encodeURIComponent(targetId)}/${approve ? 'approve' : 'reject'}`, note ? { note } : {})

export const getMetricDefinition = (metricCode: string, signal?: AbortSignal) => http.get<Envelope<MetricDefinition>>(`/metric-definitions/${encodeURIComponent(metricCode)}`, { signal })

/** Annotations and cross-domain search (Phase 16 part E). */
export const listAnnotations = (filter: { propertyId?: string; metricCode?: string; periodMonthStartDate?: string; reportId?: string }, signal?: AbortSignal) => {
  const q = new URLSearchParams()
  for (const [k, v] of Object.entries(filter)) if (v) q.set(k, v)
  const s = q.toString()
  return http.get<Envelope<{ items: AnnotationData[] }>>(`/annotations${s ? `?${s}` : ''}`, { signal })
}
export const createAnnotation = (body: AnnotationCreateRequest) => http.post<Envelope<AnnotationData>>('/annotations', body)
export const removeAnnotation = (id: string) => http.delete<void>(`/annotations/${encodeURIComponent(id)}`)
export const searchAcrossDomains = (q: string, signal?: AbortSignal) => http.get<Envelope<SearchData>>(`/search?q=${encodeURIComponent(q)}`, { signal })

/** Report recipients, deliveries and meeting packs (Phase 16 part E). */
export const listReportRecipients = (reportId: string, signal?: AbortSignal) => http.get<Envelope<{ items: RecipientData[] }>>(`/reports/${encodeURIComponent(reportId)}/recipients`, { signal })
export const addReportRecipient = (reportId: string, recipientUserId: string) => http.post<Envelope<{ items: RecipientData[] }>>(`/reports/${encodeURIComponent(reportId)}/recipients`, { recipientUserId })
export const listReportDeliveries = (reportId: string, signal?: AbortSignal) => http.get<Envelope<{ items: DeliveryData[] }>>(`/reports/${encodeURIComponent(reportId)}/deliveries`, { signal })
export const listReportRecipientCandidates = (signal?: AbortSignal) => http.get<Envelope<{ items: PersonData[] }>>('/report-recipients/candidates', { signal })
export const listPendingReportRecipients = (signal?: AbortSignal) => http.get<Envelope<{ items: RecipientData[] }>>('/report-recipients/pending', { signal })
export const approveReportRecipient = (recipientId: string) => http.post<Envelope<{ items: RecipientData[] }>>(`/report-recipients/${encodeURIComponent(recipientId)}/approve`)
export const removeReportRecipient = (recipientId: string) => http.delete<void>(`/report-recipients/${encodeURIComponent(recipientId)}`)
export const listMeetingPacks = (signal?: AbortSignal) => http.get<Envelope<{ items: MeetingPackData[] }>>('/meeting-packs', { signal })
export const createMeetingPack = (body: MeetingPackRequest) => http.post<Envelope<{ items: MeetingPackData[] }>>('/meeting-packs', body)
export const updateMeetingPack = (packId: string, body: MeetingPackRequest) => http.put<Envelope<{ items: MeetingPackData[] }>>(`/meeting-packs/${encodeURIComponent(packId)}`, body)
export const recordMeetingHeld = (packId: string, body: { heldOn: string; notes?: string; absentIds?: string[] }) => http.post<Envelope<{ items: MeetingPackData[] }>>(`/meeting-packs/${encodeURIComponent(packId)}/held`, body)

/** Partnerships: agreements, KPI packs, issue log and commitments (Phase 16 part E5). */
export const listPartnerships = (signal?: AbortSignal) => http.get<Envelope<PartnershipsData>>('/partnerships', { signal })
export const listPartnerPacks = (agreementId: string, signal?: AbortSignal) => http.get<Envelope<{ items: PartnerPackData[] }>>(`/partnerships/${encodeURIComponent(agreementId)}/packs`, { signal })
export const generatePartnerPack = (agreementId: string) => http.post<Envelope<{ items: PartnerPackData[] }>>(`/partnerships/${encodeURIComponent(agreementId)}/packs`, {})
export const approvePartnerPack = (agreementId: string, packId: string) => http.post<Envelope<{ items: PartnerPackData[] }>>(`/partnerships/${encodeURIComponent(agreementId)}/packs/${encodeURIComponent(packId)}/approve`)
export const listPartnerIssues = (agreementId: string, signal?: AbortSignal) => http.get<Envelope<{ items: PartnerIssueData[] }>>(`/partnerships/${encodeURIComponent(agreementId)}/issues`, { signal })
export const createPartnerIssue = (agreementId: string, body: { title: string; severityCode: string; dueDate?: string }) => http.post<Envelope<{ items: PartnerIssueData[] }>>(`/partnerships/${encodeURIComponent(agreementId)}/issues`, body)
export const resolvePartnerIssue = (agreementId: string, issueId: string, resolutionNote: string) => http.post<Envelope<{ items: PartnerIssueData[] }>>(`/partnerships/${encodeURIComponent(agreementId)}/issues/${encodeURIComponent(issueId)}/resolve`, { resolutionNote })
export const listPartnerCommitments = (agreementId: string, signal?: AbortSignal) => http.get<Envelope<CommitmentsData>>(`/partnerships/${encodeURIComponent(agreementId)}/commitments`, { signal })

export const getPartnerOutcomes = (agreementId: string, signal?: AbortSignal) => http.get<Envelope<PartnerOutcomesData>>(`/partnerships/${encodeURIComponent(agreementId)}/outcomes`, { signal })

/** Project comparison and stage gates (Phase 16 part E6). */
export const getDevelopmentComparison = (filters: Record<string, string>, signal?: AbortSignal) => http.get<Envelope<DevelopmentComparisonData>>('/development/comparison', { query: filters, signal })
export const listProjectGates = (projectId: string, signal?: AbortSignal) => http.get<Envelope<ProjectGatesData>>(`/development/projects/${encodeURIComponent(projectId)}/gates`, { signal })
export const requestProjectGate = (projectId: string, gateCode: string) => http.post<Envelope<ProjectGatesData>>(`/development/projects/${encodeURIComponent(projectId)}/gates`, { gateCode })
export const addProjectGateEvidence = (projectId: string, gateId: string, body: { title: string; referenceCode: string }) => http.post<Envelope<ProjectGatesData>>(`/development/projects/${encodeURIComponent(projectId)}/gates/${encodeURIComponent(gateId)}/evidence`, body)
export const decideProjectGate = (projectId: string, gateId: string, approve: boolean, note?: string) => http.post<Envelope<ProjectGatesData>>(`/development/projects/${encodeURIComponent(projectId)}/gates/${encodeURIComponent(gateId)}/${approve ? 'approve' : 'reject'}`, { note })

/** Collections forecast (Phase 16 part E7, requirement REV-005). */
export const getCollectionsForecast = (filters: Record<string, string>, horizon?: number, signal?: AbortSignal) =>
  http.get<Envelope<CollectionsForecastData>>('/analytics/finance/collections-forecast', { query: horizon ? { ...filters, horizon: String(horizon) } : filters, signal })

export const setMeetingCovered = (packId: string, positions: number[]) => http.put<Envelope<{ items: MeetingPackData[] }>>(`/meeting-packs/${encodeURIComponent(packId)}/covered`, { positions })

/** Who answers for what, and who owns each exception (collaboration C0). */
export const getResponsibilities = (signal?: AbortSignal) => http.get<Envelope<ResponsibilityOverview>>('/responsibilities', { signal })
export const setResponsibility = (body: ResponsibilitySetRequest) => http.put<Envelope<ResponsibilityOverview>>('/responsibilities', body)
export const getWhoHandles = (propertyId: string, signal?: AbortSignal) => http.get<Envelope<DutyWho[]>>('/responsibilities/who', { query: { propertyId }, signal })
export const listResponsibilityPeople = (scopeType: string, scopeId: string, signal?: AbortSignal) => http.get<Envelope<ActionAssignee[]>>('/responsibilities/people', { query: { scopeType, scopeId }, signal })
export const getExceptionOwnership = (id: string, signal?: AbortSignal) => http.get<Envelope<ExceptionOwnership>>(`/exceptions/${id}/ownership`, { signal })
export const acknowledgeException = (id: string) => http.post<Envelope<ExceptionOwnership>>(`/exceptions/${id}/ownership/acknowledge`)
export const returnException = (id: string, reason: string) => http.post<Envelope<ExceptionOwnership>>(`/exceptions/${id}/ownership/not-mine`, { reason })
export const assignException = (id: string, userId: string, reason?: string) => http.post<Envelope<ExceptionOwnership>>(`/exceptions/${id}/ownership/assign`, { userId, reason })
