/**
 * The depth pictures as chart forms (docs/visual-pages-plan.md, VP0): the server's series mapped to marks, with the table and sentence that say the same thing without the
 * picture. What a series and a point mean for each form is in FORMS below. Every figure is the server's; nothing is added up here. Pure.
 */
import { addDays, dayNumber, isoOfDay } from '../../visual/logic/dates'
import type { Mark, MarkState, PictureData, PictureKind } from '../../visual/logic/model'
import { factsFromMarks, showMePoints, type Point } from '../../visual/logic/showMe'
import type { ChartPointInput, ChartSeriesInput } from './chart'
import { isNumber } from './format'
import { pointName, stateOf, valueText, type FormTable } from './formsShared'

export type PictureFormKind = 'SKYLINE' | 'BUILDING' | 'TERRAIN' | 'RIVER' | 'FLOWMAP' | 'STAIRS' | 'DAYTHEATRE' | 'DIAL' | 'GAUGE' | 'SWIMLANES'

interface Form {
  picture: PictureKind
  noun: string
  /** What `y` is: a figure, or a state code as the status grid uses (0 problem, 1 watch, 2 good). */
  y: 'value' | 'state'
  /** What `low` and `high` are: days since 1970, minutes after midnight, or nothing. */
  span?: 'days' | 'minutes'
  /** What a series is. */
  series?: 'group' | 'lane'
  /** What `group` on a point is. */
  point?: 'group'
  /** Across is the point's own label (weeks, periods). */
  across?: boolean
}

export const FORMS: Readonly<Record<PictureFormKind, Form>> = {
  SKYLINE: { picture: 'skyline', noun: 'skyline of towers', y: 'value', point: 'group' },
  BUILDING: { picture: 'building', noun: 'view of buildings by unit', y: 'state', series: 'lane', point: 'group' },
  TERRAIN: { picture: 'terrain', noun: 'grid of columns', y: 'value', series: 'group', across: true },
  RIVER: { picture: 'river', noun: 'view of steps against dates', y: 'state', span: 'days' },
  FLOWMAP: { picture: 'flowmap', noun: 'map of stages', y: 'value' },
  STAIRS: { picture: 'stairs', noun: 'set of steps by period', y: 'value', series: 'group', across: true },
  DAYTHEATRE: { picture: 'daytheatre', noun: 'day by hour', y: 'state', span: 'minutes', series: 'lane' },
  DIAL: { picture: 'dial', noun: 'ring of the year', y: 'state', span: 'days' },
  GAUGE: { picture: 'gauge', noun: 'set of gauges against limits', y: 'value' },
  SWIMLANES: { picture: 'swimlanes', noun: 'set of lanes', y: 'state', span: 'days', series: 'lane' },
}
export const PICTURE_FORM_KINDS = Object.keys(FORMS) as readonly PictureFormKind[]
export const isPictureForm = (kind: string): kind is PictureFormKind => Object.hasOwn(FORMS, kind)

const STATE_OF: Readonly<Record<string, MarkState>> = { bad: 'bad', watch: 'watch', good: 'good', none: 'neutral' }

const clock = (minutes: number): string => `${String(Math.floor(minutes / 60)).padStart(2, '0')}:${String(minutes % 60).padStart(2, '0')}`

const markId = (s: ChartSeriesInput, p: ChartPointInput) => `${s.id}:${p.x}`

function toMark(form: Form, s: ChartSeriesInput, p: ChartPointInput, ids: ReadonlyMap<string, string>): Mark {
  const unit = s.unit ?? 'COUNT'
  const state = form.y === 'state' ? stateOf(p.y) : null
  const days = form.span === 'days' && isNumber(p.low)
  const minutes = form.span === 'minutes' && isNumber(p.low)
  const lane = form.series === 'lane' ? s.name : form.across ? pointName(p) : undefined
  const group = form.series === 'group' ? s.name : form.point === 'group' ? p.group : undefined
  const links = p.links?.flatMap((l) => ids.get(l.to) ?? [])
  return {
    id: markId(s, p),
    label: form.across ? `${s.name}, ${pointName(p)}` : pointName(p),
    ...(lane ? { lane } : {}),
    ...(group ? { group } : {}),
    ...(state ? { state: STATE_OF[state.key], ...(state.key === 'none' ? {} : { stateText: state.word }) } : { value: isNumber(p.y) ? p.y : null, valueText: valueText(p.y, unit), hidden: !isNumber(p.y) }),
    ...(isNumber(p.target) ? { target: p.target, targetText: valueText(p.target, unit) } : {}),
    ...(days ? { date: isoOfDay(p.low!), ...(isNumber(p.high) && p.high > p.low! ? { end: isoOfDay(p.high) } : {}) } : {}),
    ...(minutes ? { start: p.low!, finish: isNumber(p.high) ? p.high : undefined, time: clock(p.low!) } : {}),
    ...(links?.length ? { to: links } : {}),
  }
}

/**
 * A stack plan or room board as the Building look: one block for each bed or room, a row for each floor. The unit and any words move into the block's name, so the
 * form does not read a unit as a building of its own.
 */
export const asBuilding = (series: readonly ChartSeriesInput[]): ChartSeriesInput[] =>
  series.map((s) => ({
    ...s,
    points: s.points.map((p) => ({ x: p.x, y: p.y, label: [...new Set([String(p.x), p.label, p.group === s.name ? undefined : p.group].filter(Boolean))].join(', ') })),
  }))

/** The picture for a form. `asOfUtc` is the dashboard's own as-of time, the only source of "today". */
export function pictureFor(kind: PictureFormKind, title: string, series: readonly ChartSeriesInput[], asOfUtc?: string): PictureData {
  const form = FORMS[kind]
  // A link names a point by its x; the first series that has it wins.
  const ids = new Map<string, string>()
  for (const s of series) for (const p of s.points) if (!ids.has(String(p.x))) ids.set(String(p.x), markId(s, p))
  const today = asOfUtc && dayNumber(asOfUtc) !== null ? addDays(asOfUtc, 0) : undefined
  return { kind: form.picture, title, marks: series.flatMap((s) => s.points.map((p) => toMark(form, s, p, ids))), ...(today ? { today } : {}) }
}

export function pictureTable(kind: PictureFormKind, series: readonly ChartSeriesInput[]): FormTable {
  const form = FORMS[kind]
  const marks = pictureFor(kind, '', series).marks
  const has = (read: (m: Mark) => unknown) => marks.some((m) => !!read(m))
  const columns: [string, (m: Mark) => string, boolean][] = [
    ['Item', (m) => m.label, true],
    ['Group', (m) => m.group ?? '', has((m) => m.group)],
    ['Lane', (m) => m.lane ?? '', has((m) => m.lane) && !form.across],
    [form.y === 'state' ? 'State' : 'Value', (m) => (form.y === 'state' ? m.stateText ?? '' : m.valueText ?? ''), true],
    ['Limit', (m) => m.targetText ?? '', has((m) => m.targetText)],
    ['From', (m) => m.date ?? m.time ?? '', has((m) => m.date ?? m.time)],
    ['To', (m) => m.end ?? (m.finish === undefined ? '' : clock(m.finish)), has((m) => m.end ?? m.finish)],
    ['Leads to', (m) => (m.to ?? []).map((id) => marks.find((x) => x.id === id)?.label ?? '').join(', '), has((m) => m.to)],
  ]
  const shown = columns.filter(([, , on]) => on)
  return { head: shown.map(([h]) => h), rows: marks.map((m) => shown.map(([, read]) => read(m))) }
}

export function pictureSummary(kind: PictureFormKind, title: string, series: readonly ChartSeriesInput[]): string {
  if (!series.some((s) => s.points.length > 0)) return `${title}. No values to show.`
  return `${title}, a ${FORMS[kind].noun}. The table below lists every item.`
}

/** Show me for a form: the marks' own states, else the highest and lowest of like values. No totals, no cause, no verdict. */
export function picturePoints(data: PictureData, units: readonly (string | undefined)[]): Point[] {
  const fromStates = showMePoints(factsFromMarks(data.marks))
  if (fromStates.length > 0) return fromStates
  // Figures in different units are not compared.
  if (new Set(units.map((u) => u ?? 'COUNT')).size > 1) return []
  const valued = data.marks.filter((m) => !m.hidden && isNumber(m.value))
  if (valued.length < 2) return []
  const sorted = [...valued].sort((a, b) => b.value! - a.value!)
  const top = sorted[0]!
  const low = sorted.at(-1)!
  if (top.value === low.value) return []
  return [
    { markId: top.id, text: `${top.label} is the highest shown, at ${top.valueText}.` },
    { markId: low.id, text: `${low.label} is the lowest shown, at ${low.valueText}.` },
  ]
}
