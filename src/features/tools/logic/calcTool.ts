import type { ToolInputSpec, ToolRunRequest } from '../../../shared/api/types'
import type { ToolContext } from '../../../shared/tools/toolContext'
import { formatValue, isNumber, NOT_AVAILABLE } from '../../../shared/widgets/logic/format'

/**
 * The one form and result wording of the server's calculating tools. Framework-free. The server does every calculation and checks every limit again; this only builds the request from what
 * was typed and writes what came back.
 */
export type TypedValues = Readonly<Record<string, string>>

export interface BuiltRequest {
  request: ToolRunRequest
  /** By input key; a request with a problem is not sent. */
  problems: Record<string, string>
}

/** Kinds whose value is not a number; they travel with the choices. */
const WRITTEN: readonly string[] = ['DATE', 'TEXT', 'CHOICE']
export const MAX_TEXT = 200
export const isWritten = (kind: string): boolean => WRITTEN.includes(kind)

/** A tool that asks for properties compares those, so the page's region and property do not apply to it. */
export function buildRequest(context: ToolContext, inputs: readonly ToolInputSpec[], typed: TypedValues, propertyIds?: readonly string[], choices: Readonly<Record<string, string>> = {}): BuiltRequest {
  const filters: Record<string, string> = {}
  const set = (key: string, value: string | undefined) => { if (value) filters[key] = value }
  if (!propertyIds) {
    set('propertyId', context.propertyId)
    if (!context.propertyId) set('regionId', context.regionId)
  }
  set('academicYearId', context.academicYearId)
  set('termType', context.termType)

  const values: Record<string, number> = {}
  const problems: Record<string, string> = {}
  const chosen: Record<string, string> = { ...choices }
  for (const input of inputs) {
    if (isWritten(input.kind)) {
      const written = typed[input.key]?.trim()
      if (written) chosen[input.key] = written
      continue
    }
    // An empty box means "use the page's value".
    const text = typed[input.key]?.replace(/,/g, '').trim()
    if (!text) continue
    const n = Number(text)
    if (!Number.isFinite(n) || n < input.min || n > input.max) problems[input.key] = `Enter a number from ${formatValue(input.min, 'COUNT')} to ${formatValue(input.max, 'COUNT')}.`
    else if (input.kind === 'INTEGER' && !Number.isInteger(n)) problems[input.key] = 'Enter a whole number.'
    else values[input.key] = n
  }
  return { request: { filters, inputs: values, ...(propertyIds ? { propertyIds: [...propertyIds] } : {}), ...(Object.keys(chosen).length > 0 ? { choices: chosen } : {}) }, problems }
}

const money = (value: number, currency: string) => new Intl.NumberFormat('en-US', { style: 'currency', currency, maximumFractionDigits: Number.isInteger(value) ? 0 : 2 }).format(value)

/** A value in its unit. A missing one is "Not available", never 0. */
export function toolValue(value: number | null | undefined, unit: string, currency?: string): string {
  if (!isNumber(value)) return NOT_AVAILABLE
  return unit === 'CURRENCY' ? money(value, currency ?? 'USD') : formatValue(value, unit)
}

/** The change with its sign written out, so it never rests on colour. Percentages change in points. */
export function toolDelta(delta: number | null | undefined, unit: string, currency?: string): string | null {
  if (!isNumber(delta)) return null
  const shown = unit === 'PERCENT' ? `${Math.abs(delta * 100).toFixed(1)} points` : toolValue(Math.abs(delta), unit, currency)
  if (delta === 0) return 'no change'
  return `${delta > 0 ? '+' : '−'}${shown}`
}

/** What a choice was made in: a different property, region, year or term starts the choices afresh, since the old one may not be an option there. */
export const scopeKey = (context: ToolContext): string => [context.propertyId, context.regionId, context.academicYearId, context.termType].join('|')

/** What the box shows for an input the person has not typed into: the value the tool ran with. */
export const pageValue = (value: number | null | undefined): string => (isNumber(value) ? String(value) : '')
