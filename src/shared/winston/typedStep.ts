import type { ProposalKind } from './proposals'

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
]

const POLITE = /^(please |can you |could you |winston,? |i want to |i would like to |i'd like to )+/

export function typedStep(text: string, offered: readonly ProposalKind[]): ProposalKind | null {
  const said = text.trim().toLowerCase().replace(/\s+/g, ' ').replace(POLITE, '')
  return COMMANDS.find(([kind, words]) => offered.includes(kind) && words.test(said))?.[0] ?? null
}
