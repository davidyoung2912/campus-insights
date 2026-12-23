import { useId, useState } from 'react'
import { isApiError } from '../../../shared/api/errors'
import type { ReadinessItemData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ArrowRight, Check, RotateCcw, Save, type LucideIcon } from '../../../shared/ui/icons'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { ACTION_LABELS, PAGE_GROUPS, progressLine, referenceProblem, STATUS_LABELS, STATUS_TONES } from '../domain/moveIn'
import { useReadiness, useReadinessAct } from '../hooks/useMoveIn'
import { LivePage, type LiveProps } from './LivePage'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { itemStepsPicture, itemStepsPoints, readinessPoints, readinessRingPicture, readyRowId } from '../domain/residentPictures'

const ACTION_ICONS: Readonly<Record<string, LucideIcon>> = { START: ArrowRight, COMPLETE: Check, REFERENCE: Save, RESET: RotateCcw }

const SUBTEXT: Readonly<Record<string, string>> = {
  readiness: 'Everything to do before you move in',
  documents: 'Hand-offs to sign and set up',
  insurance: 'Your policy and your guarantor, by reference code',
}

/** The words on a button: a document's finish button says where it was finished. */
function actionLabel(item: ReadinessItemData, action: string): string {
  if (item.kind === 'DOCUMENT' && action === 'START') return 'Open in the portal'
  if (item.kind === 'DOCUMENT' && action === 'COMPLETE') return 'I finished in the portal'
  return ACTION_LABELS[action] ?? action
}

function ReferenceForm({ item, busy, onSave }: { item: ReadinessItemData; busy: boolean; onSave: (code: string) => void }) {
  const id = useId()
  const [text, setText] = useState('')
  const [touched, setTouched] = useState(false)
  const problem = referenceProblem(text)
  return (
    <form className="stack" noValidate onSubmit={(e) => { e.preventDefault(); setTouched(true); if (!problem) onSave(text.trim()) }}>
      <div className="field">
        <div className="field__top"><label htmlFor={id}>{item.referenceCode ? 'Replace your reference code' : 'Reference code'}</label></div>
        <p className="field__hint" id={`${id}-hint`}>Letters, digits and hyphens only. We keep the code, never the document.</p>
        <input id={id} className="field__input" type="text" autoComplete="off" maxLength={24} value={text} aria-invalid={touched && problem ? true : undefined} aria-describedby={`${id}-hint ${id}-err`}
          onChange={(e) => setText(e.target.value)} onBlur={() => setTouched(true)} />
        <p id={`${id}-err`} className="field__error" role={touched && problem ? 'alert' : undefined}>{touched && problem ? problem : ''}</p>
      </div>
      <div className="row"><Button icon={Save} type="submit" disabled={busy}>{ACTION_LABELS.REFERENCE}</Button></div>
    </form>
  )
}

function Item({ item, busy, run }: { item: ReadinessItemData; busy: boolean; run: (action: string, referenceCode?: string) => void }) {
  const tone = STATUS_TONES[item.status] ?? 'neutral'
  const buttons = item.allowed.filter((a) => a !== 'REFERENCE')
  return (
    <li className="living-check" id={readyRowId(item.code)}>
      <div className="living-check__head">
        <strong>{item.label}</strong>
        <span className={`badge badge--${tone}`}>{STATUS_LABELS[item.status] ?? item.status}</span>
        {!item.required && <span className="badge badge--neutral">Optional</span>}
      </div>
      <p className="muted">{item.why}</p>
      {item.referenceCode && <p>{item.kind === 'DOCUMENT' ? 'Receipt' : 'Your code'}: <strong>{item.referenceCode}</strong></p>}
      {buttons.length > 0 && (
        <div className="row">
          {buttons.map((a) => <Button key={a} icon={ACTION_ICONS[a] ?? Check} variant={a === 'RESET' ? 'tertiary' : 'primary'} disabled={busy} onClick={() => run(a)}>{actionLabel(item, a)}</Button>)}
        </div>
      )}
      {item.allowed.includes('REFERENCE') && <ReferenceForm key={item.referenceCode ?? 'none'} item={item} busy={busy} onSave={(code) => run('REFERENCE', code)} />}
    </li>
  )
}

/** The readiness checklist, in three groups. One component serves three pages: Readiness shows every group, Documents and Insurance one each. */
export default function LivingReadiness({ tab, page }: LiveProps) {
  const q = useReadiness()
  const act = useReadinessAct()
  const ask = useHelpAboutPictures()
  const group = PAGE_GROUPS[page.key] ?? null
  const subtext = SUBTEXT[page.key] ?? SUBTEXT.readiness
  if (q.status === 'pending') return <LivePage tab={tab} page={page} subtext={subtext}><PageLoading label="Loading your checklist" /></LivePage>
  if (q.status === 'error' || !q.data) return <LivePage tab={tab} page={page} subtext={subtext}><Banner kind="warning" title="Your checklist could not load"><p>Nothing was changed. Try again in a moment.</p></Banner></LivePage>
  const d = q.data
  const problem = act.error ? (isApiError(act.error) ? act.error.message : 'That did not go through. Nothing was changed.') : ''
  const groups = d.groups.filter((g) => group === null || g.code === group)
  return (
    <LivePage tab={tab} page={page} subtext={subtext}>
      <Card labelledBy="lv-ready-h">
        <h2 id="lv-ready-h">Your progress</h2>
        <progress className="living-progress" max={d.progress.total || 1} value={d.progress.done} aria-label="Required items done" />
        <p role="status">{progressLine(d.progress)}{d.progress.ready ? ' You are ready for move-in.' : ''}</p>
      </Card>
      {problem && <div role="alert"><Banner kind="warning" title="Not saved"><p>{problem}</p></Banner></div>}
      {(group === 'DOCUMENTS' || group === null) && <Banner kind="info" title="A stand-in portal"><p>{d.portalNote}</p></Banner>}
      {group === null
        ? groups.map((g, i) => {
          const ring = readinessRingPicture(g)
          return <Picture key={g.code} id={`living-ready-${g.code}`} data={ring} points={i === 0 ? readinessPoints(ring) : []} onAsk={ask} />
        })
        : groups.map((g) => {
          const steps = itemStepsPicture(g.label, g.items)
          return <Picture key={g.code} id={`living-steps-${g.code}`} data={steps} points={itemStepsPoints(g.items, steps)} onAsk={ask} />
        })}
      {groups.map((g) => (
        <Card key={g.code} labelledBy={`lv-g-${g.code}`}>
          <h2 id={`lv-g-${g.code}`}>{g.label}</h2>
          <ul className="living-checks">
            {g.items.map((i) => <Item key={i.code} item={i} busy={act.isPending} run={(action, referenceCode) => act.mutate({ itemCode: i.code, body: { action, referenceCode } })} />)}
          </ul>
        </Card>
      ))}
    </LivePage>
  )
}
