/**
 * The one shape every picture is drawn from (docs/visual-pages-plan.md, 3.1). An app maps its own response to marks in its domain folder; the kit draws them and gives each
 * the same interaction. Every word and figure on a mark comes from the server's response: nothing here adds, averages or works one value out from others. Framework-free.
 */

export const PICTURE_KINDS = ['journey', 'flow', 'steps', 'timeline', 'rail', 'span', 'calendar', 'lanes', 'ring', 'split', 'bars', 'dots', 'tiles', 'arrows'] as const
export const DEPTH_KINDS = ['skyline', 'building', 'terrain', 'river', 'flowmap', 'stairs', 'daytheatre', 'dial', 'gauge', 'swimlanes'] as const
export type FlatKind = (typeof PICTURE_KINDS)[number]
export type DepthKind = (typeof DEPTH_KINDS)[number]
export type PictureKind = FlatKind | DepthKind

export const MARK_STATES = ['done', 'current', 'next', 'later', 'good', 'watch', 'bad', 'neutral'] as const
export type MarkState = (typeof MARK_STATES)[number]

/** State is told by a glyph and words as well as colour. */
export const STATE_GLYPHS: Readonly<Record<MarkState, string>> = { done: '✓', current: '◆', next: '▲', later: '○', good: '✓', watch: '!', bad: '✕', neutral: '•' }
export const STATE_WORDS: Readonly<Record<MarkState, string>> = { done: 'Done', current: 'Now', next: 'Next', later: 'Later', good: 'On track', watch: 'Watch', bad: 'Attention', neutral: '' }

export interface Mark {
  id: string
  label: string
  state?: MarkState
  /** The server's own words for the state ("Overdue"); the state's word is used when absent. */
  stateText?: string
  /** `YYYY-MM-DD`, from the server. */
  date?: string
  /** The last day of a span. */
  end?: string
  /** A time of day as the server wrote it. */
  time?: string
  /** Minutes after midnight, for lanes and dials. */
  start?: number
  finish?: number
  /** For placing and sizing only. */
  value?: number | null
  /** The value as it is to be read. */
  valueText?: string
  target?: number | null
  targetText?: string
  /** How large the thing itself is (beds), for a tower's base. Say the figure in `detail` too: it is not read from the drawing. */
  footprint?: number | null
  /** A row or building: the second axis of tiles, terrain and building. */
  group?: string
  /** A column: a host, an owner, a week. */
  lane?: string
  /** Ids of the marks this one leads to or holds up. */
  to?: readonly string[]
  /** The DOM id of the matching row below the picture. */
  row?: string
  /** Where the matching row is, when it is on another page. */
  href?: string
  /** A value the server withheld ("Fewer than 5") or does not have: drawn hatched, never worked out. */
  hidden?: boolean
  /** Planned or projected, not yet observed: drawn hatched. */
  projected?: boolean
  /** More lines for the detail card. */
  detail?: readonly string[]
}

export interface PictureData {
  kind: PictureKind
  title: string
  marks: readonly Mark[]
  /** The server's as-of date. Without it there is no today marker; the device clock is never read. */
  today?: string
  /** A limit the server sent: the ring's total, a gauge's threshold, bars' scale. */
  limit?: number
  limitText?: string
  /** What a gauge calls its line ("target"); "limit" when absent. */
  limitWord?: string
}

/** What a depth picture draws as when flat: the same values without the isometric faces. The others are only shaded, which the stylesheet removes. */
export const FLAT_KIND: Partial<Record<PictureKind, PictureKind>> = { skyline: 'bars', stairs: 'bars', terrain: 'tiles', building: 'tiles' }

export const HIDDEN_TEXT = 'Not shown'

/** Kinds that place marks against each other in time: one point alone says nothing. */
const NEEDS_TWO: readonly PictureKind[] = ['timeline', 'rail']

/** Quiet when empty: nothing is drawn for an empty list, and timelines and rails need at least two points. */
export const shouldDraw = (p: PictureData): boolean => p.marks.length >= (NEEDS_TWO.includes(p.kind) ? 2 : 1)

export const stateWords = (m: Mark): string => m.stateText ?? (m.state ? STATE_WORDS[m.state] : '')

export const valueWords = (m: Mark): string => (m.hidden ? m.valueText ?? HIDDEN_TEXT : m.valueText ?? '')

/** The lines of a mark's detail card and of the plain list: only what the response carried. */
export function markFacts(m: Mark): string[] {
  const when = m.date ? (m.end ? `${dayText(m.date)} to ${dayText(m.end)}` : dayText(m.date)) : ''
  return [m.lane, m.group, when, m.time, stateWords(m), valueWords(m), m.targetText, m.projected ? 'Projected' : '', ...(m.detail ?? [])].filter((s): s is string => !!s)
}

export const markText = (m: Mark): string => [m.label, ...markFacts(m)].join(', ')

/** How many marks a picture's spoken label names before it says there are more. */
export const LABEL_MARKS = 4

/** The one-sentence text label of a picture. No counts: the client states no total the server did not send. */
export function describePicture(p: PictureData): string {
  const named = p.marks.slice(0, LABEL_MARKS).map((m) => [m.label, stateWords(m), valueWords(m)].filter(Boolean).join(' '))
  return `${p.title}: ${named.join('; ')}${p.marks.length > LABEL_MARKS ? '; and more' : ''}.`
}

const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']

/** `2026-12-22` as "22 Dec"; anything else is returned as it came. */
export function dayText(iso: string): string {
  const m = /^(\d{4})-(\d{2})-(\d{2})/.exec(iso)
  return m ? `${Number(m[3])} ${MONTHS[Number(m[2]) - 1] ?? m[2]}` : iso
}
