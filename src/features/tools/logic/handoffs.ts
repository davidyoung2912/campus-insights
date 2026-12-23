/**
 * Where a tool's result can go next (docs/tool-drawer-plan.md, section 6). Framework-free. Nothing here changes anything: an action opens the form for the person to save, a question to
 * Winston is a fixed sentence (no input or result goes with it), and copying is text only.
 */
import type { ScenarioRequest, ToolResultData, ToolRunRequest } from '../../../shared/api/types'
import type { ToolContext } from '../../../shared/tools/toolContext'
import { toolDelta, toolValue } from './calcTool'

const OCCUPANCY = 'Why did leased occupancy change?'
const COMPARE = 'How do the properties compare on leased occupancy?'
const NOI = 'Why is NOI off budget?'

/** Only tools whose subject Winston can answer about have a question. */
const QUESTIONS: Readonly<Record<string, string>> = {
  'pace-target': OCCUPANCY, 'net-rent': OCCUPANCY, 'funnel-back': OCCUPANCY, whatif: OCCUPANCY,
  compare: COMPARE, visit: OCCUPANCY,
  'noi-sense': NOI, dscr: NOI, value: NOI, 'variance-note': NOI, 'close-check': NOI,
}

export const winstonQuestion = (code: string): string | null => QUESTIONS[code] ?? null

/** The longest title the New action form takes. */
const MAX_TITLE = 200

export const actionTitle = (toolTitle: string, scope: string): string => `Follow up: ${toolTitle} (${scope})`.slice(0, MAX_TITLE)

/** The longest details the New action form takes. */
const MAX_DETAILS = 2000

/**
 * What the New action form opens with (router state; the person reviews and saves). With an exception selected the action is linked to it; otherwise a tool's draft or answer goes
 * into the details.
 */
export function actionState(toolTitle: string, context: Pick<ToolContext, 'line' | 'propertyId' | 'subject'>, data: Pick<ToolResultData, 'draft' | 'summary'>) {
  const title = actionTitle(toolTitle, context.line)
  if (context.subject?.type === 'exception') return { draftException: { exceptionId: context.subject.id, propertyId: context.propertyId, title } }
  const details = (data.draft ?? data.summary)?.slice(0, MAX_DETAILS)
  return { draftAction: title, ...(details ? { draftDetails: details } : {}) }
}

/** The result as plain text: the scope, the figures, and how they were worked out, so a pasted figure keeps its basis. */
export function resultText(title: string, scope: string, data: ToolResultData, asOf: string | null): string {
  const currency = data.currencyCode
  const lines = [`${title} (${scope})`]
  if (data.hypothetical) lines.push('Hypothetical: not a forecast or a commitment.')
  if (data.summary) lines.push(data.summary)
  for (const f of data.facts) lines.push(`${f.label}: ${toolValue(f.value, f.unit, currency)}`)
  if (data.comparison) {
    const { baseLabel, scenarioLabel } = data.comparison
    for (const l of data.comparison.lines) {
      const delta = toolDelta(l.delta, l.unit, currency)
      lines.push(`${l.label}: ${scenarioLabel} ${toolValue(l.scenario, l.unit, currency)}, ${baseLabel} ${toolValue(l.base, l.unit, currency)}${delta ? ` (${delta})` : ''}`)
    }
  }
  if (data.table) {
    lines.push('', data.table.caption)
    const columns = data.table.columns
    for (const row of data.table.rows) lines.push(`${row.label}: ${columns.map((c, i) => `${columns.length > 1 ? `${c} ` : ''}${toolValue(row.values[i], row.unit, currency)}`).join(', ')}`)
  }
  lines.push('', 'How this was worked out', ...data.working.map((w) => `- ${w}`), data.basis)
  if (asOf) lines.push(`As of ${asOf}.`)
  return lines.join('\n')
}

/** The what-if on show, as a scenario to save: the inputs it actually ran with, over the same scope. Null when one of them has no value. */
export function scenarioRequest(name: string, run: ToolRunRequest, data: ToolResultData): ScenarioRequest | null {
  const ran = (key: string) => data.inputs.find((i) => i.key === key)?.value
  const paceShiftPoints = ran('paceShiftPoints')
  const rentChangePercent = ran('rentChangePercent')
  const offlineBeds = ran('offlineBeds')
  if (paceShiftPoints == null || rentChangePercent == null || offlineBeds == null || !name.trim()) return null
  const { propertyId, regionId, termType } = run.filters ?? {}
  return { name: name.trim(), paceShiftPoints, rentChangePercent, offlineBeds, ...(propertyId ? { propertyId } : {}), ...(regionId ? { regionId } : {}), ...(termType ? { termType } : {}) }
}
