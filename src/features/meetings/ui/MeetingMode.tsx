import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link } from 'react-router'
import { createAction, listActionAssignees, setMeetingCovered } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { downloadMinutes, recordDecision } from '../../../shared/api/teamworkEndpoints'
import type { MeetingPackData } from '../../../shared/api/types'
import { newId } from '../../../shared/data/newId'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Field, SelectField } from '../../../shared/ui/Field'
import { FileDownload } from '../../../shared/ui/FileDownload'
import { Check, Download, ListPlus, Presentation } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { Picture } from '../../../shared/visual/ui/Picture'
import { agendaRing } from '../logic/pictures'

/** Run a meeting from its pack: walk the agenda, capture decisions and actions as you go, then take the minutes. */
export function MeetingMode({ pack }: { pack: MeetingPackData }) {
  const [open, setOpen] = useState(false)
  return (
    <>
      <Button icon={Presentation} variant="secondary" aria-expanded={open} onClick={() => setOpen(!open)}>{open ? 'Leave meeting mode' : `Run ${pack.title}`}</Button>
      {open && <Running pack={pack} />}
    </>
  )
}

function Running({ pack }: { pack: MeetingPackData }) {
  const { filters, owner } = useWorkspace()
  const qc = useQueryClient()
  // What has been covered today is saved with the pack, so leaving meeting mode or changing device keeps it.
  const [done, setDone] = useState<number[]>(() => pack.items.filter((i) => i.covered).map((i) => i.position))
  const cover = useMutation({ mutationFn: (positions: number[]) => setMeetingCovered(pack.packId, positions), onSuccess: () => qc.invalidateQueries({ queryKey: queryKeys.analytics(owner, 'meeting-packs', {}) }) })
  const toggle = (position: number) => {
    const next = done.includes(position) ? done.filter((x) => x !== position) : [...done, position]
    setDone(next)
    cover.mutate(next)
  }
  const [assignee, setAssignee] = useState('')
  const [due, setDue] = useState('')
  const [title, setTitle] = useState('')
  const [propertyId, setPropertyId] = useState('')
  const [captured, setCaptured] = useState<string[]>([])
  const people = useQuery({ queryKey: queryKeys.work(owner, 'assignees', { propertyId }), queryFn: ({ signal }) => listActionAssignees(propertyId, signal), enabled: propertyId !== '' })
  const save = useMutation({
    mutationFn: async (asAction: boolean) => {
      const text = title.trim()
      const action = asAction ? await createAction({ title: text.slice(0, 180), priorityCode: 'MEDIUM', propertyId, assignedToUserId: assignee, dueDate: due }, newId()) : null
      await recordDecision({ title: text.slice(0, 160), meetingPackId: pack.packId, propertyId: propertyId || undefined, actionId: action?.data.actionId })
      return `${asAction ? 'Action' : 'Decision'}: ${text}`
    },
    onSuccess: (line) => { setCaptured((c) => [...c, line]); setTitle(''); setAssignee(''); setDue('') },
  })
  return (
    <div className="meeting-mode">
      <h3>Agenda</h3>
      <Picture id="meeting-agenda" data={agendaRing(pack.items, done)} />
      <ol>
        {pack.items.map((i) => (
          <li key={i.position}>
            <label>
              <input type="checkbox" checked={done.includes(i.position)} onChange={() => toggle(i.position)} /> {i.title}
            </label>
            {i.viewRoute && <> <Link to={i.viewRoute}>Open the view</Link></>}
          </li>
        ))}
      </ol>
      {cover.isError && <Banner kind="danger" title="The tick was not saved"><p>{saveProblem(cover.error)}</p></Banner>}
      <h3>Capture</h3>
      <Field label="What was decided, or what needs doing" maxLength={160} value={title} onChange={(e) => setTitle(e.target.value)} />
      <SelectField label="Property" value={propertyId} emptyLabel="None" options={(filters?.properties ?? []).map((p) => ({ value: p.propertyId, label: p.propertyName }))} onChange={(v) => { setPropertyId(v); setAssignee('') }} />
      <SelectField label="Owner of the action" value={assignee} emptyLabel="Choose…" disabled={!propertyId} options={(people.data?.data ?? []).map((p) => ({ value: p.userId, label: p.displayName }))} onChange={setAssignee} />
      <Field label="Due date of the action" type="date" value={due} onChange={(e) => setDue(e.target.value)} />
      <div className="work-actions">
        <Button icon={Check} disabled={!title.trim() || save.isPending} onClick={() => save.mutate(false)}>Record decision</Button>
        <Button icon={ListPlus} variant="secondary" disabled={!title.trim() || !propertyId || !assignee || !due || save.isPending} onClick={() => save.mutate(true)}>Create action</Button>
        <FileDownload icon={Download} label="Today's minutes" fileName="minutes.txt" fetchFile={() => downloadMinutes(pack.packId)} />
      </div>
      <p className="muted">An action needs a property, an owner and a due date.</p>
      {save.isError && <Banner kind="danger" title="Not saved"><p>{saveProblem(save.error)}</p></Banner>}
      {captured.length > 0 && <ul aria-live="polite">{captured.map((c, i) => <li key={`${c}${i}`}>{c}</li>)}</ul>}
    </div>
  )
}
