import type { ColumnInput, Row } from '../../../shared/widgets/logic/table'
import type { ConnectObligationData, CrewJobData, FamilyTaskData } from '../../../shared/api/types'

/**
 * The lists the tools drawer may work on, as columns and rows. Only what the page already shows; no note, description, code to get in or other person's name. Framework-free.
 */
const col = (key: string, label: string, dataType: ColumnInput['dataType'] = 'TEXT'): ColumnInput => ({ key, label, dataType })

export const JOB_COLUMNS: readonly ColumnInput[] = [col('job', 'Job'), col('property', 'Property'), col('work', 'Work'), col('dueDate', 'Window', 'DATE'), col('window', 'Time'), col('state', 'State')]
export const jobRows = (jobs: readonly CrewJobData[]): Row[] =>
  jobs.map((j) => ({ job: j.workOrderCode, property: j.propertyName, work: j.categoryTitle, dueDate: j.windowDate, window: j.windowLabel, state: j.stateLabel }))

export const TASK_COLUMNS: readonly ColumnInput[] = [col('task', 'Task'), col('dueDate', 'Due', 'DATE'), col('state', 'State')]
const TASK_STATES: Readonly<Record<FamilyTaskData['state'], string>> = { DONE: 'Done', OVERDUE: 'Overdue', DUE_SOON: 'Due soon', OPEN: 'Open' }
export const taskRows = (tasks: readonly FamilyTaskData[]): Row[] => tasks.map((t) => ({ task: t.title, dueDate: t.dueDate, state: TASK_STATES[t.state] }))

export const OBLIGATION_COLUMNS: readonly ColumnInput[] = [col('obligation', 'Obligation'), col('dueDate', 'Due', 'DATE'), col('status', 'State'), col('evidence', 'Evidence')]
export const obligationRows = (items: readonly ConnectObligationData[]): Row[] =>
  items.map((o) => ({ obligation: o.name, dueDate: o.dueDate, status: o.timingLabel, evidence: o.evidenceStatus }))
