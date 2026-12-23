import type { DataScopeResult, DataScopeTie } from '../../../shared/api/types'
import { Button } from '../../../shared/ui/Button'
import { Grid3x3, Info } from '../../../shared/ui/icons'
import { formatDate, formatValue, formatVariance } from '../../../shared/widgets/logic/format'
import { cellText, fieldLabel, memberName } from '../logic/result'
import { COMPARE_LABELS, type Analysis } from '../logic/spec'
import type { Dataset } from '../logic/types'
import { Panel } from './Panel'
import type { PickedCell } from './Pivot'

interface XrayProps { d: Dataset; a: Analysis; result: DataScopeResult; picked: PickedCell; names: ReadonlyMap<string, string>; registryVersion: string; tie?: DataScopeTie; onRecords: () => void; onClose: () => void }

/** The working behind one figure: its formula with the actual parts, what was filtered, which dates, and whether it agrees with its own page. */
export function XrayPanel({ d, a, result, picked, names, registryVersion, tie, onRecords, onClose }: XrayProps) {
  const { cell, members } = picked
  const m = result.measures[picked.measure]
  if (!m) return null
  // A lens keeps the figure it came from as the numerator, in that figure's own unit.
  const plain = d.measures.find((x) => x.code === m.code) ?? m
  const [top, bottom] = result.lens ? [plain.label, result.lens.startsWith('PER_') ? 'Beds (month-end average)' : 'Divided by'] : plain.formula.split(' / ')
  const partUnit = result.lens ? plain.unit : 'COUNT'
  const isRatio = result.lens ? true : !plain.addsUp
  const raw = (v: number | null | undefined) => (v === null || v === undefined ? 'None' : formatValue(v, v % 1 === 0 && partUnit === 'COUNT' ? 'COUNT' : partUnit === 'COUNT' ? 'SCORE' : partUnit))
  const against = result.compare ? COMPARE_LABELS[result.compare] : undefined
  const item = tie?.items.find((x) => x.measure === m.code)

  return (
    <Panel title="X-ray" subtext={`${m.label}: ${cellText(cell, m.unit)}`} icon={Info} onClose={onClose}>
      <p>{members.length === 0 ? 'The total.' : members.map((x) => `${x.field}: ${x.label}`).join('; ')}</p>
      {d.minimumGroup
        ? <p className="muted">The records behind figures about residents are not shown.</p>
        : picked.filters
        ? <div className="work-actions"><Button icon={Grid3x3} variant="secondary" onClick={onRecords}>Show the records</Button></div>
        : <p className="muted">"Other" folds several members together, so its records are not listed.</p>}
      <dl className="ds-xray">
        <dt>Definition</dt><dd>{plain.formula}</dd>
        {isRatio && cell.numerator !== null && cell.numerator !== undefined && <><dt>{top}</dt><dd>{raw(cell.numerator)}</dd></>}
        {isRatio && cell.denominator !== null && cell.denominator !== undefined && <><dt>{bottom ?? 'Divided by'}</dt><dd>{result.lens?.startsWith('PER_') ? formatValue(cell.denominator, 'SCORE') : raw(cell.denominator)}</dd></>}
        {against && <><dt>{against}</dt><dd>{cell.compare === null || cell.compare === undefined ? 'None' : `${formatValue(cell.compare, m.unit)}, change ${formatVariance(cell.change, undefined, m.unit)}`}</dd></>}
        {result.compareFromDate && result.compareToDate && <><dt>Compared period</dt><dd>{formatDate(result.compareFromDate)} to {formatDate(result.compareToDate)}</dd></>}
        <dt>Period</dt><dd>{formatDate(result.fromDate)} to {formatDate(result.toDate)}</dd>
        <dt>As of</dt><dd>{formatDate(result.asOfDate)}</dd>
        <dt>Filters</dt><dd>{a.filters.length === 0 ? 'None' : a.filters.map((f) => `${fieldLabel(d, f.dimension)}: ${f.values.map((v) => memberName(names, f.dimension, v)).join(', ')}`).join('; ')}</dd>
        <dt>Source</dt><dd>{d.label}. {d.description}</dd>
        <dt>Access</dt><dd>{result.propertiesInScope} {result.propertiesInScope === 1 ? 'property' : 'properties'}</dd>
        <dt>Definitions version</dt><dd>{registryVersion}</dd>
        {tie && <><dt>Ties out</dt><dd>{tie.status === 'NOT_COMPARABLE' ? tie.reason : item
          ? `${tie.source} shows ${formatValue(item.there, item.unit)} for the total: ${item.matches ? 'they match' : `DataScope shows ${formatValue(item.here, item.unit)}`}.`
          : 'This figure is not on another page.'}</dd></>}
      </dl>
    </Panel>
  )
}
