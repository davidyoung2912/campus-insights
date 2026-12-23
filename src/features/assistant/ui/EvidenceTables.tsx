import { Fragment } from 'react'
import { Link } from 'react-router'
import { TableWrap } from '../../../shared/ui/TableWrap'
import { Picture } from '../../../shared/visual/ui/Picture'
import type { AiEvidenceTable } from '../../../shared/api/types'
import { labelHelp, labelWord } from '../../../shared/widgets/logic/recommendation'
import { detailOf, evidenceBars, evidenceCount, rowRoute, visibleTables } from '../logic/evidenceTable'

/**
 * The labelled evidence behind an answer, as tables the server built from the numbers a tool returned. Every row says whether it is Known (calculated) or Indicated (a measured relationship that fits
 * an explanation, never a cause). In the narrow page sheet the tables fold so the answer stays first.
 */
export function EvidenceTables({ tables, compact = false }: { tables: readonly AiEvidenceTable[] | undefined; compact?: boolean }) {
  const shown = visibleTables(tables)
  if (shown.length === 0) return null
  const body = shown.map((t, n) => {
    const bars = evidenceBars(t)
    return (
    <Fragment key={t.title}>
    {bars && <Picture id={`evidence-${n}`} data={bars} points={[]} />}
    <TableWrap>
      <table className="table">
        <caption>{t.title}{t.basis && <span className="muted"> {t.basis}</span>}</caption>
        <thead>
          <tr><th scope="col">Evidence</th><th scope="col">Item</th><th scope="col" className="num">Value</th><th scope="col">Set against</th></tr>
        </thead>
        <tbody>
          {t.rows.map((r) => {
            const route = rowRoute(r)
            return (
              <tr key={`${r.label}|${r.item}`}>
                <td><span className="chip" title={labelHelp(r.label)}>{labelWord(r.label)}</span></td>
                <th scope="row">{route ? <Link to={route}>{r.item}</Link> : r.item}</th>
                <td className="num">{r.value}</td>
                <td>{detailOf(r)}</td>
              </tr>
            )
          })}
        </tbody>
      </table>
    </TableWrap>
    </Fragment>
    )
  })
  return compact
    ? <details className="fold"><summary><h4>Evidence ({evidenceCount(shown)})</h4></summary>{body}</details>
    : <><h4>Evidence</h4>{body}</>
}
