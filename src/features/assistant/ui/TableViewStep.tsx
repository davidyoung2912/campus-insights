import { useEffect, useId, useRef, useState, useSyncExternalStore } from 'react'
import { countWinstonProposal, previewWinstonProposal } from '../../../shared/api/endpoints'
import { isApiError } from '../../../shared/api/errors'
import type { ProposalPreviewData } from '../../../shared/api/types'
import { Button } from '../../../shared/ui/Button'
import { ArrowLeft, Check, Eye, RotateCcw, X } from '../../../shared/ui/icons'
import { applyColumnFilters, type TableView } from '../../../shared/widgets/logic/tableFilters'
import { applyChange, interpretTableRequest, isEmptyChange, toWireView } from '../../../shared/widgets/logic/tableIntent'
import { saveNamed } from '../../../shared/widgets/logic/tableNamed'
import { chooseTable, subscribeTables, tableEntries, tableHandle } from '../../../shared/widgets/logic/tableBridge'

/** Counting is best effort: a failed count never gets in the way of the person's step. */
const count = (outcome: 'OFFERED' | 'CONFIRMED' | 'DISMISSED', pageCode: string) => void countWinstonProposal({ kind: 'TABLE_VIEW', outcome, pageCode }).catch(() => undefined)

const EXAMPLE = 'sort by cost, highest first, only late, show 10 rows'

/**
 * Winston sets up a table (table experience plan, P8). The person says how in their own words; the words are read here, in the browser, against the table's own columns and values, and only the
 * structured result (column keys, a sort, filters, rows) goes to the server, which checks it and says what it would do. Applying changes how the table is drawn and nothing else, and one
 * button undoes it. Keeping the result as a named view is optional and saves it for the person alone.
 */
export function TableViewStep({ typed, pageCode, onDone }: { typed: string; pageCode: string; onDone: () => void }) {
  const entries = useSyncExternalStore(subscribeTables, tableEntries)
  // "Arrange <table title>" comes from the chip on a table: it names the table and carries no arrangement yet.
  const named = (() => { const t = /^arrange\s+(.+)$/i.exec(typed.trim())?.[1]?.toLowerCase(); return t ? entries.find((e) => e.title.toLowerCase() === t) ?? null : null })()
  const [text, setText] = useState(named ? '' : typed)
  const [picked, setPicked] = useState<string | null>(named?.id ?? null)
  const [preview, setPreview] = useState<ProposalPreviewData | null>(null)
  const [problem, setProblem] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [result, setResult] = useState<{ id: string; before: TableView; summary: string; undone: boolean } | null>(null)
  const headingId = useId()
  const textId = useId()
  const tableId = useId()
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  useEffect(() => { count('OFFERED', pageCode) }, [pageCode])

  const entry = entries.find((e) => e.id === picked) ?? chooseTable(text, entries)
  const handle = entry ? tableHandle(entry.id) : null
  const read = handle && text.trim() ? interpretTableRequest(text, handle.columns, handle.rows) : null
  const change = read?.change
  const asks = !!change && !isEmptyChange(change)
  const keepAs = change?.name && handle?.canKeep ? change.name : undefined

  const edit = (next: string) => { setText(next); setPreview(null); setProblem(null) }

  const review = async () => {
    if (!handle || !change) return
    if (!asks) { setProblem('Say how to arrange the table: a sort, a filter, the rows shown or the columns.'); return }
    setBusy(true)
    setProblem(null)
    try {
      setPreview((await previewWinstonProposal({ kind: 'TABLE_VIEW', params: { view: toWireView(change, handle.columns, keepAs) } })).data)
    } catch (e) { setProblem(isApiError(e) ? e.message : 'That did not work. Nothing was changed; try again.') } finally { setBusy(false) }
  }

  const apply = () => {
    if (!entry || !handle || !change) return
    const before = handle.view
    let next = applyChange(before, change, handle.columns)
    if (keepAs) {
      const kept = saveNamed(next, keepAs)
      if (kept.problem) { setProblem(kept.problem); return }
      next = kept.view
    }
    handle.setView(next)
    const matching = applyColumnFilters(handle.rows, handle.columns, next.filters).length
    count('CONFIRMED', pageCode)
    setResult({ id: entry.id, before, summary: matching === handle.rows.length ? 'All ' + matching + ' rows are showing.' : matching + ' of ' + handle.rows.length + ' rows match.', undone: false })
  }

  const undo = () => {
    if (!result) return
    const table = tableHandle(result.id)
    if (!table) { setProblem('That table is no longer on the page.'); return }
    table.setView(result.before)
    setResult({ ...result, undone: true })
  }

  const cancel = () => { count('DISMISSED', pageCode); onDone() }

  return (
    <section aria-labelledby={headingId} className="stack winston-review">
      <h3 id={headingId} ref={heading} tabIndex={-1}>Set up this table</h3>
      {result ? (
        <>
          <p role="status">{result.undone ? 'Undone. The table is as it was.' : 'Done. ' + result.summary}</p>
          {problem && <p role="alert" className="field__error"><span>{problem}</span></p>}
          <div className="briefing__actions">
            {!result.undone && <Button icon={RotateCcw} variant="secondary" onClick={undo}>Undo</Button>}
            <Button icon={ArrowLeft} variant="secondary" onClick={onDone}>Back</Button>
          </div>
        </>
      ) : (
        <>
          {entries.length > 1 && (
            <div className="field">
              <div className="field__top"><label htmlFor={tableId}>Table</label></div>
              <select id={tableId} className="field__input" value={entry?.id ?? ''} onChange={(e) => { setPicked(e.target.value); setPreview(null) }}>
                {entries.map((e) => <option key={e.id} value={e.id}>{e.title}</option>)}
              </select>
            </div>
          )}
          {!entry && <p>There is no table on this page that Winston can set up.</p>}
          {entry && (
            <>
              <div className="field">
                <div className="field__top"><label htmlFor={textId}>How should {entry.title} be arranged?</label></div>
                <input id={textId} className="field__input" autoComplete="off" maxLength={300} value={text} placeholder={'For example: ' + EXAMPLE} onChange={(e) => edit(e.target.value)} />
              </div>
              <p className="muted">I read this here on your screen, against this table's own columns and values. I can sort, keep only rows with a value or a range, set the rows shown, hide or show columns, and keep the result as a named view ("save as …").</p>
              {read && (
                <div aria-live="polite">
                  {read.lines.length > 0 && <ul className="plain-list">{read.lines.map((l) => <li key={l}>{l}</li>)}</ul>}
                  {read.unmatched.length > 0 && <p className="muted">I could not use: {read.unmatched.join('; ')}. This table's columns are {handle?.columns.map((c) => c.label).join(', ')}.</p>}
                  {change?.name && !handle?.canKeep && <p className="muted">Keeping a named view needs you to be signed in, so I will only arrange the table.</p>}
                </div>
              )}
            </>
          )}
          {preview && (
            <div role="status">
              <ul className="plain-list">{preview.lines.map((l) => <li key={l}>{l}</li>)}</ul>
              <p className="muted">{preview.willNot}</p>
            </div>
          )}
          {problem && <p role="alert" className="field__error"><span>{problem}</span></p>}
          <div className="briefing__actions">
            {preview
              ? <Button icon={Check} disabled={busy} onClick={apply}>Apply</Button>
              : <Button icon={Eye} disabled={busy || !entry} onClick={() => void review()}>Review</Button>}
            <Button icon={X} variant="secondary" disabled={busy} onClick={cancel}>Cancel</Button>
          </div>
        </>
      )}
    </section>
  )
}
