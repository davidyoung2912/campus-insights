import type { ValueFindingData, ValueQuarter } from '../../../shared/api/types'
import type { ColumnInput } from '../../../shared/widgets/logic/table'

export const QUARTER_COLUMNS: ColumnInput[] = [
  { key: 'quarter', label: 'Quarter', dataType: 'TEXT' }, { key: 'found', label: 'Found', dataType: 'NUMBER' }, { key: 'acted', label: 'Acted on', dataType: 'NUMBER' },
  { key: 'measured', label: 'Measured', dataType: 'CURRENCY' }, { key: 'estimated', label: 'Estimated', dataType: 'CURRENCY' }, { key: 'notKnown', label: 'Not known, findings', dataType: 'NUMBER' },
]

export const FINDING_COLUMNS: ColumnInput[] = [
  { key: 'title', label: 'Finding', dataType: 'TEXT' }, { key: 'property', label: 'Property', dataType: 'TEXT' }, { key: 'found', label: 'Found', dataType: 'DATE' },
  { key: 'acted', label: 'Acted on', dataType: 'DATE' }, { key: 'amount', label: 'Amount found', dataType: 'CURRENCY' }, { key: 'basis', label: 'Basis', dataType: 'TEXT' },
  { key: 'value', label: 'Value', dataType: 'CURRENCY' },
]

const BASIS: Record<string, string> = { MEASURED: 'Measured', ESTIMATED: 'Estimated', UNKNOWN: 'Not known' }
export const basisText = (basis: string): string => BASIS[basis] ?? basis

/** A quarter with no finding of a basis has nothing to show for it, which is not zero money. */
export const quarterRows = (quarters: readonly ValueQuarter[]) =>
  quarters.map((q) => ({ quarter: q.quarter, found: q.found, acted: q.acted, measured: q.measuredCount ? q.measuredAmount : null, estimated: q.estimatedCount ? q.estimatedAmount : null, notKnown: q.notKnown }))

export const findingRows = (findings: readonly ValueFindingData[]) =>
  findings.map((f) => ({ title: f.title, route: f.route, property: f.propertyName, found: f.foundDate, acted: f.actedDate ?? null, amount: f.foundAmount, basis: basisText(f.basis), value: f.value ?? null }))
