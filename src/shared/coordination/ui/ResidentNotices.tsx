import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { decideResidentNotice, listResidentNotices, withdrawResidentNotice, writeResidentNotice, type NoticeBase } from '../../api/incidentEndpoints'
import type { ResidentNoticeList } from '../../api/types'
import { Banner } from '../../ui/Banner'
import { Button } from '../../ui/Button'
import { Dialog } from '../../ui/Dialog'
import { Field, SelectField } from '../../ui/Field'
import { Check, Megaphone, Plus, Send, Trash2, X } from '../../ui/icons'
import { PageLoading } from '../../ui/Skeleton'
import { coordinationProblem } from '../logic/coordination'
import { LEASE_PHASES, NOTICE_AUDIENCES, noticeState, RECORDED_NOT_SENT } from '../logic/incidents'
import { Picture } from '../../visual/ui/Picture'
import { useAskAboutMark } from '../../winston/useAskAboutMark'
import { noticeLanes } from '../logic/pictures'

function NewNoticeDialog({ base, options: o, onClose, onSaved }: { base: NoticeBase; options: ResidentNoticeList; onClose: () => void; onSaved: () => void }) {
  const [propertyId, setProperty] = useState(o.properties[0]?.id ?? '')
  const [template, setTemplate] = useState(o.templates[0]?.code ?? '')
  const [audienceKind, setKind] = useState('PROPERTY')
  const [audienceCode, setCode] = useState('')
  const [parts, setParts] = useState<Record<string, string>>({})
  const [familyCopy, setFamily] = useState(false)
  const [incidentId, setIncident] = useState('')
  const chosen = o.templates.find((t) => t.code === template)
  const whole = audienceKind === 'PROPERTY'
  const save = useMutation({
    mutationFn: () => writeResidentNotice(base, {
      propertyId, template, audienceKind, audienceCode: whole ? undefined : audienceCode.trim(), parts, familyCopy: whole && familyCopy, incidentId: incidentId || undefined,
    }),
    onSuccess: onSaved,
  })
  const ready = chosen?.parts.every((p) => parts[p.code]?.trim()) && (whole || audienceCode.trim())
  const submit = (e: FormEvent) => {
    e.preventDefault()
    save.mutate()
  }
  return (
    <Dialog title="New resident notice" subtext="A second person approves it before residents see it" icon={Megaphone} onClose={onClose}>
      <form onSubmit={submit} noValidate>
        <SelectField label="Property" value={propertyId} options={o.properties.map((p) => ({ value: p.id, label: p.name }))} onChange={setProperty} />
        <SelectField label="Kind of notice" value={template} options={o.templates.map((t) => ({ value: t.code, label: t.label }))} onChange={(v) => { setTemplate(v); setParts({}) }} />
        <SelectField label="For" value={audienceKind} options={[...NOTICE_AUDIENCES]} onChange={(v) => { setKind(v); setCode(v === 'PHASE' ? 'DAILY' : '') }} />
        {audienceKind === 'PHASE' && <SelectField label="Lease phase" value={audienceCode} options={[...LEASE_PHASES]} onChange={setCode} />}
        {(audienceKind === 'UNIT' || audienceKind === 'BUILDING') && <Field label={audienceKind === 'UNIT' ? 'Unit code' : 'Building code'} value={audienceCode} maxLength={40} onChange={(e) => setCode(e.target.value)} />}
        {chosen && <p className="muted">Starts with: {chosen.opening}</p>}
        {chosen?.parts.map((p) => <Field label={p.label} key={p.code} value={parts[p.code] ?? ''} maxLength={120} onChange={(e) => setParts({ ...parts, [p.code]: e.target.value })} required />)}
        {o.incidents.length > 0 && <SelectField label="About an incident" value={incidentId} emptyLabel="No" options={o.incidents.map((i) => ({ value: i.id, label: i.name }))} onChange={setIncident} />}
        {whole && <label className="check-row"><input type="checkbox" checked={familyCopy} onChange={(e) => setFamily(e.target.checked)} /> Also show families the property notice</label>}
        <p className="muted">{RECORDED_NOT_SENT} Name units, not people.</p>
        {save.isError && <Banner kind="danger" title="The notice was not saved"><p>{coordinationProblem(save.error)}</p></Banner>}
        <div className="dialog__actions">
          <Button icon={X} variant="secondary" onClick={onClose}>Cancel</Button>
          <Button icon={Send} type="submit" disabled={save.isPending || !ready}>Send for approval</Button>
        </div>
      </form>
    </Dialog>
  )
}

/** Resident notices written from required parts, approved by someone other than the writer (RES-01..04). */
export function ResidentNotices({ base }: { base: NoticeBase }) {
  const client = useQueryClient()
  const [writing, setWriting] = useState(false)
  const onAsk = useAskAboutMark('Resident notices')
  const key = ['resident-notices', base] as const
  const query = useQuery({ queryKey: key, queryFn: ({ signal }) => listResidentNotices(base, signal) })
  const act = useMutation({
    mutationFn: (run: () => ReturnType<typeof listResidentNotices>) => run(),
    onSuccess: (r) => client.setQueryData(key, r),
  })
  const list = query.data?.data
  return (
    <>
      {list && list.properties.length > 0 && <div className="button-row"><Button icon={Plus} onClick={() => setWriting(true)}>New notice</Button></div>}
      {query.isPending && <PageLoading label="Loading notices" />}
      {query.isError && <Banner kind="warning" title="Notices could not be loaded"><p>{coordinationProblem(query.error)}</p></Banner>}
      {act.isError && <Banner kind="danger" title="That did not go through"><p>{coordinationProblem(act.error)}</p></Banner>}
      {list?.items.length === 0 && <p className="muted">No notices yet.</p>}
      {list && <Picture id="resident-notices" data={noticeLanes(list.items)} onAsk={base === '/resident-notices' ? onAsk : undefined} />}
      <section className="item-list" aria-label="Resident notices">
        <ul>
          {list?.items.map((n) => (
            <li className="item" key={n.id} id={`notice-${n.id}`}>
              <p className="item__title">{n.title}</p>
              <p>{n.body}</p>
              <p className="item__meta">
                <span className={`badge badge--${n.state === 'PENDING' ? 'watch' : 'info'}`}>{noticeState(n.state)}</span>
                <span>{n.propertyName}{n.audienceCode ? `, ${n.audienceCode}` : ''}</span>
                <span>{n.by}</span>
                {n.sentCount != null && <span>{n.sentCount} residents</span>}
                {n.familyCopy && <span>Families too</span>}
                {n.incidentReference && <span>{n.incidentReference}</span>}
              </p>
              {(n.canDecide || n.canWithdraw) && (
                <div className="work-actions">
                  {n.canDecide && <Button icon={Check} disabled={act.isPending} onClick={() => act.mutate(() => decideResidentNotice(base, n.id, true))}>Approve and publish</Button>}
                  {n.canDecide && <Button icon={X} variant="secondary" disabled={act.isPending} onClick={() => act.mutate(() => decideResidentNotice(base, n.id, false))}>Return</Button>}
                  {n.canWithdraw && <Button icon={Trash2} variant="secondary" disabled={act.isPending} onClick={() => act.mutate(() => withdrawResidentNotice(base, n.id))}>Withdraw</Button>}
                </div>
              )}
            </li>
          ))}
        </ul>
      </section>
      {writing && list && <NewNoticeDialog base={base} options={list} onClose={() => setWriting(false)} onSaved={() => { setWriting(false); void client.invalidateQueries({ queryKey: key }) }} />}
    </>
  )
}
