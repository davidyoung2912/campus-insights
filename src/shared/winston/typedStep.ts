import type { WinstonProposalParams } from '../api/types'
import { TABLE_COMMAND } from '../widgets/logic/tableIntent'
import { TITLED, type ProposalKind } from './proposals'

/**
 * A typed request ("save this view") opens the matching step instead of going to Winston as a question. Only a command at the start of the sentence counts, so "how do I save a view?"
 * is still a question. Nothing happens beyond opening the review: the person still confirms. Where two kinds share wording, the first one this page offers wins. Framework-free.
 */
const COMMANDS: readonly (readonly [ProposalKind, RegExp])[] = [
  ['SAVE_VIEW', /^save (this |the |my )?(current )?view\b/],
  ['SAVE_SCENARIO', /^save (a |this |the )?(what.if )?scenario\b/],
  ['EXPORT_TABLE', /^(download|export)( this| the| a| my)?( \w+){0,3} (table|csv|data)\b|^(download|export) (this|it)\b/],
  ['CREATE_REPORT_DRAFT', /^(start|create|draft|make) (a |the )?report\b/],
  ['SUBMIT_REPORT', /^submit (this |the |my |a )?report\b/],
  ['SET_SCHEDULE', /^schedule (this |the |a |my )?report\b/],
  ['REQUEST_RECIPIENT', /^(add|ask for|request) (a )?(report )?recipient\b/],
  ['ADD_MEETING_ITEM', /^add (this|the)( \w+)? to (a |the |my )?(meeting|pack|agenda)\b/],
  ['RECORD_MEETING', /^(record|log) (the |a |this |my )?meeting\b/],
  ['ANNOTATE', /^(add|write|leave) (a )?note\b/],
  ['COMMENT_ACTION', /^(add|write|leave) (a )?(note|comment)\b|^comment\b/],
  ['BULK_ACTIONS', /^(create|draft|make|raise) actions\b/],
  ['CREATE_ACTION', /^(create|draft|make|raise|add) (an |a )?action\b/],
  ['UPDATE_ACTION', /^(update|reassign|complete|close) (this |the )?action\b|^(change|set) (the )?(due date|owner|status)\b/],
  ['UPDATE_EXCEPTION', /^(update|resolve|dismiss) (this |the )?exception\b/],
  ['MARK_NOTIFICATIONS_READ', /^mark (all |my |the )*notifications?( as)? read\b/],
  ['FORECAST_VERSION', /^(start|create|save|make) (a )?(new )?forecast version\b/],
  ['RESET_HOME', /^reset (my )?home\b/],
  ['PARTNER_ISSUE', /^(raise|log|create) (a |an )?(partner )?issue\b/],
  ['GATE_EVIDENCE', /^add (stage )?(gate )?evidence\b/],
  // Last, so a saved view or an export keeps its own wording. The sheet offers it only on a page with a table Winston may arrange.
  ['TABLE_VIEW', TABLE_COMMAND],
]

const POLITE = /^(please |can you |could you |winston,? |i want to |i would like to |i'd like to )+/

const TEXT_KINDS: readonly ProposalKind[] = ['ANNOTATE', 'COMMENT_ACTION', 'UPDATE_EXCEPTION', 'RECORD_MEETING']

/**
 * What else the person typed, as starting values they can edit: the words after a colon become the title or the note ("add a note: chased the vendor"), "save this view as West" names
 * it, and "resolve" or "dismiss" picks the exception's status. Nothing typed is sent anywhere until they review and confirm.
 */
export function typedDetails(kind: ProposalKind, text: string): WinstonProposalParams {
  // For a table the whole sentence is the request; it is read in the browser and never sent as text.
  if (kind === 'TABLE_VIEW') return { text: text.trim() }
  const colon = text.indexOf(':')
  const after = colon >= 0 ? text.slice(colon + 1) : TITLED.includes(kind) ? / (?:as|called|named|titled) (.+)$/i.exec(text)?.[1] ?? '' : ''
  const detail = after.trim().replace(/^["“](.*)["”]$/, '$1')
  const verb = /\b(resolve|dismiss)\b/i.exec(colon >= 0 ? text.slice(0, colon) : text)?.[1]?.toLowerCase()
  return {
    ...(detail && TITLED.includes(kind) ? { title: detail } : {}),
    ...(detail && TEXT_KINDS.includes(kind) ? { text: detail } : {}),
    ...(kind === 'UPDATE_EXCEPTION' && verb ? { statusCode: verb === 'resolve' ? 'RESOLVED' as const : 'DISMISSED' as const } : {}),
  }
}

export function typedStep(text: string, offered: readonly ProposalKind[]): ProposalKind | null {
  const said = text.trim().toLowerCase().replace(/\s+/g, ' ').replace(POLITE, '')
  return COMMANDS.find(([kind, words]) => offered.includes(kind) && words.test(said))?.[0] ?? null
}
