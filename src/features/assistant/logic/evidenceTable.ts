import type { AiEvidenceRow, AiEvidenceTable } from '../../../shared/api/types'
import { safeRoute } from './assistantModel'
import type { Mark, PictureData } from '../../../shared/visual/logic/model'

/**
 * The evidence tables under a Winston answer, framework-free. The server builds them from the numbers a tool returned and sets every label; this only decides what is shown. A row never shows a
 * blank where the server sent a value, and a route opens only if it is a plain in-app path.
 */
export const MAX_EVIDENCE_TABLES = 3

/** The tables worth showing: at least one row, at most three. */
export function visibleTables(tables: readonly AiEvidenceTable[] | undefined): AiEvidenceTable[] {
  return (tables ?? []).filter((t) => t.rows.length > 0).slice(0, MAX_EVIDENCE_TABLES)
}

export const rowRoute = (row: AiEvidenceRow): string | null => (row.route ? safeRoute(row.route) : null)

/** "Compared with" and note in one cell, in that order, joined by a full stop; empty when neither is present. */
export function detailOf(row: AiEvidenceRow): string {
  return [row.against, row.note].filter((s): s is string => !!s && s.trim() !== '').map((s) => s.trim().replace(/\.$/, '')).join('. ')
}

/**
 * A table's values as bars, sized by the server's figures and read in its words. Drawn only when every row has a figure and none is below zero (a bar starts at zero),
 * and there are at least two to compare.
 */
export function evidenceBars(t: AiEvidenceTable): PictureData | null {
  if (t.rows.length < 2 || !t.rows.every((r) => typeof r.number === 'number' && r.number >= 0)) return null
  return { kind: 'bars', title: t.title, marks: t.rows.map((r, i): Mark => ({ id: `${i}:${r.item}`, label: r.item, value: r.number, valueText: r.value })) }
}

/** A short count for the fold's heading: the rows across all tables. */
export const evidenceCount = (tables: readonly AiEvidenceTable[]): number => tables.reduce((n, t) => n + t.rows.length, 0)
