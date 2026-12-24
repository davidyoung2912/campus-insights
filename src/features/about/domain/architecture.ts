import type { Tile, DetailTable } from './engines'

/**
 * The words and figures of the Architecture About page (Overview, Database, API, UX), as data. Every count is exact and checked against the code by
 * src/gates/architecture.test.ts, so a number here can fall behind the code but never run ahead of it. The ER diagrams name real tables and columns, and
 * the test checks each one exists. Describe only what is built. Never name a real company.
 */

export interface Fig { value: string; label: string; note?: string }
export type ArchIcon = 'compass' | 'database' | 'key' | 'lock' | 'layers' | 'list' | 'workflow' | 'shield' | 'bot' | 'gauge' | 'phone' | 'palette' | 'check' | 'book' | 'search' | 'layout' | 'bell' | 'table' | 'play' | 'flask'

export interface ErdColumn { name: string; key?: 'PK' | 'FK' | 'UK' }
export interface ErdEntity { id: string; table: string; x: number; y: number; w: number; cols: readonly ErdColumn[] }
export interface ErdRelation { from: string; to: string; label: string; dashed?: boolean }
export interface Erd { id: string; title: string; lead: string; width: number; height: number; entities: readonly ErdEntity[]; relations: readonly ErdRelation[]; reading: readonly string[] }

export type ArchBlock =
  | { kind: 'text'; id?: string; title?: string; lead?: string; paragraphs?: readonly string[] }
  | { kind: 'stats'; title?: string; lead?: string; stats: readonly Fig[] }
  | { kind: 'tiles'; title: string; lead?: string; tiles: readonly Tile[] }
  | { kind: 'steps'; title: string; lead?: string; steps: readonly Tile[] }
  | { kind: 'flow'; title: string; lead?: string; nodes: readonly Tile[] }
  | { kind: 'table'; title?: string; lead?: string; table: DetailTable }
  | { kind: 'code'; title: string; lead?: string; language: string; code: string; after?: string }
  | { kind: 'checks'; title: string; lead?: string; items: readonly string[] }
  | { kind: 'erd'; erd: string }
  | { kind: 'layers' }
  | { kind: 'devices' }
  | { kind: 'catalogue' }
  | { kind: 'swagger' }
  | { kind: 'faq'; title: string; items: readonly { q: string; a: string }[] }
  | { kind: 'note'; text: string }

export interface ArchPart { id: string; label: string; icon: ArchIcon; blocks: readonly ArchBlock[] }

/* ============================== The tables, by schema (checked against db/01-schema.sql) ============================== */

export const TABLES_BY_SCHEMA: Readonly<Record<string, readonly string[]>> = {"ref":["Currency","SourceSystem","DataStatus"],"stg":["IngestionBatch","InboundRecord","RejectRecord"],"dw":["DimDate","DimRegion","DimMarket","DimUniversity","DimCampus","DimOrganization","DimLegalEntity","DimOwnershipVehicle","DimProperty","BridgePropertyCampus","BridgePropertyOwnership","BridgePropertyManagement","DimBuilding","DimFloorPlan","DimUnit","DimRoom","DimBed","DimAcademicYear","DimAcademicTerm","DimLeadSource","DimLeaseType","DimLeaseStage","DimAccount","DimPlanVersion","DimVendor","DimProject","DimScenario","FactProspect","FactLeadEvent","FactApplication","FactApplicationStageEvent","FactLeaseAgreement","BridgeLeaseSpaceAllocation","FactLeaseEvent","FactLeaseChargeSchedule","FactRenewalEvent","FactLeasingPaceSnapshot","FactPropertyOperatingSnapshot","FactFinancialTransaction","FactReceivableSnapshot","FactCashApplication","FactBudgetLine","FactForecastLine","FactWorkOrder","FactWorkOrderEvent","FactUnitTurn","FactMarketingSpend","FactProjectMilestone","FactCapitalProjectCost","FactPartnershipAgreement","FactPartnershipObligation","FactOwnershipCommitment","FactOwnershipDistribution","FactLegalObligation","PropertyLifecycleState","PropertySite","PropertyAnnualTarget","PropertyContact","PropertyDocument","FactPartnershipCommitment","MappingEntry","AccountMapping","FinancialPeriodStatus","FactUnderwritingNoi","FactAssetPlanMilestone","FactPropertyValuation","FactDebtService","FactProjectBenefit","FactRateCard","FactMarketComp","DimResidentAccount","DimEquipment","FactEquipmentRepair","FactVendorContract","FactCategoryBudget","FactPurchaseOrder","FactVendorInvoice","FactUtilityReading","FactCampusEnrolment","FactSupplyPipeline","FactCampaign","FactResidentSurvey","FactMoveOutReason","FactLoan","FactCovenantTest","FactProjectContingency","FactCloseTask","FactStaffPosition","FactStaffWeek","FactSafetyIncident","FactSafetyInspection","FactInsurancePolicy","FactInsuranceClaim","FactRiskItem","FactUtilityTariff","FactUtilityOverage","FactCampaignMonth","FactCampaignEvent","FactLeadContact","FactLeadLoss","FactRenewalOffer","FactLeaseBilling","FactLeaseCover","FactApplicationCheck","FactLeaseChange","FactArrivalConfirmation","FactResidentPreference","FactRoomAssignment","FactRoomChangeRequest","FactDeposit","FactDepositDeduction","FactRentPayment","FactAidDisbursement","FactAddOnInventory","FactAddOnUse","FactShortStay","FactArrivalSlot","FactArrival","FactTaxAssessment","FactCashWeek","FactReserve","FactRateHedge","FactDeal","FactDealStage","FactDealDiligence","FactComparableSale","FactAgreement","FactAgreementFee","FactServiceResult","FactOnboardingTask","FactOwnerRequest","FactEmergencyEvent","FactEventDay","FactHazardExposure","FactContinuityPlan","FactEnergyYear","FactWaste","FactEnergyProject","FactLicence","FactTrainingCoverage","FactRuleChange","FactFurniture","FactUnitIssue","FactOpening","FactOpeningItem","FactOpeningForecast","FactOpeningUnit","FactPunchWeek","FactFee","FactListingCheck","FactDisclosureRule","FactServiceRequest","FactProgrammeEvent","FactPublicReview","FactReviewTheme","FactConductCase","FactAccommodation","FactNetworkService","FactNetworkDay","FactNetworkTicket","FactSiteSpot","FactSiteFault","FactLockout","FactAccessKey","FactPatrolWeek","FactServiceWork","FactWorkStep","FactTeamQueue","FactControl","FactControlTest","FactControlFinding","FactStockItem","FactSupplierOrder","FactTurnKit","FactWarrantyCover","FactToolAsset","FactToolOutage","FactWaitingWork","FactCampusDate","FactHousingRule","FactAdmissionSignal","FactCampusBedYear","FactShuttleDay","FactShuttleHour","FactPropertyAccess","FactCampusEvent","FactCampusSafetyMonth","FactProcessStep","FactProcessChange","FactCommunityActivity","FactAmenityUse"],"app":["AppUser","RefreshToken","Role","Permission","UserRole","RolePermission","UserScopeGrant","AccessDomainPermission","AccessDelegation","AccessReview","UserPreference","DashboardLayout","AppNotification","Exception","ActionItem","ActionComment","SavedView","ReportDefinition","ReportSchedule","ExportJob","Annotation","ReportRecipient","ReportDelivery","MeetingPack","MeetingAgendaItem","MeetingHeld","ActionReportLink","PartnerPack","PartnerIssue","ProjectStageGate","ProjectGateEvidence","ForecastVersion","ForecastVersionProperty","ForecastScenario","WinstonOutcome","ActionDetail","ActionParticipant","ActionChecklistItem","ActionActivity","RateChange","ConcessionProgram","ResidentProfile","Organization","Relationship","Invitation","ConsentGrant","FamilyAccessLog","FamilyShareTask","FamilySupportCase","FamilyPickup","FamilyArrivalDelay","FamilyContactVerification","FamilyDocument","FamilyTask","FamilyGuaranty","FamilyCharge","FamilyPropertyNotice","FamilyChecklistItem","FamilyNotificationPref","FamilyPayerMandate","FamilyPaymentAttempt","FamilyAutopay","VendorCategory","VendorCoverage","VendorWorker","VendorDocument","CrewJob","CrewJobMessage","CrewJobVisit","CrewJobCheck","CrewJobLine","CrewJobEvidence","CrewJobReview","ResidentMilestone","ResidentTouchpoint","ResidentTouchpointEvent","ResidentNotificationPref","ResidentNotificationSetting","ResidentCharge","CollectionCase","WriteOffRequest","WorkOrderTriage","TurnBoardItem","TurnStageEvent","CrewBatch","CrewBatchUnit","PreventiveTask","ActionMeasure","ActionTeam","ActionHandoff","ActionRequest","PageSnapshot","PageSnapshotProperty","ReviewRecord","ReviewRecordLine","ReviewRecordEvent","ReviewRecordEvidence","AnnotationReply","AnnotationResolution","SavedViewShare","Analysis","AnalysisVersion","AnalysisSet","AnalysisSetProperty","ViewCollection","ViewCollectionItem","Decision","Follow","ResidentBroadcast","ResidentChecklist","MoveInSlot","MoveInBooking","ResidentInspection","ResidentRequest","ResidentPackage","GuestPass","Amenity","AmenityBooking","ResidentHousehold","HouseholdMember","HouseholdAgreementVersion","HouseholdAgreementConfirm","HouseholdChoreDone","CommunityEvent","CommunityRsvp","PropertyAnnouncement","BoardPost","BoardReport","Club","ClubMember","HouseholdPackingClaim","HouseholdBill","ResidentRenewalOffer","ResidentRenewalDecision","HouseholdRenewalMark","ResidentMoveOutCheck","ResidentMoveOutBooking","ResidentDeposit","ResidentDepositLine","Playbook","ActionTarget","LeasingListing","LeasingAmenity","LeasingLead","LeasingQuestion","LeasingTourWindow","LeasingTourBooking","LeasingProspectProfile","LeasingVerification","LeasingSavedPlace","LeasingHandoff","LeasingPropertyFact","LeasingPlanOffer","LeasingNearbyPlace","LeasingLivingInvitation","LeasingRequirement","LeasingApplication","LeasingDocument","LeasingApplicationEvent","LeasingApplicationMessage","LeasingParty","LeasingPartyDocument","LeasingPayment","LeasingSignature","LeasingShare","LeasingShareProperty","LeasingShareAccess","LeasingCallback","LeasingSupporterPreference","LeasingMoveInGuide","LeasingLeadWork","LeasingLeadHistory","LeasingInteraction","LeasingMatchReview","LeasingEscalationNote","LeasingTourSite","LeasingTourStop","LeasingTourUnit","LeasingTourVisit","LeasingTourCredential","LeasingTourAccessEvent","LeasingTourReadiness","LeasingTourException","LeasingTourMessage","LeasingTourCloseout","LeasingOfferPolicy","LeasingFindingReview","LeasingRecoveryPlan","LeasingRecoveryMilestone","LeasingRecoveryCheck","LeasingBrief","LeasingContentVersion","LeasingCampaign","LeasingCampaignSpend","LeasingCampaignAlias","LeasingLeadAttribution","LeasingLandingPage","LeasingExperiment","LeasingFeedback","LeasingPromoSend","LeasingMarketingPack","ConnectAgreement","ConnectEntitlement","ConnectAgreementProject","ConnectPackage","ConnectPackageMeasure","ConnectEvidence","ConnectRecord","ConnectLink","ConnectEmergencyNotice","ConnectComment","ConnectAccessEvent","ResidentRequestNote","ResidentRecoveryCase","ResidentPackageIssue","AmenityWaitlist","ResidentEventInterest","HouseholdShare","HouseholdTask","HouseholdTaskNote","HouseholdObservation","HouseholdArrival","HouseholdAccessLog","DeskCallback","DeskQuestion","DeskGuestArrival","DeskNoticeFlag","DeskHandoff","DeskAccessLog","StaffAppointment","StaffShift","StaffShiftRequest","StaffDuty","StaffDutyStep","StaffTraining","StaffEventStep","EventCheckInCode","EventAttendance","CommonAreaInspection","StaffAnnouncement","ConcernRoute","ServiceDirectoryEntry","AmenityClosure","ManagerPulse","LifecycleRulePause","FindingHandoff","YouSaidUpdate","Responsibility","ExceptionAssignment","Absence","Mute","DutyHandoff","CaseFile","CaseLink","CaseParticipant","CaseEvent","Blocker","FigureQuestion","FigureQuestionTarget","Room","RoomThread","Announcement","Acknowledgement","AnnouncementQuestion","DayEntry","Checklist","ChecklistTick","HeadsUp","KnockOnAlert","Cycle","CycleStep","CycleTemplateStep","Commentary","PartnerPackBlock","Incident","IncidentProperty","IncidentRole","IncidentLogEntry","SituationReport","IncidentTask","IncidentCheck","IncidentReview","ResidentNotice","MeetingAttendee","MeetingTopic","DecisionRequest","DecisionView","DecisionEvent","Publication","PublicationNote","FieldCheck","FieldCheckItem","HandoverPack","KnowledgeNote","CaseTemplateSaved","RollOut","AcceptedPlan","AcceptedPlanLine","VendorQuote","ValueFinding","SimRun","SimRunProperty","SimBaseline","SimChange","SimDecision","SimWeek","DecisionFigure","SimWatermark","AutomationDraft"],"ops":["ExceptionRule","PipelineRun","DatasetRefresh","DataQualityRule","DataQualityResult","MetricDefinition","AiUsage","WinstonProposalCount","FreshnessClass","DatasetGovernance","ServiceNotice","Assumption","GlossaryTerm","ChartLoopCount","KnockOnRule","Automation"],"audit":["AuditEvent"],"mycroft":["Source","SourceColumn","CaptureCheckpoint","WorkerLease","WorkerHeartbeat","EventInbox","EventProcessing","EventQuarantine","Metric","MetricDataset","MonitorRule","MonitorRuleVersion","MonitorRuleDependency","EvaluationQueue","Finding","FindingEvidence","EvaluationRun","FindingHistory","FindingAudience","FindingInteraction","ChartFindingLink","FindingNote","AiRun","FindingNarrative","NotificationDelivery","ChangeFeed","Setting","AdminAudit","SimRun","SimRunItem","DemoReset"],"comm":["Event","Delivery","Preference","StaffSetting","ChangeFeed","Switch","SlackInstallation","SlackChannelBinding","NotificationPolicy","SlackOutbox","SlackMessageReference","SlackUserLink","SlackLinkState","SlackInbox","SlackInteractionReceipt","Thread","Message","MessageRevision","Mention","Reaction","ThreadRead","SlackExternalShare"]}

export const SCHEMA_ROWS: readonly { schema: string; purpose: string; shape: string }[] = [
  { schema: 'ref', purpose: 'Small shared reference tables: currencies, source systems, data statuses.', shape: 'Lookup tables with a unique business code.' },
  { schema: 'stg', purpose: 'Staging: where an incoming batch lands, and where a rejected row is kept with its reason, before anything reaches the warehouse.', shape: 'Raw and reject records tied to an ingestion batch.' },
  { schema: 'dw', purpose: 'The warehouse. Dimensions (property, unit, bed, date, account, vendor, project), facts (leases, applications, pace, ledger, work orders, loans, risks) and bridges that carry effective dates.', shape: 'A star schema: narrow, additive facts around shared dimensions.' },
  { schema: 'sem', purpose: 'The semantic layer: views and inline functions that answer a business question (occupancy as of a date, pace curve, funnel, receivables) so no screen ever joins raw facts itself.', shape: 'No tables. Six views and forty-four inline functions.' },
  { schema: 'app', purpose: 'Everything people create and manage: users, roles, grants, actions, exceptions, comments, saved views, reports, forecasts, residents, reviews, playbooks.', shape: 'Normalised operational tables, each with a public id where the API names it.' },
  { schema: 'ops', purpose: 'The product watching itself: pipeline runs, dataset refreshes, data quality rules and results, metric definitions, exception rules, governance, Winston usage counts.', shape: 'Metadata and counts only: never business data.' },
  { schema: 'audit', purpose: 'One append-only table of who did what to which record, with a correlation id that ties it to the request.', shape: 'Written by the API, never updated.' },
  { schema: 'mycroft', purpose: 'Mycroft’s durable state: sources, captured events, the evaluation queue, rules and versions, findings with their evidence, history and audience, delivery, settings and simulator runs.', shape: 'Thirty-one tables, built so a worker can stop at any moment and resume safely.' },
  { schema: 'comm', purpose: 'The communication hub: each business event written once with the change that caused it, who was told on which channel and why, staff choices about the channels, and the cards queued for a simulated Slack, and the conversations staff hold on records.', shape: 'Events and deliveries. Every channel but the app list is simulated.' },
]

/* ============================== The entity-relationship diagrams ============================== */

export const ERDS: readonly Erd[] = [
  {
    id: 'leasing', title: 'The leasing star', lead: 'A property sits in the middle. Prospects, applications, leases and daily pace snapshots are facts that point at it, and at the shared date and academic-term dimensions.',
    width: 960, height: 560,
    entities: [
      { id: 'region', table: 'dw.DimRegion', x: 20, y: 20, w: 220, cols: [{ name: 'RegionKey', key: 'PK' }, { name: 'PublicId', key: 'UK' }, { name: 'RegionCode', key: 'UK' }] },
      { id: 'property', table: 'dw.DimProperty', x: 365, y: 20, w: 240, cols: [{ name: 'PropertyKey', key: 'PK' }, { name: 'PublicId', key: 'UK' }, { name: 'RegionKey', key: 'FK' }, { name: 'MarketKey', key: 'FK' }, { name: 'PrimaryCampusKey', key: 'FK' }, { name: 'TotalBedCapacity' }] },
      { id: 'date', table: 'dw.DimDate', x: 730, y: 20, w: 210, cols: [{ name: 'DateKey', key: 'PK' }, { name: 'DateValue', key: 'UK' }, { name: 'MonthStartDate' }] },
      { id: 'prospect', table: 'dw.FactProspect', x: 20, y: 230, w: 240, cols: [{ name: 'ProspectKey', key: 'PK' }, { name: 'PropertyKey', key: 'FK' }, { name: 'LeadSourceKey', key: 'FK' }, { name: 'FirstInquiryDateKey', key: 'FK' }] },
      { id: 'lease', table: 'dw.FactLeaseAgreement', x: 365, y: 235, w: 260, cols: [{ name: 'LeaseKey', key: 'PK' }, { name: 'LeaseBusinessCode', key: 'UK' }, { name: 'PropertyKey', key: 'FK' }, { name: 'AcademicTermKey', key: 'FK' }, { name: 'ProspectKey', key: 'FK' }, { name: 'LeaseStartDateKey', key: 'FK' }, { name: 'ContractualMonthlyRent' }] },
      { id: 'pace', table: 'dw.FactLeasingPaceSnapshot', x: 715, y: 235, w: 235, cols: [{ name: 'LeasingPaceSnapshotKey', key: 'PK' }, { name: 'PropertyKey', key: 'FK' }, { name: 'AcademicTermKey', key: 'FK' }, { name: 'SnapshotDateKey', key: 'FK' }, { name: 'NetLeasedBeds' }] },
      { id: 'application', table: 'dw.FactApplication', x: 20, y: 410, w: 240, cols: [{ name: 'ApplicationKey', key: 'PK' }, { name: 'ProspectKey', key: 'FK' }, { name: 'PropertyKey', key: 'FK' }, { name: 'CurrentStageCode' }] },
      { id: 'term', table: 'dw.DimAcademicTerm', x: 440, y: 450, w: 220, cols: [{ name: 'AcademicTermKey', key: 'PK' }] },
    ],
    relations: [
      { from: 'region', to: 'property', label: 'RegionKey' },
      { from: 'property', to: 'prospect', label: 'PropertyKey' },
      { from: 'property', to: 'lease', label: 'PropertyKey' },
      { from: 'property', to: 'pace', label: 'PropertyKey' },
      { from: 'date', to: 'pace', label: 'SnapshotDateKey' },
      { from: 'date', to: 'lease', label: 'LeaseStartDateKey' },
      { from: 'prospect', to: 'application', label: 'ProspectKey' },
      { from: 'prospect', to: 'lease', label: 'ProspectKey' },
      { from: 'term', to: 'lease', label: 'AcademicTermKey' },
      { from: 'term', to: 'pace', label: 'AcademicTermKey' },
    ],
    reading: ['A region has many properties; a property has many prospects, leases and pace snapshots.', 'A prospect may have many applications and may become a lease (the lease’s prospect is optional).', 'Dates and terms are shared by every fact, so “this term” and “this month” mean the same thing everywhere.', 'The pace snapshot is unique on property, term and day: one row per day per property, so a count is never double-counted.'],
  },
  {
    id: 'access', title: 'Who may see what', lead: 'People get roles (what they may do) and scope grants (which regions, properties, projects, agreements or ownership vehicles they may do it to). A grant can allow or deny, and both have dates.',
    width: 960, height: 560,
    entities: [
      { id: 'user', table: 'app.AppUser', x: 20, y: 20, w: 240, cols: [{ name: 'AppUserKey', key: 'PK' }, { name: 'PublicId', key: 'UK' }, { name: 'AccessDomainCode' }, { name: 'PasswordHash' }, { name: 'LockedUntilUtc' }] },
      { id: 'userrole', table: 'app.UserRole', x: 345, y: 20, w: 245, cols: [{ name: 'UserRoleKey', key: 'PK' }, { name: 'AppUserKey', key: 'FK' }, { name: 'RoleKey', key: 'FK' }, { name: 'EffectiveStartUtc' }, { name: 'EffectiveEndUtc' }] },
      { id: 'role', table: 'app.Role', x: 690, y: 20, w: 250, cols: [{ name: 'RoleKey', key: 'PK' }, { name: 'RoleCode', key: 'UK' }, { name: 'PersonaCode' }, { name: 'AccessDomainCode' }] },
      { id: 'roleperm', table: 'app.RolePermission', x: 690, y: 175, w: 250, cols: [{ name: 'RolePermissionKey', key: 'PK' }, { name: 'RoleKey', key: 'FK' }, { name: 'PermissionKey', key: 'FK' }] },
      { id: 'perm', table: 'app.Permission', x: 690, y: 305, w: 250, cols: [{ name: 'PermissionKey', key: 'PK' }, { name: 'PermissionCode', key: 'UK' }] },
      { id: 'grant', table: 'app.UserScopeGrant', x: 20, y: 215, w: 300, cols: [{ name: 'UserScopeGrantKey', key: 'PK' }, { name: 'AppUserKey', key: 'FK' }, { name: 'GrantTypeCode' }, { name: 'RegionKey', key: 'FK' }, { name: 'PropertyKey', key: 'FK' }, { name: 'OrganizationKey', key: 'FK' }, { name: 'OwnershipVehicleKey', key: 'FK' }, { name: 'ProjectKey', key: 'FK' }, { name: 'PartnershipAgreementKey', key: 'FK' }, { name: 'EffectiveEndUtc' }] },
      { id: 'targets', table: 'what a grant can point at', x: 395, y: 330, w: 270, cols: [{ name: 'dw.DimRegion' }, { name: 'dw.DimProperty' }, { name: 'dw.DimOrganization' }, { name: 'dw.DimOwnershipVehicle' }, { name: 'dw.DimProject' }, { name: 'dw.FactPartnershipAgreement' }] },
    ],
    relations: [
      { from: 'user', to: 'userrole', label: 'AppUserKey' },
      { from: 'role', to: 'userrole', label: 'RoleKey' },
      { from: 'role', to: 'roleperm', label: 'RoleKey' },
      { from: 'perm', to: 'roleperm', label: 'PermissionKey' },
      { from: 'user', to: 'grant', label: 'AppUserKey' },
      { from: 'grant', to: 'targets', label: 'one target per grant', dashed: true },
    ],
    reading: ['A role is a bundle of permissions; a person may hold several roles, each with start and end dates.', 'A scope grant says where the permissions apply. Reading any property goes through the inline function app.fnAllowedProperty, which resolves region, organisation, ownership and deny rules in SQL.', 'Projects, partnership agreements and ownership vehicles are reached only through a grant of their own type, never through region or property access.', 'A database trigger keeps a person’s roles inside one access domain: employee, investor, university partner, platform administrator, resident, family, vendor, prospect or connect partner.'],
  },
  {
    id: 'work', title: 'From exception to action', lead: 'A rule raises an exception. Someone opens an action from it, comments on it and closes it. Every step writes an audit row, and the audit row refers to the record by its public id.',
    width: 960, height: 520,
    entities: [
      { id: 'rule', table: 'ops.ExceptionRule', x: 20, y: 30, w: 230, cols: [{ name: 'ExceptionRuleKey', key: 'PK' }] },
      { id: 'exception', table: 'app.Exception', x: 20, y: 150, w: 260, cols: [{ name: 'ExceptionKey', key: 'PK' }, { name: 'PublicId', key: 'UK' }, { name: 'PropertyKey', key: 'FK' }, { name: 'ExceptionRuleKey', key: 'FK' }, { name: 'SeverityCode' }, { name: 'StatusCode' }] },
      { id: 'action', table: 'app.ActionItem', x: 360, y: 60, w: 290, cols: [{ name: 'ActionItemKey', key: 'PK' }, { name: 'PublicId', key: 'UK' }, { name: 'ExceptionKey', key: 'FK' }, { name: 'PropertyKey', key: 'FK' }, { name: 'AssignedToUserKey', key: 'FK' }, { name: 'CreatedByUserKey', key: 'FK' }, { name: 'StatusCode' }, { name: 'DueDate' }] },
      { id: 'comment', table: 'app.ActionComment', x: 710, y: 60, w: 230, cols: [{ name: 'ActionCommentKey', key: 'PK' }, { name: 'ActionItemKey', key: 'FK' }, { name: 'AppUserKey', key: 'FK' }, { name: 'CommentText' }] },
      { id: 'user', table: 'app.AppUser', x: 400, y: 320, w: 210, cols: [{ name: 'AppUserKey', key: 'PK' }] },
      { id: 'property', table: 'dw.DimProperty', x: 20, y: 380, w: 230, cols: [{ name: 'PropertyKey', key: 'PK' }] },
      { id: 'audit', table: 'audit.AuditEvent', x: 700, y: 290, w: 240, cols: [{ name: 'AuditEventKey', key: 'PK' }, { name: 'EventTypeCode' }, { name: 'ResourcePublicId' }, { name: 'CorrelationId' }] },
    ],
    relations: [
      { from: 'rule', to: 'exception', label: 'ExceptionRuleKey' },
      { from: 'exception', to: 'action', label: 'ExceptionKey' },
      { from: 'action', to: 'comment', label: 'ActionItemKey' },
      { from: 'user', to: 'action', label: 'AssignedToUserKey' },
      { from: 'user', to: 'comment', label: 'AppUserKey' },
      { from: 'property', to: 'exception', label: 'PropertyKey' },
      { from: 'action', to: 'audit', label: 'by public id, no FK', dashed: true },
    ],
    reading: ['An action may exist without an exception (someone simply decides to do something), so its exception is optional.', 'An exception raised by a rule is unique on rule, property and month, so the same problem is never raised twice.', 'The audit table keeps the record’s public id, not a foreign key, so an audit row outlives anything it describes.'],
  },
  {
    id: 'mycroft', title: 'Mycroft’s pipeline', lead: 'Captured changes become events, events become queued checks, a check produces a finding, and a finding keeps its evidence, its history and the people who may see it.',
    width: 960, height: 600,
    entities: [
      { id: 'source', table: 'mycroft.Source', x: 20, y: 20, w: 250, cols: [{ name: 'SourceKey', key: 'PK' }, { name: 'SourceCode', key: 'UK' }, { name: 'SchemaName' }, { name: 'TableName' }, { name: 'CaptureInstance', key: 'UK' }] },
      { id: 'inbox', table: 'mycroft.EventInbox', x: 335, y: 20, w: 285, cols: [{ name: 'EventInboxKey', key: 'PK' }, { name: 'PublicId', key: 'UK' }, { name: 'IdempotencyHash' }, { name: 'SourceKey', key: 'FK' }, { name: 'StartLsn' }, { name: 'OperationCode' }, { name: 'PropertyKey', key: 'FK' }] },
      { id: 'queue', table: 'mycroft.EvaluationQueue', x: 680, y: 20, w: 260, cols: [{ name: 'EvaluationQueueKey', key: 'PK' }, { name: 'MonitorRuleVersionKey', key: 'FK' }, { name: 'DedupeSignature' }, { name: 'StatusCode' }, { name: 'ClaimedBy' }] },
      { id: 'rule', table: 'mycroft.MonitorRule', x: 20, y: 250, w: 250, cols: [{ name: 'MonitorRuleKey', key: 'PK' }, { name: 'RuleCode', key: 'UK' }, { name: 'StateCode' }, { name: 'MonitorStatusCode' }] },
      { id: 'version', table: 'mycroft.MonitorRuleVersion', x: 335, y: 250, w: 285, cols: [{ name: 'MonitorRuleVersionKey', key: 'PK' }, { name: 'MonitorRuleKey', key: 'FK' }] },
      { id: 'finding', table: 'mycroft.Finding', x: 680, y: 215, w: 260, cols: [{ name: 'FindingKey', key: 'PK' }, { name: 'PublicId', key: 'UK' }, { name: 'MonitorRuleVersionKey', key: 'FK' }, { name: 'DedupeSignature' }, { name: 'StateCode' }, { name: 'SeverityCode' }, { name: 'PropertyKey', key: 'FK' }] },
      { id: 'evidence', table: 'mycroft.FindingEvidence', x: 20, y: 440, w: 280, cols: [{ name: 'FindingEvidenceKey', key: 'PK' }, { name: 'FindingKey', key: 'FK' }, { name: 'ActualValue' }, { name: 'ThresholdValue' }, { name: 'AsOfUtc' }] },
      { id: 'history', table: 'mycroft.FindingHistory', x: 340, y: 440, w: 280, cols: [{ name: 'FindingHistoryKey', key: 'PK' }, { name: 'FindingKey', key: 'FK' }, { name: 'FromStateCode' }, { name: 'ToStateCode' }] },
      { id: 'audience', table: 'mycroft.FindingAudience', x: 660, y: 440, w: 280, cols: [{ name: 'FindingAudienceKey', key: 'PK' }, { name: 'FindingKey', key: 'FK' }, { name: 'AppUserKey', key: 'FK' }, { name: 'AudienceClassCode' }] },
    ],
    relations: [
      { from: 'source', to: 'inbox', label: 'SourceKey' },
      { from: 'inbox', to: 'queue', label: 'the planner queues checks', dashed: true },
      { from: 'rule', to: 'version', label: 'MonitorRuleKey' },
      { from: 'version', to: 'queue', label: 'MonitorRuleVersionKey' },
      { from: 'version', to: 'finding', label: 'MonitorRuleVersionKey' },
      { from: 'finding', to: 'evidence', label: 'FindingKey' },
      { from: 'finding', to: 'history', label: 'FindingKey' },
      { from: 'finding', to: 'audience', label: 'FindingKey' },
    ],
    reading: ['A source is one watched table. The inbox is idempotent: the same change arriving twice is stored once.', 'A rule has numbered versions, and a finding records which version raised it, so a result can always be explained by the rule as it was.', 'One finding per condition (the dedupe signature). Evidence, history and audience are separate tables, so history is only ever added to.'],
  },
  {
    id: 'identity', title: 'Who is this person to us?', lead: 'One person table serves every app. What a person may do is a relationship (a guarantor of this resident, a technician at this vendor, a partner at this university), with dates, and a relationship is created by an invitation or a grant, never by a label.',
    width: 960, height: 520,
    entities: [
      { id: 'user', table: 'app.AppUser', x: 20, y: 20, w: 250, cols: [{ name: 'AppUserKey', key: 'PK' }, { name: 'PublicId', key: 'UK' }, { name: 'AccessDomainCode' }] },
      { id: 'relationship', table: 'app.Relationship', x: 350, y: 20, w: 270, cols: [{ name: 'RelationshipKey', key: 'PK' }, { name: 'PublicId', key: 'UK' }, { name: 'AppUserKey', key: 'FK' }, { name: 'ProductCode' }, { name: 'RelationshipCode' }, { name: 'OrganizationKey', key: 'FK' }, { name: 'ResidentProfileKey', key: 'FK' }, { name: 'StartUtc' }, { name: 'EndUtc' }] },
      { id: 'org', table: 'app.Organization', x: 700, y: 20, w: 240, cols: [{ name: 'OrganizationKey', key: 'PK' }, { name: 'PublicId', key: 'UK' }, { name: 'OrganizationTypeCode' }, { name: 'OrganizationName', key: 'UK' }, { name: 'StatusCode' }] },
      { id: 'resident', table: 'app.ResidentProfile', x: 350, y: 270, w: 270, cols: [{ name: 'ResidentProfileKey', key: 'PK' }, { name: 'AppUserKey', key: 'UK' }, { name: 'ResidentAccountKey' }, { name: 'LeaseStartDate' }, { name: 'MoveInDate' }] },
      { id: 'invitation', table: 'app.Invitation', x: 20, y: 250, w: 250, cols: [{ name: 'InvitationKey', key: 'PK' }, { name: 'PublicId', key: 'UK' }, { name: 'ProductCode' }, { name: 'RelationshipCode' }, { name: 'InviteeEmail' }, { name: 'OrganizationKey', key: 'FK' }, { name: 'ResidentProfileKey', key: 'FK' }, { name: 'TokenHash', key: 'UK' }, { name: 'ExpiresAtUtc' }, { name: 'StatusCode' }, { name: 'CreatedByUserKey', key: 'FK' }] },
      { id: 'consent', table: 'app.ConsentGrant', x: 700, y: 250, w: 240, cols: [{ name: 'ConsentGrantKey', key: 'PK' }, { name: 'GrantorUserKey', key: 'FK' }, { name: 'GranteeUserKey', key: 'FK' }, { name: 'TopicCode' }, { name: 'StatusCode' }] },
    ],
    relations: [
      { from: 'user', to: 'relationship', label: 'AppUserKey' },
      { from: 'org', to: 'relationship', label: 'OrganizationKey' },
      { from: 'resident', to: 'relationship', label: 'ResidentProfileKey' },
      { from: 'org', to: 'invitation', label: 'OrganizationKey' },
      { from: 'resident', to: 'invitation', label: 'ResidentProfileKey' },
      { from: 'user', to: 'consent', label: 'GrantorUserKey' },
    ],
    reading: ['A person has one access domain, and may hold several relationships. A guarantor and a payer are different relationships to the same resident, and each shows only what its own kind allows.', 'A relationship points at an organisation (a vendor company or a university) or at a resident, or both, and has a start and an end date, so history is kept and an ended relationship stops working at once.', 'An invitation holds only a hash of its link token, never the token. It expires, and accepting it creates the relationship.', 'A consent grant lets one person share one named topic (move-in status or move-in logistics) with another, can be revoked, and can never be granted to oneself.'],
  },
  {
    id: 'connect', title: 'A partner’s view of an agreement', lead: 'A university or partnership representative sees only what an agreement entitles their role to. Everything they see is a frozen, approved package, short comments, or evidence recorded as a title and a reference code.',
    width: 960, height: 580,
    entities: [
      { id: 'org', table: 'app.Organization', x: 20, y: 20, w: 230, cols: [{ name: 'OrganizationKey', key: 'PK' }, { name: 'PublicId', key: 'UK' }, { name: 'OrganizationName', key: 'UK' }] },
      { id: 'agreement', table: 'app.ConnectAgreement', x: 330, y: 20, w: 290, cols: [{ name: 'ConnectAgreementKey', key: 'PK' }, { name: 'PublicId', key: 'UK' }, { name: 'OrganizationKey', key: 'FK' }, { name: 'PartnershipAgreementKey', key: 'FK' }, { name: 'StatusCode' }, { name: 'AggregationLevelCode' }, { name: 'NextReviewDate' }] },
      { id: 'pa', table: 'dw.FactPartnershipAgreement', x: 700, y: 20, w: 240, cols: [{ name: 'PartnershipAgreementKey', key: 'PK' }] },
      { id: 'entitlement', table: 'app.ConnectEntitlement', x: 20, y: 230, w: 250, cols: [{ name: 'ConnectEntitlementKey', key: 'PK' }, { name: 'ConnectAgreementKey', key: 'FK' }, { name: 'DataProductCode' }, { name: 'ActionCode' }] },
      { id: 'package', table: 'app.ConnectPackage', x: 330, y: 230, w: 290, cols: [{ name: 'ConnectPackageKey', key: 'PK' }, { name: 'PublicId', key: 'UK' }, { name: 'ConnectAgreementKey', key: 'FK' }, { name: 'StatusCode' }, { name: 'AsOfDate' }, { name: 'CreatedByUserKey', key: 'FK' }, { name: 'DecidedByUserKey', key: 'FK' }] },
      { id: 'measure', table: 'app.ConnectPackageMeasure', x: 700, y: 230, w: 240, cols: [{ name: 'ConnectPackageMeasureKey', key: 'PK' }, { name: 'ConnectPackageKey', key: 'FK' }, { name: 'MeasureCode' }, { name: 'ValueNumber' }, { name: 'HiddenReasonCode' }] },
      { id: 'evidence', table: 'app.ConnectEvidence', x: 20, y: 430, w: 250, cols: [{ name: 'ConnectEvidenceKey', key: 'PK' }, { name: 'ConnectAgreementKey', key: 'FK' }, { name: 'ObligationCode' }, { name: 'ReferenceCode' }, { name: 'StatusCode' }] },
      { id: 'comment', table: 'app.ConnectComment', x: 330, y: 440, w: 290, cols: [{ name: 'ConnectCommentKey', key: 'PK' }, { name: 'ConnectPackageKey', key: 'FK' }, { name: 'SideCode' }, { name: 'ReplyToCommentKey', key: 'FK' }, { name: 'NoteText' }] },
      { id: 'access', table: 'app.ConnectAccessEvent', x: 700, y: 430, w: 240, cols: [{ name: 'ConnectAccessEventKey', key: 'PK' }, { name: 'ConnectAgreementKey', key: 'FK' }, { name: 'RoleCode' }, { name: 'KindCode' }, { name: 'OccurredAtUtc' }] },
    ],
    relations: [
      { from: 'org', to: 'agreement', label: 'OrganizationKey' },
      { from: 'pa', to: 'agreement', label: 'PartnershipAgreementKey' },
      { from: 'agreement', to: 'entitlement', label: 'ConnectAgreementKey' },
      { from: 'agreement', to: 'package', label: 'ConnectAgreementKey' },
      { from: 'package', to: 'measure', label: 'ConnectPackageKey' },
      { from: 'agreement', to: 'evidence', label: 'ConnectAgreementKey' },
      { from: 'package', to: 'comment', label: 'ConnectPackageKey' },
      { from: 'agreement', to: 'access', label: 'ConnectAgreementKey' },
    ],
    reading: ['An agreement joins a partner organisation to a partnership agreement the property team already manages. Its entitlements say which data products (summary, scorecard, packages, obligations, evidence room, links, emergency relay) a role may view, comment on or submit evidence to.', 'A package measure holds a value or a reason it is hidden, never both: a count of fewer than five beds is suppressed, and a figure with no data is NO_DATA, never zero. A CHECK constraint enforces it.', 'A comment is either a partner’s, which replies to nothing, or Campus staff’s, which must reply to a partner’s comment. Another CHECK enforces that, so each partner comment is answered once.', 'Opening the evidence room and adding a comment are recorded by partner role and time, never by what was read. Evidence is a title and a reference code, never a link or a file.'],
  },
]

/* ============================== Overview ============================== */

export const OVERVIEW_FIGURES: readonly Fig[] = [
  { value: '576', label: 'SQL tables', note: 'in eight schemas, plus a semantic layer of views and functions' },
  { value: '11', label: 'apps', note: 'six working and five proposed, on one platform' },
  { value: '12', label: 'access domains', note: 'so each audience can reach only its own endpoints' },
  { value: '1,043', label: 'foreign keys', note: 'every one a BIGINT pointing at a BIGINT' },
  { value: '1,102', label: 'API operations', note: 'one OpenAPI 3.1 contract' },
  { value: '120', label: 'screens', note: 'each loaded only when opened' },
  { value: '49', label: 'feature areas', note: 'one folder each in the web app' },
  { value: '16', label: 'role workspaces', note: 'each with its own Home' },
  { value: '2,150', label: 'automated .NET tests', note: 'plus 368 web test files' },
  { value: '115,296', label: 'lines of C#', note: 'hand-written SQL, no ORM' },
  { value: '101,000', label: 'lines of hand-written TypeScript', note: 'plain CSS, no framework' },
  { value: '55', label: 'chart views', note: 'our own SVG, no charting library' },
  { value: '54', label: 'tools', note: 'calculators that start from the page you are on' },
  { value: '3', label: 'themes', note: 'light, dark and high contrast' },
]

export const TECH_ROWS: DetailTable = {
  caption: 'The technology, and the reason for each choice',
  head: ['Layer', 'What we use', 'Why'],
  rows: [
    ['Database', 'SQL Server 2022, compatibility level 160', 'Strong constraints, inline table functions the optimiser can see through, filtered indexes and triggers for the rules that must never be broken.'],
    ['Data access', 'Dapper with hand-written, parameterised SQL', 'Every query can be read, reviewed and tuned. There is no generated SQL and no way to build a query from a string a person typed.'],
    ['Back end', 'C# on ASP.NET Core (.NET 9), minimal endpoints', 'Small, fast, typed. Each area is one endpoint file, one service, one store.'],
    ['Contract', 'OpenAPI 3.1 file, checked against the code', 'The front end’s types are generated from it, and a check fails if the file and the endpoints disagree.'],
    ['Front end', 'React, TypeScript and Vite, with plain CSS', 'No CSS framework to fight and no runtime styling cost. Pure logic sits in plain TypeScript modules that run under test with no browser.'],
    ['Installable app', 'A progressive web app', 'One code base installs on a phone, a tablet or a desktop. The service worker keeps the app’s shell and never a single API response.'],
    ['Live updates', 'SignalR hints plus a durable change cursor', 'A hint says “something changed”. The data itself is always fetched through the normal, scoped API.'],
    ['Intelligence', 'Deterministic rules, with Claude only around them', 'Rules decide. A model may explain or draft, never decide, and everything still works with no model at all.'],
    ['Sign-in', 'PBKDF2 password hashes, short-lived JWT, rotating refresh cookie', 'Standard, auditable, and entirely inside the API.'],
  ],
}

export const REQUEST_STEPS: readonly Tile[] = [
  { title: 'You open a screen', text: 'The router loads that screen’s code on demand. A typed hook asks the API for the screen’s data.' },
  { title: 'The request is stamped', text: 'The API gives it a correlation id, starts a timer, adds security headers and checks you have a valid short-lived token.' },
  { title: 'Permission is checked', text: 'The endpoint names the permission it needs. If you do not hold it, the answer is a plain refusal, and nothing about the data is revealed.' },
  { title: 'Your scope is applied inside SQL', text: 'The query joins an inline function that lists only the properties you may see. Rows outside your scope are never read, so they can never leak.' },
  { title: 'Counts come from the semantic layer', text: 'Views and functions return sums and counts. They do no averaging of averages.' },
  { title: 'Ratios are worked out once, in C#', text: 'A ratio is a ratio of sums, computed in one place. A ratio with no denominator is “unavailable”, never zero.' },
  { title: 'The answer says how far to trust it', text: 'Every response carries its as-of date, freshness and quality, and the identifiers in it are public GUIDs only.' },
  { title: 'The screen draws it', text: 'React presents the figures. It never calculates a measure, so two screens cannot disagree.' },
]

export const RULES: readonly Tile[] = [
  { title: 'BIGINT inside, GUID outside', text: 'Every key in the database is a BIGINT. Anything a client can address also has a random GUID. The internal number never appears in a route, a response, a log or a browser.' },
  { title: 'One definition of every number', text: 'Measures are defined once in a dictionary and calculated once on the server. The web app only draws them.' },
  { title: 'Scope is enforced where the data lives', text: 'Access is applied in SQL, not filtered afterwards. A route guard in the browser is a convenience, never the lock.' },
  { title: 'A thin client', text: 'The browser keeps no business data of its own: no mock API, no copy of the database, and no API response in any cache.' },
  { title: 'Intelligence stays in bounds', text: 'Winston has a short list of fixed, read-only tools with enumerated arguments. No raw SQL from a person or a model, ever.' },
  { title: 'History is only added to', text: 'A published forecast, a finding’s history and the audit trail cannot be edited. Triggers refuse it.' },
]

export const READING_PATHS: readonly { audience: string; text: string }[] = [
  { audience: 'If you have two minutes', text: 'Read the picture and the numbers on this page.' },
  { audience: 'If you design or review data', text: 'Open Database, then Keys and Normalisation.' },
  { audience: 'If you integrate or build on it', text: 'Open API, then Areas and Swagger. The contract is live.' },
  { audience: 'If you care how it feels to use', text: 'Open UX, then Layout and Navigation.' },
]

/* ============================== Database ============================== */

export const DB_FIGURES: readonly Fig[] = [
  { value: '576', label: 'tables' },
  { value: '9', label: 'schemas', note: 'plus two simulation schemas on a demonstration database' },
  { value: '1,043', label: 'foreign keys' },
  { value: '547', label: 'unique constraints' },
  { value: '665', label: 'CHECK constraints' },
  { value: '496', label: 'DEFAULT constraints' },
  { value: '413', label: 'explicit indexes', note: 'covering, filtered and unique' },
  { value: '69', label: 'inline table functions', note: 'fifty-eight semantic, six for scope and routing' },
  { value: '6', label: 'semantic views' },
  { value: '3', label: 'immutability triggers' },
  { value: '168', label: 'tables with a public GUID' },
  { value: '121', label: 'seed scripts', note: 'one synthetic enterprise behind the six working apps' },
]

export const KEY_RULES: DetailTable = {
  caption: 'The key rules, as the database enforces them',
  head: ['Rule', 'How it is done', 'Why it matters'],
  rows: [
    ['Every primary key is BIGINT', 'BIGINT IDENTITY PRIMARY KEY on every table', 'No overflow in a lifetime of rows, and a join is always a single integer comparison.'],
    ['Every foreign key is BIGINT', 'A named FOREIGN KEY constraint to the parent’s BIGINT key', 'The database refuses an orphan, and the ER diagram is real, not drawn from memory.'],
    ['A public GUID where the API names a row', 'PublicId UNIQUEIDENTIFIER DEFAULT NEWID() with its own unique constraint', 'A client can hold an id that reveals nothing: it is random, not sequential, and not a count of anything.'],
    ['A business code where people speak of a row', 'A unique code such as a property code or a lease code', 'People say “E001”, not a number. The code is unique but is never used as a join key.'],
    ['Internal keys never leave', 'Keys are resolved from a PublicId only inside the data layer, after authorisation', 'A guess at an id cannot reach a row you may not see. A GUID is never itself permission.'],
    ['Dates are keys too', 'DateKey is yyyymmdd as a BIGINT, with a CHECK that it equals the real date', 'Readable in a query and impossible to get wrong.'],
  ],
}

export const NORMAL_ROWS: DetailTable = {
  caption: 'Normalisation: where we normalise, where we do not, and why',
  head: ['Area', 'Shape', 'Reason'],
  rows: [
    ['Warehouse (dw)', 'Dimensional: dimensions and facts, with bridges for many-to-many', 'Reporting reads far more than it writes. A fact stays narrow and additive, and every dimension is stored once.'],
    ['Application (app)', 'Third normal form: one fact in one place, with tables for each repeating group', 'People change these rows all day. One place to update means no row can contradict another.'],
    ['Reference (ref)', 'Small lookup tables', 'A currency or a status is defined once and pointed at.'],
    ['Status and type values', 'A CHECK constraint with the allowed codes, where the set is closed', 'Cheap to read, impossible to misspell, and the allowed values are visible in the schema.'],
    ['Effective-dated relationships', 'A bridge row with a start date and an optional end date', 'A property’s manager or owner changes. History is kept, and “as of a date” is a plain predicate.'],
    ['Semantic views and functions', 'Deliberately denormalised', 'A screen asks one business question and gets a flat answer. The join knowledge lives in one place.'],
    ['Never stored', 'Ratios, percentages and anything that is a function of other stored numbers', 'A stored ratio goes stale and cannot be re-added. Counts and amounts are stored; ratios are computed from sums.'],
  ],
}

export const CONSTRAINT_ROWS: DetailTable = {
  caption: 'The kinds of constraint, and an example of each',
  head: ['Kind', 'Count', 'Example from the schema'],
  rows: [
    ['PRIMARY KEY', '576', 'LeaseKey BIGINT IDENTITY PRIMARY KEY'],
    ['FOREIGN KEY', '1,043', 'FK_Lease_Property: a lease must belong to a real property'],
    ['UNIQUE', '547', 'UQ_FactPace_Grain: one pace row per property, term and day'],
    ['CHECK', '665', 'CK_Lease_Amounts: rent and concessions are never negative, a lease has at least one bed'],
    ['DEFAULT', '496', 'CreatedAtUtc defaults to SYSUTCDATETIME(); IsSynthetic defaults to 1'],
    ['Filtered unique index', '37', 'UX_PropertyLifecycleState_Open: one open lifecycle row per property'],
    ['Trigger', '3', 'A published forecast, a frozen page snapshot and a role’s access domain cannot be changed or mixed'],
  ],
}

export const NAMING_ROWS: DetailTable = {
  caption: 'Names say what a thing is',
  head: ['Prefix', 'Means', 'Example'],
  rows: [
    ['Dim', 'A dimension: a thing you slice by', 'dw.DimProperty'],
    ['Fact', 'A measured event or snapshot', 'dw.FactLeaseAgreement'],
    ['Bridge', 'A many-to-many link, usually effective-dated', 'dw.BridgePropertyManagement'],
    ['PK_ (implicit), UQ_', 'A primary or unique key', 'UQ_DimRegion_PublicId'],
    ['FK_', 'A foreign key', 'FK_Lease_Property'],
    ['CK_', 'A CHECK constraint', 'CK_FactLease_Status'],
    ['IX_ / UX_', 'An index, or a unique one', 'IX_DimProperty_RegionMarket'],
    ['fn / vw', 'An inline function, or a view', 'sem.fnLeasingPaceAsOf, sem.vwPropertyDirectory'],
    ['trg', 'A trigger', 'app.trgForecastVersionImmutable'],
  ],
}

export const FUNCTION_FAMILIES: DetailTable = {
  caption: 'The forty-seven inline functions, by family',
  head: ['Family', 'Examples', 'Answers'],
  rows: [
    ['Scope', 'app.fnAllowedProperty, fnAllowedProject, fnAllowedAgreement, fnAllowedVehicle', 'Which properties, projects, agreements or ownership vehicles may this person see right now?'],
    ['Routing', 'app.fnDutyCandidates', 'Who is in line to own a duty at a property, among those who can see it?'],
    ['Occupancy and inventory', 'sem.fnOccupancyInventoryAsOf, fnOccupancyTrend, fnInventoryUtilization, fnExpectedVacancy', 'How many beds, how many leased, as of a date?'],
    ['Leasing', 'sem.fnLeasingPaceAsOf, fnLeasingPaceCurve, fnLeasingFunnel, fnLeaseCancellationCohort, fnLeadResponse', 'How is leasing pace, and where do applicants drop out?'],
    ['Renewals and rent', 'sem.fnRenewalCohorts, fnLeaseRent', 'Who renewed, at what rent?'],
    ['Finance', 'sem.fnFinanceActuals, fnFinanceBudget, fnFinanceForecast, fnReceivablesAsOf, fnExpenseControl', 'What was earned and spent, against what plan?'],
    ['Operations', 'sem.fnWorkOrderBacklog, fnWorkOrderCompletions, fnUnitTurns, fnTurnCycleDays, fnTurnReadiness, fnVendorSpend', 'How big is the backlog, how long do turns take?'],
    ['Development, asset, partners', 'sem.fnCapitalProjects, fnProjectMilestones, fnUnderwritingNoi, fnDebtService, fnPartnershipObligations, fnOwnershipPosition, fnLegalObligations', 'Where are projects, returns, obligations and ownership?'],
    ['Marketing', 'sem.fnMarketingChannels, fnLeadToLease', 'Which channels turn into leases?'],
    ['Resident', 'app.fnResidentSelf', 'A resident may see only their own record.'],
  ],
}

export const SECURITY_DB: readonly Tile[] = [
  { title: 'Three database roles', text: 'ci_api reads the warehouse and writes only the application tables it needs; ci_etl loads data and cannot touch the app or audit schemas; ci_migrator changes structure and is used only when applying a numbered script.' },
  { title: 'The API cannot change facts', text: 'Warehouse facts and dimensions are read-only to the API. People’s changes are overlays in app tables (a triage note on a work order, for instance), so the data of record is never quietly altered.' },
  { title: 'Immutable by trigger', text: 'A published forecast version, a frozen page snapshot and a role’s access domain are protected by triggers that refuse the change, whatever the caller.' },
  { title: 'One audit table', text: 'Every state change writes an audit event with the actor, the resource’s public id, the outcome and the request’s correlation id.' },
  { title: 'Safe to re-run, safe to reset', text: 'The schema script is re-runnable: anything that exists is left alone. A reset script drops only the objects the schema creates, by name, and refuses to run in the wrong database.' },
  { title: 'The database is never created by a script', text: 'The scripts assume an existing, empty CampusInsights database. They cannot create or drop one.' },
]

export const LIFECYCLE: readonly Tile[] = [
  { title: 'Prospect', text: 'dw.FactProspect: a lead arrives from a source on a date.' },
  { title: 'Application', text: 'dw.FactApplication and dw.FactApplicationStageEvent: the application moves through stages, and every move is a dated event.' },
  { title: 'Lease', text: 'dw.FactLeaseAgreement, with dw.BridgeLeaseSpaceAllocation naming which beds it holds and dw.FactLeaseChargeSchedule its charges.' },
  { title: 'Events', text: 'dw.FactLeaseEvent and dw.FactRenewalEvent record cancellations, terminations and renewals as they happen.' },
  { title: 'Daily pace', text: 'dw.FactLeasingPaceSnapshot rolls the day up: leads, applications, gross, cancelled and net leased beds.' },
  { title: 'Occupancy', text: 'dw.FactPropertyOperatingSnapshot holds the occupancy picture, and dw.DimBed gives the physical inventory it is counted against.' },
  { title: 'Money', text: 'dw.FactFinancialTransaction posts to dw.DimAccount; dw.AccountMapping and dw.FactBudgetLine let the semantic layer say what is actual and what was planned.' },
  { title: 'The answer', text: 'sem.fnLeasingPaceAsOf and its relatives turn those rows into sums. C# turns the sums into the ratio you see on screen.' },
]

/* ============================== API ============================== */

export const API_FIGURES: readonly Fig[] = [
  { value: '1,102', label: 'operations', note: 'in one OpenAPI 3.1 file' },
  { value: '488', label: 'reads (GET)' },
  { value: '482', label: 'creates and actions (POST)' },
  { value: '132', label: 'changes and removals', note: 'PUT, PATCH, DELETE' },
  { value: '122', label: 'endpoint files', note: 'one per area' },
  { value: '1,793', label: 'contract schemas' },
  { value: '1007', label: 'C# files' },
  { value: '2,150', label: 'automated tests' },
  { value: '12', label: 'access domains', note: 'one per audience' },
]

/** The API areas. An operation belongs to the area whose prefix its path starts with (after /api/v1/). The counts are checked against the OpenAPI file. */
export interface ApiArea { name: string; text: string; permission: string; prefixes: readonly string[]; count: number }

export const API_AREAS: readonly ApiArea[] = [
  { name: 'DataScope', text: 'Self-service exploration: the datasets a person may open and the analysis they ask for, built from registry codes and limited to their own properties.', permission: 'DATASCOPE.USE and the dataset’s own permission', prefixes: ['datascope'], count: 18 },
  { name: 'Measures', text: 'Leasing, occupancy, finance, renewals, receivables, marketing, facilities, expenses, vendors and the KPI page. Every figure arrives with its definition, as-of date, freshness and quality.', permission: 'The measure’s own read permission, plus scope', prefixes: ['analytics', 'kpis', 'metric-definitions', 'recommendations'], count: 45 },
  { name: 'Dashboards', text: 'One composed page per role: executive, regional, property, leasing, finance, facilities, marketing, development, partnerships, investor, legal, procurement, asset, platform and more.', permission: 'The dashboard’s own read permission', prefixes: ['dashboards'], count: 61 },
  { name: 'Worklists and reviews', text: 'Pricing, resident collections, unit turns, maintenance, resident communications, the review pages and the calculating tools.', permission: 'Per area', prefixes: ['reviews', 'tools', 'pricing', 'collections', 'turns', 'maintenance', 'resident-comms'], count: 35 },
  { name: 'Work', text: 'Exceptions, actions, comments, approvals, follows, decisions, follow-through, outcome checks, who answers for what and work passed to another team, cases, blockers and questions on figures, incidents and resident notices, what is coming in the next 90 days, knock-on alerts and heads-ups, operating cycles and write-once commentary, place pages, announcements, planners that propose a schedule or choice, where work waits by step and team, what came of each finding, the day board and what staff publish to vendors, universities and owners.', permission: 'Scope applied in SQL', prefixes: ['publications', 'owner', 'decision-requests', 'places', 'announcements', 'day', 'actions', 'exceptions', 'approvals', 'notifications', 'follows', 'decisions', 'responsibilities', 'duty-handoffs', 'threads', 'cases', 'blockers', 'figure-questions', 'early-warning', 'heads-ups', 'cycles', 'cycle-templates', 'commentary', 'incidents', 'resident-notices', 'field-checks', 'handovers', 'knowledge', 'case-templates', 'roll-outs', 'planners', 'process-time', 'value-record', 'season', 'predictions', 'automations'], count: 208 },
  { name: 'Teamwork and sharing', text: 'Saved views and shares, page collections, meeting packs, notes and replies, frozen snapshots.', permission: 'Owner and approved recipients only', prefixes: ['shares', 'page-collections', 'meeting-packs', 'annotations', 'snapshots', 'saved-views'], count: 36 },
  { name: 'Reports and exports', text: 'Report definitions, approval, recipients, table exports, background export jobs and downloads.', permission: 'REPORTS.EXPORT plus the page’s own permission', prefixes: ['reports', 'report-recipients', 'exports', 'jobs'], count: 26 },
  { name: 'Forecasts and planning', text: 'Baseline forecasts, versions with a review and publish lifecycle, scenarios, accuracy, and the dates calendar.', permission: 'FORECAST.MANAGE, FORECAST.PUBLISH', prefixes: ['forecasts', 'calendar'], count: 15 },
  { name: 'Portfolio, development and partners', text: 'Properties and their structure, assets, capital projects and stage gates, partnership agreements, packs, issues and commitments, and one page for each property, building, unit, lease, vendor, piece of equipment, project, campus and deal.', permission: 'Grants of their own type', prefixes: ['properties', 'assets', 'development', 'partnerships', 'records'], count: 33 },
  { name: 'Winston', text: 'Ask, the briefing, proposals that preview before they change anything, starters, and the page catalogue.', permission: 'AI.USE to ask; any signed-in person to read the catalogue', prefixes: ['ai', 'winston'], count: 7 },
  { name: 'Mycroft and data operations', text: 'Findings, the change feed, data health, dataset refreshes, pipeline runs, the Simulator, the administrator’s console, the simulated Slack integration and the in-app demonstration reset.', permission: 'MYCROFT.READ, ADMIN.DATA and more', prefixes: ['mycroft', 'ops', 'admin', 'demo', 'integrations'], count: 96 },
  { name: 'Governance and access', text: 'Access delegation and review, assumptions, glossary, lineage, integration contracts, service notices.', permission: 'ADMIN.ACCESS, ADMIN.DATA', prefixes: ['access', 'governance', 'service-notices'], count: 13 },
  { name: 'Campus Leasing', text: 'Public pages open to anyone: published properties, availability and rent with the date they were checked, approved answers to common questions, a hand-off of a question to a person, staffed tours that can be moved or cancelled by reference, and a lead form with consent, a simulated bot check and a duplicate rule. Behind sign-in: a verified prospect’s saved places and notes, tours, contact and marketing choices and hand-off to the application, and an applicant’s own workspace with a checklist, sample documents, status, questions, fees and signatures, and a co-applicant’s or guarantor’s own part, joined by an invitation link, and family sharing with a supporter’s own read-only pages. For the property team: the prospect funnel and the work it creates. For Campus Leasing’s own staff: a sign-in that returns their role and assigned properties, and a consultant’s lead desk with one lead per person, a rule-based queue, ownership, recorded contacts that are never sent, tours, hand-offs and their own measures, and a tour coordinator’s day with check-in, readiness, outcomes, a simulated self-guided credential and a close-out, and a leasing manager’s funnel, coverage, response, capacity, offer policy, peer and finding reviews with recovery plans and a rules-based weekly brief, and a marketing manager’s listing words, campaigns, landing pages, lead counts, simulated spend and sends and a signed-off pack, with a second person publishing.', permission: 'Public pages open to anyone; LEASING.USE for a prospect’s own pages; LEASING.READ and LEASING.MANAGE for the property team; LEASINGTEAM.USE for Campus Leasing staff , LEASINGTEAM.LEADS for the consultant’s lead desk LEASINGTEAM.TOURS for the tour day LEASINGTEAM.MANAGE for the leasing manager and LEASINGTEAM.MARKETING for the marketing manager', prefixes: ['leasing'], count: 146 },
  { name: 'Campus Living', text: 'The resident side, always about the signed-in resident’s own record: lease phase and touchpoints, move-in readiness, arrival and inspection, the daily routine (balance, repair requests, parcels, guest passes, amenity booking and waitlist, parcel problems, repair follow-ups, event interests), family access (who helps, what they see, until when, and who has looked), the household (roommate introductions, agreement, chore rota, packing list, bill split) community life at their own property (events, announcements, a moderated board, clubs), renewal, move-out and a download of their own data. A roommate and the community’s own staff (assistant, manager, front desk) sign in with their own role; their roommate pages work (only what the household shares); the front desk pages work for the front desk coordinator, the community assistant pages for the assistant and the manager pages for the community manager.', permission: 'LIVING.USE, residents only; HOUSEHOLD.USE for a roommate; LIVINGTEAM.USE for Campus Living staff, LIVINGDESK.USE for the front desk, LIVINGASSIST.USE for the community assistant and LIVINGMANAGE.USE for the community manager', prefixes: ['living'], count: 192 },
  { name: 'Campus Family', text: 'Invitation by link (review and accept, then offer, support view and revoke for staff), the guarantor task centre (tasks, a simulated signing hand-off, proof of insurance), charges with a simulated payment hand-off that records a reference and never an amount or a card, move-in support with building notices, and the person’s own notification choices, a supporter’s view of what the resident shares, and a move-in delegate’s appointment and pass, tasks, simulated pickup by task code and delay reports, and a guarantor’s matched obligation with its dated changes, history, receipts and questions, and an authorized payer’s authority, payment history and export, simulated declines, autopay record, reminders and payment cases. An emergency contact sees emergency notices and confirms their own contact number.', permission: 'FAMILY.USE for the person’s own pages; the invitation link is open; offering, support and revoking need ADMIN.ACCESS', prefixes: ['family'], count: 59 },
  { name: 'Campus Crew', text: 'The vendor’s own company (state, approved properties, roster and compliance documents), the work queue (accept, decline with a reason, assign a worker, ask the property team a question), the work on site (arrival, checklist, hours and materials, sample pictures, exceptions, hand-over), turn crews (a crew lead’s batch of one floor in one phase), performance, the property team’s review of finished jobs (accept, send back for rework, reject) and, for the platform administrator, the vendor directory with suspend and reinstate.', permission: 'CREW.USE for a vendor’s own company; OPERATIONS.READ for the property side; ADMIN.ACCESS for the directory', prefixes: ['crew', 'facilities'], count: 29 },
  { name: 'Campus Connect', text: 'A partner’s own agreements, what each permits for their role and a property summary in which a count of fewer than five beds is never shown; the agreed scorecard and approved reporting packages; the obligations register with evidence (a title and a reference code, never a link or a file); resource links and relayed emergency notices; and the evidence room with short comments that Campus staff answer once. For staff: packages that a second person approves, evidence review, comment replies, and an audit of which partner role opened what, never what was read.', permission: 'CONNECT.USE for a partner’s own agreements; PARTNER.READ with an agreement grant, and REPORTS.APPROVE to decide a package, for staff', prefixes: ['connect'], count: 31 },
  { name: 'Identity and reference', text: 'Sign-in, refresh, who am I, my workspace and navigation, filters, regions, markets, campuses, universities, academic terms, search and health. Staff also keep their own inbox (needs me, waiting on others, coming up, for information) and their cover while away here, and the cursor that lists what changed for the person signed in, behind the live hub.', permission: 'Any signed-in person (sign-in and health are open); the inbox and cover need PORTFOLIO.READ', prefixes: ['auth', 'me', 'workspace', 'navigation', 'filters', 'regions', 'markets', 'universities', 'campuses', 'academic-years', 'academic-terms', 'search', 'health'], count: 33 },
  { name: 'Notices and choices', text: 'A person’s own notice choices, quiet hours and mutes, who was told about a record (never the message text), process measures of how work moves, connecting your own account to the simulated Slack, sharing a record to one of its channels after a preview, and the channels shared with a vendor or a university partner.', permission: 'PORTFOLIO.READ; RESPONSIBILITY.MANAGE for the measures; any staff account for its own Slack link; the record’s own read rule to share it', prefixes: ['communications'], count: 19 },
]

export const PIPELINE: readonly Tile[] = [
  { title: 'Correlation', text: 'Takes a valid inbound id or makes one. It is echoed in the response, every error and the audit row.' },
  { title: 'Timing', text: 'Counts and times each route, in memory, for the operations page.' },
  { title: 'Security headers', text: 'No sniffing, no referrer, no framing except the documentation, and no caching of API responses.' },
  { title: 'Error handling', text: 'Any failure becomes a ProblemDetails body with a stable code and the correlation id. A stack trace never leaves.' },
  { title: 'CORS', text: 'Only the configured origins, with credentials, for the refresh cookie.' },
  { title: 'Maintenance gate', text: 'During a demonstration reset every request is answered 503, except health.' },
  { title: 'Authentication', text: 'A short-lived JWT bearer token. Secure by default: an endpoint with no policy still needs a signed-in person.' },
  { title: 'Rate limiting', text: 'A global per-person limit, and a tighter per-address limit on sign-in.' },
  { title: 'Permission filter', text: 'The endpoint’s named permissions must all be held. Residents reach only resident endpoints, and staff never reach those.' },
  { title: 'Endpoint, then service, then store', text: 'The endpoint validates and shapes. The service applies the rules. The store runs one hand-written SQL statement.' },
]

export const LAYERS: DetailTable = {
  caption: 'How the server code is layered',
  head: ['Folder', 'What lives there', 'Rule'],
  rows: [
    ['Endpoints', 'One file per area: routes, parameters, the permission each route needs', 'No business logic. It maps a request to a service call and a result to a response.'],
    ['Contracts', 'The request and response shapes', 'Business codes and public ids only, by rule. A guard test checks that no internal key is exposed.'],
    ['Services', 'Orchestration: who is asking, what they may see, which stores and calculators to combine', 'Where who is asking is applied, before any data is read.'],
    ['Metrics', 'The metric registry and the calculators, with a few stores beside them', 'The calculators are pure: no database and no clock. Given sums, they return a result. Each has a hand-calculated fixture.'],
    ['Domain', 'Pure rules: lifecycles, approval, access, export rules, policy for Winston', 'No I/O at all, so each rule is a unit test.'],
    ['Data', 'The stores: one hand-written, parameterised statement per question', 'Dapper only. Scope is joined in SQL. Public ids are resolved here and nowhere else.'],
    ['Auth', 'Password hashing, token issue, refresh rotation, permission filter', 'Secrets come from user-secrets or the environment, never from source control.'],
    ['Mycroft', 'Capture, planner, evaluators, findings, simulator, live hints', 'Hosted workers with leases and heartbeats, safe to stop at any moment.'],
  ],
}

export const AUTH_STEPS: readonly Tile[] = [
  { title: 'Sign in', text: 'The API checks the password against a PBKDF2-HMAC-SHA512 hash with a 16-byte salt. Failed attempts are counted and an account locks for a while.' },
  { title: 'An access token', text: 'A short-lived JWT is returned in the response body and kept in the browser’s memory only, never in storage.' },
  { title: 'A refresh cookie', text: 'A rotating refresh token travels in an httpOnly cookie. Each use replaces it, so a stolen copy goes stale.' },
  { title: 'Every request', text: 'The bearer token names the person. Permissions and scope are read from the database for that person on that request, not trusted from the token.' },
  { title: 'Sign out', text: 'Sessions are invalidated server-side. Live connections close when the token expires or the person signs out.' },
]

export const ERROR_ROWS: DetailTable = {
  caption: 'Errors are predictable',
  head: ['Status', 'When', 'What the body says'],
  rows: [
    ['400 / 422', 'The request is malformed or breaks a rule', 'A ProblemDetails body with a stable error code and field-level detail.'],
    ['401', 'No valid token', 'Sign in again. The refresh cookie is tried first, quietly.'],
    ['403', 'Signed in, but the permission is missing', 'A plain refusal. It does not say whether the thing exists.'],
    ['404', 'Unknown, or outside your scope', 'The same answer for both, so a guess reveals nothing.'],
    ['409', 'The state does not allow it (already approved, wrong stage)', 'A code that names the rule.'],
    ['429', 'Too many requests', 'A ProblemDetails body and a retry hint.'],
    ['503', 'A demonstration reset is under way', 'Everything except health says so.'],
  ],
}

export const BACKGROUND: readonly Tile[] = [
  { title: 'Export job runner', text: 'A hosted service that runs queued exports under the recipient’s own access. A job stores the request, never the data, and a download checks access again.' },
  { title: 'Exception rule runner', text: 'Runs the exception rules every hour and records outcome checks for actions that asked to be watched.' },
  { title: 'Capture, planner and evaluator', text: 'Mycroft’s three stages, each with a lease, a heartbeat and back-off, and each pausable from the administrator’s console.' },
  { title: 'Simulated capture agent', text: 'On a demonstration database, advances the simulated change capture so changes made by the Simulator arrive as they would from SQL Server change data capture.' },
  { title: 'Hint worker and the hub', text: 'Reads the change feed and sends a hint through SignalR: a finding id and a fixed kind, never data. A durable cursor endpoint is the guarantee; the hub is only a nudge.' },
]

export const API_QUALITY: readonly string[] = [
  'The OpenAPI file and the endpoint code are compared by a check (npm run api:check): every operation needs an endpoint unless it is marked planned, and every endpoint needs an entry.',
  'The web app’s API types are generated from the same file (npm run api:gen), and a check fails if they are stale.',
  'A hand-calculated fixture exists for every metric, and a SQL fixture runs the same case against the database and rolls back.',
  'A guard test fails if any route, response or tool could carry an internal key.',
  'A test fails if a Winston tool takes free text, a query or a write path.',
  'A scripted load test and a backup-and-restore drill are part of the operations tooling.',
]

/* ============================== UX ============================== */

export const UX_FIGURES: readonly Fig[] = [
  { value: '11', label: 'apps', note: 'each with its own address, install and colour' },
  { value: '120', label: 'screens', note: 'each its own lazy chunk' },
  { value: '49', label: 'feature folders' },
  { value: '579', label: 'React component files' },
  { value: '721', label: 'TypeScript modules', note: 'most of them pure logic' },
  { value: '17', label: 'stylesheets', note: 'plain CSS' },
  { value: '3', label: 'themes', note: 'light, dark, high contrast' },
  { value: '5', label: 'colour areas' },
  { value: '4', label: 'layout steps', note: 'phone, tablet, desktop, wide' },
  { value: '18', label: 'owl poses' },
  { value: '55', label: 'chart views' },
  { value: '368', label: 'web test files' },
  { value: '67', label: 'guard tests', note: 'that read the whole source tree' },
]

export const BREAKPOINTS: DetailTable = {
  caption: 'What changes at each width',
  head: ['Width', 'Called', 'What the frame does'],
  rows: [
    ['Under 600px', 'Phone', 'A sticky top bar whose buttons are icons (each still named for a screen reader). The context bar is one chip that opens a sheet. The tab bar is fixed along the bottom, within thumb reach. Dialogs rise from the bottom edge as sheets.'],
    ['600px and up', 'Tablet', 'Wider gutters. The context bar becomes a row of chips: region or property, term, period, comparison and freshness. KPI cards widen to thirteen rem columns. Button labels return to the top bar.'],
    ['1024px and up', 'Desktop', 'The bottom tab bar becomes a fixed left rail, fourteen rem wide, with the logo at its head and a coloured edge on the open tab. The brand leaves the top bar. A Workbench pull tab (Tools in the other apps) appears on the right edge, and Tools or Winston can dock beside the page instead of covering it.'],
    ['1280px and up', 'Wide desktop', 'The docked panel widens from twenty to twenty-four rem.'],
    ['Any width', 'Container queries', 'A widget lays itself out by the width of the space it is given, not the window. The same chart works in a narrow dock, a half-page card or full screen.'],
    ['Any pointer', 'Touch and mouse', 'Coarse pointers get larger targets and no hover-only controls; fine pointers get hover, tooltips and keyboard shortcuts.'],
  ],
}

export const NAV_TILES: readonly Tile[] = [
  { title: 'The server decides the tabs', text: 'Each role’s tabs come from the API’s navigation rules. A tab you do not have does not exist for you, and the client never invents one. If the workspace cannot load, only Home and Me are shown, and a banner says why.' },
  { title: 'Five colour areas', text: 'Blue for Home, teal for performance, facilities and development, pink for work, gold for finance, analysis and partners, plum for Me, Mycroft and Winston. The active tab, the top-bar stripe and the page heading carry the colour, so you always know where you are.' },
  { title: 'Landing or detail', text: 'A tab’s landing page has no Back button. Every screen beneath it has one, in the same place.' },
  { title: 'Sections on a long page', text: 'A long dashboard is drawn under headed sections with a sticky jump bar, a collapse button on each heading and Sort sections. Order and collapsed state are remembered per person, and every section has a link you can share.' },
  { title: 'Command bar and search', text: 'Ctrl+K opens a command bar to go anywhere or do something. Search finds pages, actions, views and records you may see.' },
  { title: 'Tools and Winston share one slot', text: 'Alt+T opens the tool drawer; the Winston button opens the assistant. They share the right-hand slot, so one never hides the other. On desktop, Tools stays open as you move between pages.' },
  { title: 'Alerts and the bell', text: 'One bell, one Alerts page: what Mycroft found and what you have been asked to do, with snooze, dismiss and mute.' },
  { title: 'It remembers where you were', text: 'Scroll position is restored when you go back, focus moves to the page on every route change, and a polite announcement names the new page for screen-reader users.' },
]

export const PAGE_ANATOMY: readonly Tile[] = [
  { title: 'Page header', text: 'A title in the area’s colour, a Back button below the landing level, and the page’s actions on the right.' },
  { title: 'Context bar', text: 'The scope every number on the page is in: region or property, term, period, comparison and how fresh the data is. Change it once and the whole page follows.' },
  { title: 'Scorecard strip', text: 'KPI cards with a yardstick: the approved target, else the standard, else budget, else last year. The worst is shown first.' },
  { title: 'Widgets', text: 'Charts, tables, heat maps, funnels, queues. Every chart is our own SVG and offers only the views that read honestly for its data.' },
  { title: 'Insight card', text: 'Under a decision chart: what stands out, how significant it is, the evidence, an interpretation, a next step, who owns it, and the caveats. Never a cause, never a promise.' },
  { title: 'Tables', text: 'Reorder, hide, filter and sort columns, keep named views, export through the server, and ask Winston to set the table up. Every state is remembered per device.' },
  { title: 'Dialogs and sheets', text: 'One dialog pattern: it traps focus, closes on Escape, returns focus to where you were and rises as a sheet on a phone.' },
  { title: 'Honest states', text: 'Loading, empty, error, offline and “unavailable” each have their own wording. A figure that cannot be worked out says so; it is never drawn as zero.' },
]

export const DESIGN_ROWS: DetailTable = {
  caption: 'The design system',
  head: ['Part', 'What it is'],
  rows: [
    ['Tokens', 'Colour, spacing, radius, type scale, elevation and target size are CSS custom properties in one file, so a theme is a set of values, not a rewrite.'],
    ['Themes', 'Light, dark and a high-contrast variant of each, chosen by the person or by the device. A contrast test walks every declared colour pair in every theme.'],
    ['Type', 'Figtree, self-hosted. Text size is adjustable from Me, and layouts are written in relative units so they scale with it.'],
    ['Icons', 'One curated lucide set in one file. Every button with words has an icon to its left, and each icon has its own small movement, switched off by Reduce motion.'],
    ['Owl poses', 'Eighteen WebP poses of the mascot, each listed with when it suits, with a test that keeps the list in step with the folder.'],
    ['Charts', 'Our own React SVG with layout-only helpers loaded in their own chunks. Linked highlight across a page, targets, peaks and lows, compare-to-pinned, full screen, copy as table, image export and a presentation mode.'],
    ['Motion', 'Short and meaningful. Everything stops under the device’s Reduce motion setting or the app’s own.'],
  ],
}

export const A11Y: readonly string[] = [
  'The aim is WCAG 2.2 AA, tested rather than assumed: a contrast test over every colour pair, jsx-a11y lint rules, and a source-tree guard for the patterns that break access.',
  'Everything works from the keyboard: skip link, visible focus, arrow keys in tab lists and menus, Escape closes any dialog, and dialogs trap focus.',
  'Targets are at least the minimum target size, larger on touch devices.',
  'Colour is never the only signal: status has text and an icon, and charts have patterns, labels and a table view.',
  'High contrast and forced-colours modes are designed for, not left to chance.',
  'Reduced motion is honoured from the device and from the app.',
  'Live regions announce route changes, saved changes and Undo windows without moving focus.',
  'English only, by design: there is no partial translation to go stale.',
]

export const PWA_ROWS: DetailTable = {
  caption: 'Installable, fast and careful with data',
  head: ['Topic', 'How it works'],
  rows: [
    ['Install', 'A web app manifest and service worker make it installable on a phone, a tablet or a desktop, with its own icon, a standalone window and safe-area support for notched phones.'],
    ['Lazy screens', 'Every screen is its own chunk, loaded when first opened. React and the router share one long-lived chunk, so a release that changes only app code leaves it cached.'],
    ['What is cached', 'The app shell only: scripts, styles, fonts, icons and the entry page. No API response is ever in any cache, and a test fails the build if the worker is ever configured otherwise.'],
    ['Offline', 'Opening the app offline shows the shell and says it is offline. It never serves a stale figure as if it were fresh.'],
    ['Updates', 'A new version asks before it replaces the one you are using, so a page never changes under your hands.'],
    ['Content security policy', 'Scripts, styles and images load from the app’s own origin only. The one network destination is the app’s own API.'],
    ['Storage', 'Only display settings and a few per-device preferences. One small module is the only code allowed to reach browser storage. The access token lives in memory.'],
  ],
}

export const FRONT_LAYERS: DetailTable = {
  caption: 'How the web code is organised',
  head: ['Folder', 'What lives there', 'Rule'],
  rows: [
    ['app', 'The frame: routes, shell, error boundary, session restore, lazy screens', 'Screens are created once at module level, never inside a component.'],
    ['features/<name>', 'One folder per feature: ui (React), domain or logic (plain TypeScript), sometimes hooks', 'A feature imports shared and domain, and never another feature’s internals.'],
    ['shared', 'Primitives, hooks, the typed API client, auth, widgets, workspace data, settings, design maths', 'shared never imports a feature.'],
    ['domain', 'Rules no single feature owns', 'Framework-free.'],
    ['gates', 'Tests that read the whole source tree', 'They enforce the rules above: no internal ids, no cached API data, a standalone product.'],
    ['styles', 'Fifteen plain CSS files: tokens, themes, layout, components, widgets, motion, print', 'No framework, no runtime styling library.'],
  ],
}

export const DATA_FLOW: readonly Tile[] = [
  { title: 'A typed client', text: 'API types are generated from the contract. Screens import a small hand-written types file and never the generated one, so a contract change shows up at compile time.' },
  { title: 'A query cache, not a data store', text: 'Server data is held by a query cache with short lifetimes. The browser keeps no store of its own and there is no in-browser mock API.' },
  { title: 'Calculation stays on the server', text: 'A KPI or a financial figure is never computed in the browser. React presents; SQL and C# decide.' },
  { title: 'Pure logic is plain TypeScript', text: 'Chart scaling, table state, forecasts of display, routing rules and form rules are modules with no React in them, so they run under test in milliseconds.' },
  { title: 'Identifiers stay public', text: 'A guard test fails if any screen or any browser state could hold an internal key.' },
  { title: 'Winston is a guest', text: 'A page tells Winston what is on screen (the chart, the table state, the section in view) as a small, validated description. Winston’s answers link back through a registry of destinations, never a route a model wrote.' },
]

export const SCREEN_GROUPS: DetailTable = {
  caption: 'The screens, by area',
  head: ['Area', 'Screens', 'For'],
  rows: [
    ['Home and Me', 'Home cockpit, the Home board, Alerts, Search, Me, Settings', 'Everyone'],
    ['Performance', 'Portfolio, a property page, property structure, KPI detail, pricing, collections, unit turns, maintenance, resident communications', 'Leasing, property and regional roles'],
    ['Finance and asset', 'Finance, finance by property, procurement, marketing, asset, forecasts and scenarios', 'Finance, asset and marketing roles'],
    ['Development and partners', 'Capital projects and stage gates, partnerships, investor, legal', 'Development, partner, investor and legal roles'],
    ['Work', 'Actions, exceptions, approvals, the team, decisions, following, weekly review, meetings', 'Everyone who acts'],
    ['Reports', 'Reports, exports, report builder, compare, packs, snapshots', 'Anyone who reports'],
    ['Reviews', 'Forty-two reviews behind one framework of figures, charts, lists, row actions, record history and second-person decisions', 'Everyone with the review’s own permission'],
    ['Deciding', 'Record pages, why NOI moved, planners, where time goes, the value record, predictions, the season, automations and field checks', 'Operations, finance and property roles'],
    ['Winston and Mycroft', 'Winston, Mycroft overview, events, findings, activity, Simulator, configuration, delivery, rules', 'Everyone, and the data administrator'],
    ['Governance', 'Data health, governance, glossary, access', 'Administrators'],
    ['Campus Leasing', 'Browse, property, ask, tours and a prospect’s saved places and application hand-off', 'Visitors and prospects'],
    ['Campus Living', 'Home, updates and the bell, readiness and arrival, inspection, balance and requests, the building, the household, events and neighbours', 'Residents'],
    ['Campus Family', 'Invitation, tasks and documents, money, move-in and notices', 'Guarantors, payers and emergency contacts'],
    ['Campus Crew', 'Company, work queue, work on site, turn crews, performance', 'Vendor administrators, dispatchers and technicians'],
    ['Campus Connect', 'Agreements, scorecard and packages, obligations and evidence, links and notices, the evidence room', 'University and partnership representatives'],
    ['About', 'This site: outside the app frame, signed in or out, holding no API data', 'Anyone'],
  ],
}

export const SWAGGER_STEPS: readonly string[] = [
  'The live contract below is the real API’s documentation, served by the API itself. Opening it sends no business data.',
  'Reading the contract needs no sign-in. To try an operation, sign in to the demonstration from the sign-in page, then use Authorize in Swagger with a token from POST /api/v1/auth/login.',
  'Everything behind the API is synthetic. No real company, tenant, resident or financial record is held anywhere.',
]

/* ============================== One platform, many apps ============================== */

export const PLATFORM_APPS: DetailTable = {
  caption: 'The apps and who each is for',
  head: ['App', 'For', 'Address and access', 'What it does today'],
  rows: [
    ['Campus Insights', 'Corporate, regional and property teams, investors, partners and data administrators', 'Staff address; access domains employee, investor, university partner and platform administrator', 'Analytics, work, forecasts, reports, Mycroft and Winston: the product the rest of this page describes.'],
    ['Campus Leasing', 'Prospects, applicants and touring families', '/leasing; prospect domain; LEASING.USE; public pages need no sign-in', 'Availability and rent with the date checked, approved answers, staffed tours and a hand-off to the application.'],
    ['Campus Living', 'Residents', '/living; resident, household and Living staff domains; LIVING.USE, HOUSEHOLD.USE, LIVINGTEAM.USE, LIVINGDESK.USE, LIVINGASSIST.USE, LIVINGMANAGE.USE', 'A lease-phase journey, notices and requests, move-in, the daily routine, the household and community life, all about the resident’s own record.'],
    ['Campus Family', 'Guarantors, authorised payers and emergency contacts', '/family; family domain; FAMILY.USE', 'Invitation by link, tasks and documents, money, move-in and notices, each limited to what the person’s own relationship covers.'],
    ['Campus Crew', 'Vendors, contractors and turn crews', '/crew; vendor domain; CREW.USE', 'A work queue, the work on site, turn crews and performance, and the property team’s review of finished work.'],
    ['Campus Connect', 'University and partnership representatives', '/connect; connect domain; CONNECT.USE', 'Agreements, an agreed scorecard, approved reporting packages, obligations and evidence, and an evidence room.'],
    ['Campus Capital', 'Investors, partners, lenders and capital teams', '/capital; proposed: no accounts or access domain yet', 'A preview: personas, introductions and placeholder pages. Nothing is read or saved.'],
    ['Campus Projects', 'Development, construction and receiving-operations teams', '/projects; proposed: no accounts or access domain yet', 'A preview: personas, introductions and placeholder pages. Nothing is read or saved.'],
    ['Campus Talent', 'Candidates, employees, managers and HR', '/talent; proposed: no accounts or access domain yet', 'A preview: personas, introductions and placeholder pages. Nothing is read or saved.'],
    ['Campus Marketplace', 'Residents, supporters, service providers and partners', '/marketplace; proposed: no accounts or access domain yet', 'A preview: personas, introductions and placeholder pages. Nothing is read or saved.'],
    ['Campus Safety', 'Residents, staff, responders and emergency contacts', '/safety; proposed: no accounts or access domain yet', 'A preview: personas, introductions and placeholder pages. Nothing is read or saved.'],
  ],
}

export const PLATFORM_RULES: readonly Tile[] = [
  { title: 'One database, one API, twelve access domains', text: 'The apps share the warehouse, the semantic layer and the audit trail, so a figure means the same thing in all of them. What keeps them apart is not a separate server but a rule the database and the API both enforce.' },
  { title: 'A route reaches only its own audience', text: 'Every permission belongs to the access domains that may hold it. A resident reaches only resident routes, a vendor only vendor routes, and staff never reach either. The check runs on every request and a test covers it both ways.' },
  { title: 'Access follows a relationship', text: 'A guarantor, a payer and an emergency contact are different relationships to the same resident, each with dates and each showing only what its own kind allows. Ending the relationship ends the access.' },
  { title: 'The least that is useful', text: 'Residents appear as account codes, a vendor sees only its own jobs, a partner never sees a count below five, and a prospect sees availability with the date it was checked, never a promise.' },
  { title: 'Hand-offs, never copies', text: 'Payments, signing, applications and accounting stay in the systems that own them. The apps record a reference and a status, and in this demonstration those systems are simulated and say so on screen.' },
  { title: 'Each app is its own place', text: 'Its own address, its own install, its own colour and its own sign-in, so a vendor, a family member or a partner never lands inside an internal product.' },
]

export const SIX_FACES: readonly Tile[] = [
  { title: 'Shared bones', text: 'The same tokens, themes, type, icons, dialogs, tables and accessibility rules, so a fix or a refinement reaches every app at once.' },
  { title: 'Its own colour', text: 'Each app carries its launcher colour as its primary colour in all three themes, so sign-in, About and the app frame match the card you chose. Every pair is contrast-tested.' },
  { title: 'Its own install', text: 'Each app has its own manifest and address space, so it installs on a phone as itself and opens straight into the right place.' },
  { title: 'A companion', text: 'The team’s apps have Winston the owl and the apps for residents and partners have Hudson, so a tip or an empty state sounds like the app you are in.' },
  { title: 'Honest about what is built', text: 'A page that is not finished says Preview or Planned, and a hand-off to a system we do not connect to is labelled simulated.' },
  { title: 'A shell for the rest', text: 'Leasing, Family, Crew, Connect and the five proposed apps share one generic shell, and each app’s tabs, pages and demonstration profiles are data, so adding a page is adding an entry.' },
]

/* ============================== The page, as parts ============================== */

const note = (text: string): ArchBlock => ({ kind: 'note', text })

export const DB_PARTS: readonly ArchPart[] = [
  { id: 'shape', label: 'Shape', icon: 'database', blocks: [
    { kind: 'stats', title: 'The database in numbers', lead: 'Counted from the schema script itself.', stats: DB_FIGURES },
    { kind: 'table', title: 'Nine schemas, each with one job', lead: 'A schema is a folder with a lock on it: permissions are granted to a schema, and the name tells you what a table is for.', table: { caption: 'The schemas', head: ['Schema', 'Purpose', 'Shape'], rows: SCHEMA_ROWS.map((s) => [s.schema, s.purpose, s.shape]) } },
    { kind: 'text', title: 'How the layers connect', paragraphs: ['Data enters through stg, is conformed into dw, and is read through sem. People’s work lives in app, the product’s own health in ops, the audit trail in audit, Mycroft’s state in mycroft, and who was told what in comm.', 'A reader never joins raw facts. A screen calls a function in sem, which joins the facts to the scope function in app, and returns sums.', 'On a demonstration database a tenth schema, cdcsim, simulates SQL Server change data capture for nine allow-listed tables. It is created by its own script, never by the schema script, and it never stores free text, personal data or resident data.'] },
  ] },
  { id: 'erd', label: 'ER diagrams', icon: 'workflow', blocks: [
    { kind: 'text', title: 'Six pictures of the real schema', lead: 'Each diagram shows real tables and real columns, and a test checks that every table and column drawn exists. PK is a primary key, FK a foreign key, UK a unique key. Dashed lines are links that deliberately have no foreign key.' },
    { kind: 'erd', erd: 'leasing' }, { kind: 'erd', erd: 'access' }, { kind: 'erd', erd: 'work' }, { kind: 'erd', erd: 'mycroft' }, { kind: 'erd', erd: 'identity' }, { kind: 'erd', erd: 'connect' },
  ] },
  { id: 'keys', label: 'Keys', icon: 'key', blocks: [
    { kind: 'text', title: 'PK, FK and the two kinds of identifier', lead: 'The most important rule in the database: a key that the database uses is never a key that anyone else sees.' },
    { kind: 'table', table: KEY_RULES },
    { kind: 'code', title: 'A dimension, with both identifiers', language: 'sql', lead: 'The BIGINT is for joins and never leaves the server. The GUID is what the API shows.', code: "CREATE TABLE dw.DimRegion(\n RegionKey BIGINT IDENTITY PRIMARY KEY,                           -- BIGINT inside the database\n PublicId UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID(),              -- the only identifier a client ever sees\n RegionCode NVARCHAR(20) NOT NULL, RegionName NVARCHAR(80) NOT NULL,\n SortOrder SMALLINT NOT NULL, IsActive BIT NOT NULL DEFAULT(1),\n CONSTRAINT UQ_DimRegion_PublicId UNIQUE(PublicId),\n CONSTRAINT UQ_DimRegion_Code     UNIQUE(RegionCode));", after: 'Both the public id and the business code are unique. The code is for people; the GUID is for URLs and JSON; the BIGINT is for the database.' },
    { kind: 'code', title: 'A fact table, with its foreign keys', language: 'sql', lead: 'A fact points at its dimensions with named foreign keys, and guards its own sense with CHECK constraints.', code: "CREATE TABLE dw.FactLeaseAgreement(\n LeaseKey BIGINT IDENTITY PRIMARY KEY,                 -- internal key: never leaves the server\n LeaseBusinessCode NVARCHAR(60) NOT NULL,              -- the business identifier people recognise\n PropertyKey BIGINT NOT NULL, AcademicTermKey BIGINT NOT NULL, LeaseTypeKey BIGINT NOT NULL,\n LeaseStartDateKey BIGINT NOT NULL, LeaseEndDateKey BIGINT NOT NULL, LeaseStatusCode NVARCHAR(30) NOT NULL,\n ContractualMonthlyRent DECIMAL(19,4) NOT NULL, TotalConcessionAmount DECIMAL(19,4) NOT NULL DEFAULT(0),\n AllocatedBedCount SMALLINT NOT NULL, SourceSystemId BIGINT NOT NULL,\n CONSTRAINT UQ_FactLease_BusinessCode UNIQUE(LeaseBusinessCode),\n CONSTRAINT FK_Lease_Property  FOREIGN KEY(PropertyKey)  REFERENCES dw.DimProperty(PropertyKey),\n CONSTRAINT FK_Lease_Term      FOREIGN KEY(AcademicTermKey) REFERENCES dw.DimAcademicTerm(AcademicTermKey),\n CONSTRAINT FK_Lease_StartDate FOREIGN KEY(LeaseStartDateKey) REFERENCES dw.DimDate(DateKey),\n CONSTRAINT CK_Lease_Amounts   CHECK(ContractualMonthlyRent>=0 AND TotalConcessionAmount>=0 AND AllocatedBedCount>0),\n CONSTRAINT CK_FactLease_Status CHECK(LeaseStatusCode IN(N'OFFERED',N'EXECUTED',N'CANCELLED',N'TERMINATED',N'EXPIRED')));" },
    { kind: 'code', title: 'A date key that proves itself', language: 'sql', code: "CONSTRAINT UQ_DimDate_Date UNIQUE(DateValue),\nCONSTRAINT CK_DimDate_Key  CHECK(DateKey = YEAR(DateValue)*10000 + MONTH(DateValue)*100 + DAY(DateValue))\n-- DateKey 20261214 means 14 December 2026: readable in a query, and the database proves it is right." },
    { kind: 'steps', title: 'How a public GUID becomes a row', steps: [
      { title: 'The URL carries a GUID', text: 'A request such as GET /api/v1/properties/{propertyId}/…, where the id is a random GUID.' },
      { title: 'Authorisation first', text: 'The permission filter and the scope function decide whether you may see any property at all.' },
      { title: 'Resolve inside the data layer', text: 'Only then is the GUID looked up, inside a query that already joins your scope. A GUID outside your scope finds nothing.' },
      { title: 'Respond with GUIDs only', text: 'The response is built from views and functions whose projection holds public ids and business codes.' },
    ] },
  ] },
  { id: 'constraints', label: 'Constraints', icon: 'lock', blocks: [
    { kind: 'text', title: 'Let the database say no', lead: 'A rule in application code is a rule one forgotten code path can break. A rule in the schema holds for every caller, including a future one.' },
    { kind: 'table', table: CONSTRAINT_ROWS },
    { kind: 'code', title: 'Uniqueness that expresses a business rule', language: 'sql', code: "CREATE TABLE dw.FactLeasingPaceSnapshot(\n LeasingPaceSnapshotKey BIGINT IDENTITY PRIMARY KEY,\n PropertyKey BIGINT NOT NULL, AcademicTermKey BIGINT NOT NULL, SnapshotDateKey BIGINT NOT NULL,\n DaysBeforeTermStart SMALLINT NOT NULL, TargetBeds INT NOT NULL,\n GrossLeasedBeds INT NOT NULL, CancelledBeds INT NOT NULL, NetLeasedBeds INT NOT NULL,\n LeadCount INT NOT NULL, ApplicationCount INT NOT NULL, ExecutedLeaseCount INT NOT NULL,\n CONSTRAINT UQ_FactPace_Grain UNIQUE(PropertyKey,AcademicTermKey,SnapshotDateKey),  -- one row per property, term and day\n CONSTRAINT FK_Pace_Property FOREIGN KEY(PropertyKey) REFERENCES dw.DimProperty(PropertyKey), ...);", after: 'The unique constraint is the grain of the table. A second row for the same property, term and day is not an error to catch later; it cannot be inserted.' },
    { kind: 'code', title: 'A trigger that makes history permanent', language: 'sql', code: "CREATE OR ALTER TRIGGER app.trgForecastVersionImmutable ON app.ForecastVersion AFTER UPDATE AS\nBEGIN\n SET NOCOUNT ON;\n IF EXISTS(SELECT 1 FROM deleted d JOIN inserted i ON i.ForecastVersionKey=d.ForecastVersionKey\n           WHERE d.StatusCode IN(N'PUBLISHED',N'SUPERSEDED',N'DISCARDED')\n             AND (i.ResultJson<>d.ResultJson OR i.ModelCode<>d.ModelCode OR i.AsOfDate<>d.AsOfDate ...))\n  THROW 51000,N'A published forecast version is immutable.',1;\nEND;", after: 'Once a forecast version is published it can only move to superseded. Nothing in the API, a script or a person with write access can quietly change what was published.' },
    { kind: 'table', title: 'Naming conventions', table: NAMING_ROWS },
  ] },
  { id: 'indexes', label: 'Indexes', icon: 'gauge', blocks: [
    { kind: 'text', title: '413 explicit indexes, each with a reason', lead: 'Primary keys and unique constraints already create indexes. The 413 written by hand, 37 of them filtered and unique, each answer one question.' },
    { kind: 'tiles', title: 'Four patterns', tiles: [
      { title: 'Foreign-key lookups', text: 'A foreign key does not index itself. Where a join on it is hot, we add an index, usually with the second column the query sorts or filters on.' },
      { title: 'Covering indexes', text: 'INCLUDE adds the columns a screen reads, so the directory and inventory screens are answered from the index without touching the table.' },
      { title: 'Filtered indexes', text: 'An index with a WHERE clause covers only the rows that matter (open, not removed, proposed), so it is small and, when unique, enforces “only one open row”.' },
      { title: 'Newest first', text: 'Descending key columns serve “latest first” lists straight from the index with no sort.' },
    ] },
    { kind: 'code', title: 'Three indexes from the schema', language: 'sql', code: "-- Exactly one open lifecycle row per property, enforced by the database, not by hope.\nCREATE UNIQUE INDEX UX_PropertyLifecycleState_Open ON dw.PropertyLifecycleState(PropertyKey) WHERE EffectiveEndDate IS NULL;\n\n-- A covering index: the directory screens are answered from the index alone.\nCREATE INDEX IX_DimProperty_RegionMarket ON dw.DimProperty(RegionKey,MarketKey)\n  INCLUDE(PropertyCode,PropertyName,TotalBedCapacity,TargetRentableBeds,OperatingStageCode);\n\n-- Newest first, ignoring removed rows.\nCREATE INDEX IX_Annotation_Property ON app.Annotation(PropertyKey,CreatedAtUtc DESC) WHERE RemovedAtUtc IS NULL;" },
    note('The scope function is an inline table-valued function, not a multi-statement one, so the optimiser expands it into the calling query and uses the same indexes. That is why applying scope inside SQL costs almost nothing.'),
  ] },
  { id: 'normal', label: 'Normalisation', icon: 'layers', blocks: [
    { kind: 'text', title: 'Normalised where people write, dimensional where people read', lead: 'The two halves of the database have opposite jobs, so they have opposite shapes.' },
    { kind: 'table', table: NORMAL_ROWS },
    { kind: 'tiles', title: 'Three ideas worth knowing', tiles: [
      { title: 'Grain', text: 'Every fact has a stated grain, the one thing a row means (one property, one term, one day). A unique constraint on the grain stops double counting at the source.' },
      { title: 'Additive facts', text: 'Facts store counts and amounts that can be added across any dimension. A ratio is never stored, so it can always be re-added correctly as a ratio of sums.' },
      { title: 'Slowly changing, honestly', text: 'Where a relationship changes (who manages a property, who owns it), a bridge row carries start and end dates, so the past stays true.' },
    ] },
  ] },
  { id: 'semantic', label: 'Semantic layer', icon: 'search', blocks: [
    { kind: 'text', title: 'Business questions, as functions', lead: 'The sem schema is how the API reads. It holds six views and forty-two inline functions, each answering one question in business terms; six more functions in app say who may see what and who is next in line for a duty.' },
    { kind: 'table', table: FUNCTION_FAMILIES },
    { kind: 'code', title: 'The scope function, shortened', language: 'sql', lead: 'This is the lock on every property-scoped read. It returns the property keys a person may see at a moment in time.', code: "CREATE OR ALTER FUNCTION app.fnAllowedProperty(@AppUserKey BIGINT, @AsOfUtc DATETIME2(3))\nRETURNS TABLE AS RETURN\nSELECT p.PropertyKey\nFROM dw.DimProperty p\nWHERE EXISTS(                                   -- at least one live ALLOW grant that reaches this property...\n   SELECT 1 FROM app.UserScopeGrant g\n   WHERE g.AppUserKey=@AppUserKey AND g.GrantTypeCode=N'ALLOW'\n     AND g.EffectiveStartUtc<=@AsOfUtc AND (g.EffectiveEndUtc IS NULL OR g.EffectiveEndUtc>@AsOfUtc)\n     AND (g.RegionKey=p.RegionKey OR g.PropertyKey=p.PropertyKey      -- by region or by property\n          OR EXISTS(/* managed by the granted organisation, effective-dated */ ...)\n          OR EXISTS(/* owned through the granted ownership vehicle  */ ...)))\n  AND NOT EXISTS(                               -- ...and no live DENY that also reaches it\n   SELECT 1 FROM app.UserScopeGrant d\n   WHERE d.AppUserKey=@AppUserKey AND d.GrantTypeCode=N'DENY' AND (d.RegionKey=p.RegionKey OR d.PropertyKey=p.PropertyKey) ...);", after: 'Region, property, managing organisation, ownership vehicle, project and agreement grants all resolve here, with start and end dates, and a deny always wins.' },
    { kind: 'code', title: 'A semantic view', language: 'sql', code: "CREATE OR ALTER VIEW sem.vwPropertyDirectory AS\nSELECT p.PublicId PropertyId, p.PropertyCode, p.PropertyName, r.PublicId RegionId, r.RegionName,\n       m.PublicId MarketId, c.PublicId CampusId, p.OperatingStageCode, p.TotalBedCapacity, p.TargetRentableBeds\nFROM dw.DimProperty p JOIN dw.DimRegion r ON r.RegionKey=p.RegionKey\nJOIN dw.DimMarket m ON m.MarketKey=p.MarketKey JOIN dw.DimCampus c ON c.CampusKey=p.PrimaryCampusKey;\n-- the projection carries PublicIds and business codes only: no BIGINT key can leak through a view." },
    note('Counts come from sem. Ratios are computed once in C# as a ratio of sums, and a ratio without a denominator is unavailable, never zero. Every metric has a hand-calculated fixture and a SQL fixture that runs the same case and rolls back.'),
  ] },
  { id: 'walk', label: 'Walkthrough', icon: 'book', blocks: [
    { kind: 'text', title: 'Following one lease through the schema', lead: 'Eight tables, in the order the business happens, ending in the number on a screen.' },
    { kind: 'steps', title: 'From a lead to a percentage', steps: LIFECYCLE },
    { kind: 'text', title: 'Trust and lineage', paragraphs: ['Every fact row names its source system. ops.PipelineRun and ops.DatasetRefresh say when each dataset last loaded, and ops.DataQualityResult says whether it passed. The API reads those too, so a figure arrives with its freshness and a quality label.', 'A metric’s definition, version and certification are rows in ops.MetricDefinition, and the glossary and lineage are data, not documents that drift.'] },
  ] },
  { id: 'safety', label: 'Safety and ops', icon: 'shield', blocks: [
    { kind: 'tiles', title: 'How the database protects itself', tiles: SECURITY_DB },
    { kind: 'checks', title: 'The scripts, in order', items: ['00-drop-all.sql drops only what the schema creates, by name, for test databases only. Its header says the reset destroys all data.', '01-schema.sql builds the schemas, tables, constraints, indexes, functions, views and triggers. Re-runnable.', 'seeds 01 to 45 load one fictional enterprise: sixteen properties, eleven thousand beds, nine campuses, four regions, and the residents, families, crews, prospects and partners around them.', '02-verify.sql checks the seed against itself (for example, money against leases and cash).', 'mycroft-capture-sim.sql and mycroft-simulator.sql add the demonstration-only simulation.', '03-roles.sql creates the least-privilege database roles.', 'A manifest lists every step in order, and a static check fails if the PowerShell runner, the manifest and the run-all script disagree.'] },
    { kind: 'faq', title: 'Questions people ask', items: [
      { q: 'Why not an ORM?', a: 'Hand-written SQL can be read, reviewed and tuned, and it makes the scope join impossible to forget. Dapper only maps the rows.' },
      { q: 'Why BIGINT and a GUID?', a: 'A BIGINT is the best join key. A GUID is the best thing to show outside. Using one for both gives up either speed or secrecy.' },
      { q: 'Is any real data in it?', a: 'No. Every property, university, resident, figure and user is synthetic, and every table that could hold otherwise says so in its IsSynthetic column.' },
    ] },
  ] },
  { id: 'catalogue', label: 'All tables', icon: 'table', blocks: [{ kind: 'catalogue' }] },
]

export const API_PARTS: readonly ArchPart[] = [
  { id: 'shape', label: 'Shape', icon: 'compass', blocks: [
    { kind: 'stats', title: 'The API in numbers', stats: API_FIGURES },
    { kind: 'text', title: 'A REST API with a written contract', paragraphs: ['Every route lives under /api/v1 and speaks JSON. The contract is a single OpenAPI 3.1 file, which is the reviewed, external description of the API. The server also generates its own description from the code, and that is what the live Swagger page shows.', 'Each area is one endpoint file, one service, one store and one set of pure calculators. Adding an area is adding a column of files, not threading changes through everything.'] },
    { kind: 'flow', title: 'The path of one request', lead: 'In order, from the wire to the database.', nodes: PIPELINE },
  ] },
  { id: 'areas', label: 'Areas', icon: 'layout', blocks: [
    { kind: 'text', title: 'Nineteen areas', lead: 'Every one of the 1,101 operations belongs to one of these. The counts are checked against the contract.' },
    { kind: 'table', table: { caption: 'API areas', head: ['Area', 'Operations', 'What it is for', 'Who may call it'], rows: API_AREAS.map((a) => [a.name, String(a.count), a.text, a.permission]) } },
    note('Write operations are deliberately few and always specific: a named transition on a record, not a generic update. Winston’s proposals go through the same endpoints as a person’s own clicks.'),
  ] },
  { id: 'layers', label: 'Code layers', icon: 'layers', blocks: [
    { kind: 'text', title: 'Five layers with one direction', lead: 'Endpoints call services. Services call stores and calculators. Calculators and domain rules call nothing.' },
    { kind: 'table', table: LAYERS },
    { kind: 'code', title: 'An endpoint', language: 'csharp', code: "// Server/Endpoints/KpiEndpoints.cs: the shape every endpoint takes\nv1.MapGet(\"/kpis/{metricCode}\", async (string metricCode, [AsParameters] AnalyticsQuery q, ... IKpiService kpis, ...) =>\n{\n    if (!MetricRegistry.TryGet(metricCode, out var definition)) throw ApiException.NotFound();   // unknown: a 404 that reveals nothing\n    var have = await access.PermissionsAsync(ct);                                                  // who is asking, what may they do\n    var result = await kpis.DetailAsync(user.Id, have, definition, request, ct);                   // service: rules + scoped data\n    return AnalyticsEndpoints.Respond(http, clock, result.Data, result.Quality, result.HasValue, asOf, filter);\n}).RequirePermission().WithName(\"getKpiDetail\").WithTags(\"Metrics\");" },
    { kind: 'code', title: 'A store', language: 'csharp', code: "// Server/Data/TargetStore.cs: hand-written, parameterised SQL through Dapper. No ORM, no string-built queries.\nawait using var c = await db.OpenAsync(ct);\nvar rows = await c.QueryAsync<ApprovedTargetRow>(new CommandDefinition(\"\"\"\n    SELECT p.PublicId AS PropertyId, t.MetricCode, t.TargetValue\n      FROM dw.PropertyAnnualTarget t\n      JOIN dw.DimProperty p ON p.PropertyKey = t.PropertyKey\n      JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = p.PropertyKey   -- scope is applied in SQL\n     WHERE t.StatusCode = N'APPROVED'\n    \"\"\", new { userKey, now }, cancellationToken: ct));", after: 'There is nothing between the SQL you read and the SQL that runs. A reviewer can see the scope join without leaving the file.' },
  ] },
  { id: 'security', label: 'Security', icon: 'lock', blocks: [
    { kind: 'steps', title: 'Signing in and staying signed in', steps: AUTH_STEPS },
    { kind: 'code', title: 'Permissions are a filter on the route', language: 'csharp', code: "public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)\n{\n    var have = await access.PermissionsAsync(ct);\n    if (!codes.All(have.Contains)) throw ApiException.Forbidden();     // every listed permission, or nothing\n    return await next(context);\n}\n// On the endpoint:   .RequirePermission(PermissionCodes.FinanceRead)" },
    { kind: 'checks', title: 'The other locks', items: ['Secure by default: a fallback policy requires a signed-in person on every endpoint that does not explicitly say otherwise.', 'Residents reach only resident endpoints, staff never reach them, and the second lock checks both ways.', 'Rate limits: a global per-person limit and a tighter one on sign-in.', 'Responses under /api are marked no-store; every response is nosniff, no-referrer, and denies framing except the documentation.', 'Secrets (connection string, signing key, model key) come from user-secrets or environment variables and are never committed. A check fails the build if a placeholder is not empty.', 'Every state change writes an audit event with the correlation id of the request that caused it.', 'Winston’s toolbox has fourteen fixed, read-only tools with enumerated arguments, each calling an existing scoped service as the signed-in person.', 'Ten access domains keep the audiences apart. A person belongs to one, a trigger refuses roles from two, and a filter on every route checks that the person’s domain may hold the permission, so a resident, a vendor, a family member, a prospect, a partner and staff cannot reach one another’s endpoints.', 'Only health, sign-in, invitation by link and Campus Leasing’s public pages are open to anyone, and the public ones sit behind the sign-in rate limiter, a simulated bot check and a duplicate rule.'] },
    { kind: 'table', table: ERROR_ROWS },
  ] },
  { id: 'background', label: 'Background work', icon: 'workflow', blocks: [
    { kind: 'text', title: 'Things that happen when nobody is clicking', lead: 'Hosted services in the same process, each safe to stop at any moment and each with an off switch.' },
    { kind: 'tiles', title: 'The workers', tiles: BACKGROUND },
  ] },
  { id: 'swagger', label: 'Live Swagger', icon: 'play', blocks: [
    { kind: 'text', title: 'The real thing, in this page', lead: 'This is the API’s own interactive documentation, served by the API. Open any area, read the request and response shapes, and try a call.' },
    { kind: 'swagger' },
    { kind: 'checks', title: 'Before you try it', items: SWAGGER_STEPS },
  ] },
  { id: 'quality', label: 'Quality', icon: 'check', blocks: [
    { kind: 'checks', title: 'How the contract is kept honest', items: API_QUALITY },
    { kind: 'stats', title: 'Tested at every level', stats: [{ value: '2,150', label: '.NET tests', note: 'rules, calculators, endpoints, guards' }, { value: '157', label: 'fixture sections', note: 'hand-calculated, one per group of measures' }, { value: '17', label: 'SQL fixtures', note: 'run against the database and rolled back' }, { value: '15', label: 'runbooks' }] },
  ] },
]

export const UX_PARTS: readonly ArchPart[] = [
  { id: 'layout', label: 'Layout', icon: 'layout', blocks: [
    { kind: 'stats', title: 'The front end in numbers', stats: UX_FIGURES },
    { kind: 'text', title: 'One frame, three shapes', lead: 'The same screens and the same tabs, arranged for the hand that holds the device. Phone first; everything else is the phone layout given room.' },
    { kind: 'devices' },
    { kind: 'table', table: BREAKPOINTS },
  ] },
  { id: 'nav', label: 'Navigation', icon: 'compass', blocks: [
    { kind: 'tiles', title: 'How you get around', lead: 'Navigation is chosen by the server, drawn by the client and remembered by both.', tiles: NAV_TILES },
    { kind: 'table', title: 'The tabs and their colours', table: { caption: 'Tab and colour area', head: ['Tab', 'Colour area', 'Who has it'], rows: [
      ['Home', 'Blue', 'Everyone'], ['Performance', 'Teal', 'Roles that run properties'], ['Work', 'Pink', 'Roles that act on exceptions and actions'], ['Analysis', 'Gold', 'Roles that forecast'],
      ['Finance, Asset, Procurement, Marketing', 'Gold', 'Finance, asset, procurement and marketing roles'], ['Facilities, Development', 'Teal', 'Facilities and development roles'],
      ['Partnerships, Investor', 'Gold', 'Partner and investor roles'], ['Legal', 'Plum', 'Legal role'], ['Mycroft, Winston, Me', 'Plum', 'Data administrators; Me for everyone'],
    ] } },
    note('The tab set is returned by the API for the signed-in role, so a route that a role cannot use is not hidden by the browser; it is never offered, and the server would refuse it anyway.'),
  ] },
  { id: 'page', label: 'Anatomy of a page', icon: 'list', blocks: [
    { kind: 'tiles', title: 'What every page is made of', lead: 'A few parts, in a fixed order, so a new page already feels familiar.', tiles: PAGE_ANATOMY },
    { kind: 'checks', title: 'Why it reads quickly', items: ['The answer comes first: the scorecard before the charts, the chart before the table.', 'Worst first: scorecards and queues put what needs attention at the top.', 'One scope for the whole page, set once in the context bar.', 'Every number has a definition one tap away, on its KPI page.', 'Actions look like buttons and carry an icon; selection is light blue.'] },
  ] },
  { id: 'design', label: 'Design system', icon: 'palette', blocks: [
    { kind: 'table', table: DESIGN_ROWS },
    { kind: 'tiles', title: 'One system, eleven faces', lead: 'The apps look related because they are built from the same parts, and different because each audience should know at a glance where it is.', tiles: SIX_FACES },
    { kind: 'stats', title: 'Look and feel', stats: [{ value: '3', label: 'themes' }, { value: '5', label: 'colour areas' }, { value: '11', label: 'app colours' }, { value: '18', label: 'owl poses' }, { value: '55', label: 'chart views' }, { value: '17', label: 'stylesheets' }, { value: '0', label: 'CSS frameworks' }] },
  ] },
  { id: 'a11y', label: 'Accessibility', icon: 'check', blocks: [
    { kind: 'checks', title: 'Built to WCAG 2.2 AA, and tested', items: A11Y },
    { kind: 'text', title: 'Guard tests', paragraphs: ['Accessibility is enforced the way correctness is: a contrast test fails the build on a failing colour pair, lint rules fail on missing labels and roles, and a guard test reads the whole source tree for patterns that break keyboard use.'] },
  ] },
  { id: 'pwa', label: 'PWA and speed', icon: 'phone', blocks: [{ kind: 'table', table: PWA_ROWS }] },
  { id: 'code', label: 'Code and data flow', icon: 'flask', blocks: [
    { kind: 'table', table: FRONT_LAYERS },
    { kind: 'tiles', title: 'How data reaches the screen', tiles: DATA_FLOW },
  ] },
  { id: 'screens', label: 'Screens', icon: 'table', blocks: [
    { kind: 'table', table: SCREEN_GROUPS },
    note('Eleven apps share this code base: Campus Insights and ten more, five working against this API and five proposed previews, all chosen on a launcher page before sign-in. Each has its own address, colours and install, and a test keeps Campus Living’s client from ever calling an Insights endpoint.'),
  ] },
]
