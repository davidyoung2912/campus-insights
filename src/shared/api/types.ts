/** Named shapes from the generated OpenAPI types (`schema.d.ts`, made by `npm run api:gen`). Screens import these, never the generated file. */
import type { components } from './schema'

type S = components['schemas']

export type Meta = S['ResponseMeta']
export type DataStatus = Meta['dataStatus']
export type Problem = S['ProblemDetails']
export type SessionResponse = S['SessionResponse']
export type SessionUserDto = S['SessionUser']
export type UserContext = S['UserContext']
export type RoleSummary = S['RoleSummary']
export type NavigationItem = S['NavigationItem']
export type WorkspaceData = S['WorkspaceData']
export type FilterContextData = S['FilterContextData']
export type Region = S['Region']
export type PropertySummary = S['PropertySummary']
export type AcademicYear = S['AcademicYear']
export type AcademicTerm = S['AcademicTerm']

/** Every successful response is `{ data, meta }`. */
export interface Envelope<T> {
  data: T
  meta: Meta
}

export type DashboardData = S['DashboardData']
export type Widget = S['Widget']
export type KpiCardData = S['KpiCard']
export type MetricValue = S['MetricValue']
export type MetricResult = S['MetricResult']
export type ForecastAnalysisData = S['ForecastAnalysisData']
export type PaceForecastData = S['PaceForecastData']
export type OccupancyForecastData = S['OccupancyForecastData']
export type BacktestData = S['BacktestData']
export type ForecastVersionData = S['ForecastVersionData']
export type ForecastVersionDetailData = S['ForecastVersionDetailData']
export type CreateForecastVersionRequest = S['CreateForecastVersionRequest']
export type ScenarioRequest = S['ScenarioRequest']
export type ScenarioData = S['WhatIfScenarioData']
export type ScenarioLineData = S['ScenarioLineData']
export type ScenarioSummary = S['ScenarioSummaryData']
export type ForecastAccuracyData = S['ForecastAccuracyData']
export type RenewalSummaryData = S['RenewalSummaryData']
export type RentRealizationData = S['RentRealizationData']
export type ChartWidgetData = S['ChartWidget']
export type DataTableData = S['DataTableWidget']
export type TableColumn = S['TableColumn']
export type ExceptionSummary = S['ExceptionSummary']
export type ActionSummary = S['ActionSummary']
export type ActionItem = S['ActionItem']
export type ActionComment = S['ActionComment']
export type ActionAssignee = S['ActionAssignee']
export type ExceptionDetail = S['ExceptionDetail']
export type Notification = S['Notification']
export type PageInfo = S['PageInfo']
export type ActionCreateRequest = S['ActionCreateRequest']
export type ActionUpdateRequest = S['ActionUpdateRequest']
export type ExceptionCreateRequest = S['ExceptionCreateRequest']
export type ExceptionUpdateRequest = S['ExceptionUpdateRequest']
export type ActionStatus = NonNullable<ActionUpdateRequest['statusCode']>
export type ExceptionStatus = ExceptionUpdateRequest['statusCode']
export type Level = ActionCreateRequest['priorityCode']

/** A page of list results. */
export interface Page<T> {
  items: T[]
  page: PageInfo
}

export type SavedView = S['SavedView']
export type ExportJob = S['ExportJob']
export type ReportDefinition = S['ReportDefinition']
export type ReportSchedule = S['ScheduleData']

export type AiAnswerData = S['AiAnswer']
export type AiSegment = S['AiSegment']
export type AiSourceReference = S['AiSourceReference']
export type AiCatalogueData = S['AiCatalogueData']
export type AiAskRequest = S['AiAskRequest']

export type DataHealthData = S['DataHealthData']
export type DatasetRefreshData = S['DatasetRefreshData']
export type PipelineRunData = S['PipelineRunData']
export type DataQualityResultData = S['DataQualityResultData']
export type DataOpsChangeData = S['DataOpsChangeData']
export type MetricCertificationData = S['MetricCertificationData']
export type DataOpsScenario = S['DataOpsScenarioRequest']['scenario']
export type ServiceNoticeData = S['ServiceNoticeData']
export type ServiceNoticeCreateRequest = S['ServiceNoticeCreateRequest']
export type DataGovernanceData = S['DataGovernanceData']
export type DatasetGovernanceData = S['DatasetGovernanceData']
export type FreshnessClassData = S['FreshnessClassData']
export type DatasetGovernanceUpdateRequest = S['DatasetGovernanceUpdateRequest']
export type CertificationCalendarData = S['CertificationCalendarData']
export type CertificationCalendarItem = S['CertificationCalendarItem']
export type AssumptionListData = S['AssumptionListData']
export type GlossaryData = S['GlossaryData']
export type LineageData = S['LineageData']
export type SourceContract = S['SourceContract']
export type MappingListData = S['MappingListData']
export type MappingCreateRequest = S['MappingCreateRequest']
export type ScorecardData = S['ScorecardData']
export type ScorecardRow = S['ScorecardRow']
export type ExceptionRuleData = S['ExceptionRuleData']
export type ExceptionRuleUpdateRequest = S['ExceptionRuleUpdateRequest']
export type ExceptionRuleRunData = S['ExceptionRuleRunData']

