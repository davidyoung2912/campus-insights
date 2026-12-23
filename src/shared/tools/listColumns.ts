import type { ColumnInput, ColumnType } from '../widgets/logic/table'

/** The lists that are not tables, as the drawer reads them: what each is called and which of its fields are columns. Framework-free; a screen hands one to `useReportRows`. */
const col = (key: string, label: string, dataType: ColumnType = 'TEXT'): ColumnInput => ({ key, label, dataType })
const list = (title: string, ...columns: ColumnInput[]) => [title, columns] as const

const title = col('title', 'Title')
const property = col('propertyName', 'Property')
const due = col('dueDate', 'Due', 'DATE')

export const LISTS = {
  actions: list('Actions', title, col('priorityCode', 'Priority', 'STATUS'), col('statusCode', 'Status', 'STATUS'), due, col('assignedToName', 'Assigned to'), property),
  exceptions: list('Exceptions', title, col('severityCode', 'Severity', 'STATUS'), col('statusCode', 'Status', 'STATUS'), col('ownerName', 'Owner'), property, col('detectedAtUtc', 'Found', 'DATE'), col('estimatedExposure', 'Exposure', 'NUMBER'), col('currencyCode', 'Currency')),
  cases: list('Cases', title, property, col('stage', 'Stage', 'STATUS'), col('leadName', 'Lead'), col('nextDate', 'Next date', 'DATE'), col('openBlockers', 'Open blockers', 'NUMBER')),
  inbox: list('Inbox', title, col('reason', 'Why'), col('place', 'Place'), col('severity', 'Severity', 'STATUS'), due, col('withName', 'With')),
  cycles: list('Cycles', col('label', 'Cycle'), col('periodLabel', 'Period'), col('done', 'Done', 'NUMBER'), col('total', 'Steps', 'NUMBER'), col('late', 'Late', 'NUMBER')),
  decisionRequests: list('Decision requests', title, col('status', 'Status', 'STATUS'), col('neededBy', 'Needed by', 'DATE'), col('requesterName', 'Asked by'), col('deciderName', 'Decides'), property),
  rollOuts: list('Roll-outs', title, due, col('leadName', 'Lead'), col('done', 'Done', 'NUMBER'), col('total', 'Properties', 'NUMBER'), col('blocked', 'Blocked', 'NUMBER'), col('late', 'Late', 'NUMBER')),
  handovers: list('Handovers', property, col('dutyCode', 'What'), col('fromName', 'From'), col('toName', 'To'), col('status', 'Status', 'STATUS'), col('createdAtUtc', 'Offered', 'DATE')),
  approvals: list('Waiting for your decision', title, col('detail', 'Detail'), col('requestedByName', 'Asked by'), col('requestedAtUtc', 'Asked', 'DATE'), due, col('ageDays', 'Days waiting', 'NUMBER')),
  announcements: list('Announcements', title, col('scopeName', 'Who for'), col('effectiveDate', 'From', 'DATE'), col('expiryDate', 'Until', 'DATE'), col('state', 'State', 'STATUS'), col('byName', 'By')),
  incidents: list('Incidents', title, col('reference', 'Reference'), col('type', 'Type'), col('severity', 'Severity', 'STATUS'), col('state', 'State', 'STATUS'), col('declaredAtUtc', 'Declared', 'DATE')),
  answers: list('Saved answers', title, property, col('ownerName', 'Owner'), col('reviewDate', 'Review by', 'DATE')),
  decisions: list('Decision register', title, col('detail', 'Why'), col('decidedDate', 'Decided', 'DATE')),
  alerts: list('Alerts', title, col('severity', 'Severity', 'STATUS'), col('rule', 'Why')),
  following: list('Following', title, col('measureCode', 'Measure')),
}
