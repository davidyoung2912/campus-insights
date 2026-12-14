import { Link } from 'react-router'
import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { getRecommendations } from '../../api/endpoints'
import { queryKeys } from '../../api/queryKeys'
import { Button } from '../../ui/Button'
import { Lightbulb, ListChecks } from '../../ui/icons'
import { useWorkspace } from '../../workspace/useWorkspace'
import { draftOf, emptyNote, hasRecommendations, labelHelp, recommendationPermission, labelWord, orderedEvidence, playbookWords, roleWords, wordingNote } from '../logic/recommendation'

/**
 * Suggested next steps under a chart (Phase 27 C5). Asked for on a click, so no other chart and no other visit pays for it. The steps come from playbooks chosen by the server, the evidence
 * carries a label on every line, and a step opens the New action dialog pre-filled for the person to review and save. It says what to check and when to re-measure; it never says why.
 */
export function ChartRecommendations({ metricCode }: { metricCode?: string | null }) {
  const { owner, user, selection } = useWorkspace()
  const [open, setOpen] = useState(false)
  const propertyId = selection?.propertyId ?? undefined
  const code = hasRecommendations(metricCode) ? metricCode! : ''
  const allowed = code !== '' && !!user?.permissions?.includes(recommendationPermission(code))
  const q = useQuery({
    queryKey: queryKeys.recommendation(owner, code, propertyId ?? ''),
    queryFn: ({ signal }) => getRecommendations({ metricCode: code, propertyId }, signal),
    enabled: allowed && open,
    staleTime: 60_000,
  })
  if (!allowed) return null
  const r = q.data?.data
  return (
    <section className="chart__recommend" aria-label="Suggested next steps">
      {!open && <Button icon={Lightbulb} variant="tertiary" className="btn--small" onClick={() => setOpen(true)}>Suggest next steps</Button>}
      {open && q.isPending && <p className="muted" role="status">Working out the next steps.</p>}
      {open && q.isError && <p className="field__error" role="alert">The next steps could not be worked out. Try again later.</p>}
      {r && (
        <>
          <h4 className="chart__findings-title">Suggested next steps</h4>
          <p>{r.observation}</p>
          {emptyNote(r) && <p className="muted">{emptyNote(r)}</p>}
          {r.evidence.length > 0 && (
            <details className="fold">
              <summary><h5>Evidence ({r.evidence.length})</h5></summary>
              <ul className="plain-list">
                {orderedEvidence(r.evidence).map((e) => (
                  <li key={`${e.label}|${e.text}`}>
                    <span className="chip" title={labelHelp(e.label)}>{labelWord(e.label)}</span> {e.route ? <Link to={e.route}>{e.text}</Link> : e.text}
                  </li>
                ))}
              </ul>
            </details>
          )}
          {r.steps.length > 0 && <p className="muted">{wordingNote(r)}</p>}
          {r.steps.length > 0 && (
            <ol className="plain-list">
              {r.steps.map((s) => (
                <li key={s.playbookCode}>
                  <strong>{s.title}</strong>
                  <p>{s.stepText}</p>
                  {playbookWords(s) && <details className="fold"><summary><h5>Playbook wording</h5></summary><p>{playbookWords(s)}</p></details>}
                  <p className="muted">Owner: {roleWords(s.ownerRoleCode)}. {s.dueReason}</p>
                  <Link className="chip" to="/work" state={draftOf(s)}><ListChecks aria-hidden="true" focusable="false" className="btn__icon" /> Draft an Action</Link>
                </li>
              ))}
            </ol>
          )}
          <ul className="plain-list">
            {r.hypotheses.map((h) => <li key={`${h.label}|${h.text}`}><span className="chip" title={labelHelp(h.label)}>{labelWord(h.label)}</span> {h.text}</li>)}
          </ul>
          <p className="muted">{r.limitations.join(' ')}</p>
        </>
      )}
    </section>
  )
}
