/** The pictures of Automations (docs/visual-pages-plan.md, VI6). Each says only what its response said. */
import type { AutomationList } from '../../../shared/api/types'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'

/** The most automations on the map. A starting value, untuned. */
export const AUTOMATIONS_DRAWN = 6

const STATE: Readonly<Record<string, [MarkState, string]>> = { ON: ['good', 'On'], OFF: ['neutral', 'Off'] }

/** When, draft, tell: triggers and roles that automations share are one node each. */
export function automationMap(items: AutomationList['items']): PictureData {
  const shown = items.slice(0, AUTOMATIONS_DRAWN)
  const triggers = [...new Set(shown.map((a) => a.triggerLabel))]
  const roles = [...new Set(shown.map((a) => a.notifyRoleLabel))]
  const marks: Mark[] = [
    ...triggers.map((t, i) => ({ id: `when-${i}`, label: t, valueText: 'When', to: shown.filter((a) => a.triggerLabel === t).map((a) => a.id) })),
    ...shown.map((a) => {
      const [state, stateText] = STATE[a.state] ?? (['watch', 'Not yet on'] as const)
      return { id: a.id, label: a.actionTitle, valueText: `Draft, ${stateText.toLowerCase()}`, state, stateText, to: [`tell-${roles.indexOf(a.notifyRoleLabel)}`], detail: [a.title] }
    }),
    ...roles.map((r, i) => ({ id: `tell-${i}`, label: r, valueText: 'Tell' })),
  ]
  return { kind: 'flowmap', title: 'When, draft and tell', marks: shown.length === 0 ? [] : marks }
}

/** The dry run of the one being composed, with the server's count of how often it would have fired. */
export function dryRunMap(run: { days: number; times: number; properties: number }, when: string, draft: string, tell: string): PictureData {
  return {
    kind: 'flowmap', title: 'The dry run',
    marks: [
      { id: 'when', label: when, valueText: `${run.times} times in ${run.days} days`, to: ['draft'] },
      { id: 'draft', label: draft, valueText: `${run.properties} properties`, to: ['tell'] },
      { id: 'tell', label: tell, valueText: 'Told' },
    ],
  }
}
