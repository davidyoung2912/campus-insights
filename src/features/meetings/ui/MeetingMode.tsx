import { useState } from 'react'
import { useMutation } from '@tanstack/react-query'
import { Link } from 'react-router'
import { createAction } from '../../../shared/api/endpoints'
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
  const { filters } = useWorkspace()
  const [done, setDone] = useState<number[]>([])
  const [title, setTitle] = useState('')
  const [propertyId, setPropertyId] = useState('')
  const [captured, setCaptured] = useState<string[]>([])
  const save = useMutation({
    mutationFn: async (asAction: boolean) => {
      const text = title.trim()
      const action = asAction ? await createAction({ title: text.slice(0, 180), priorityCode: 'MEDIUM', propertyId }, newId()) : null
      await recordDecision({ title: text.slice(0, 160), meetingPackId: pack.packId, propertyId: propertyId || undefined, actionId: action?.data.actionId })
      return `${asAction ? 'Action' : 'Decision'}: ${text}`
    },
    onSuccess: (line) => { setCaptured((c) => [...c, line]); setTitle('') },
  })
  return (
    <div className="meeting-mode">
      <h3>Agenda</h3>
      <ol>
        {pack.items.map((i) => (
          <li key={i.position}>
            <label>
              <input type="checkbox" checked={done.includes(i.position)} onChange={() => setDone((d) => (d.includes(i.position) ? d.filter((x) => x !== i.position) : [...d, i.position]))} /> {i.title}
            </label>
            {i.viewRoute && <> <Link to={i.viewRoute}>Open the view</Link></>}
          </li>
        ))}
      </ol>
      <h3>Capture</h3>
      <Field label="What was decided, or what needs doing" maxLength={160} value={title} onChange={(e) => setTitle(e.target.value)} />
      <SelectField label="Property" value={propertyId} emptyLabel="None" options={(filters?.properties ?? []).map((p) => ({ value: p.propertyId, label: p.propertyName }))} onChange={setPropertyId} />
      <div className="work-actions">
        <Button icon={Check} disabled={!title.trim() || save.isPending} onClick={() => save.mutate(false)}>Record decision</Button>
        <Button icon={ListPlus} variant="secondary" disabled={!title.trim() || !propertyId || save.isPending} onClick={() => save.mutate(true)}>Create action</Button>
        <FileDownload icon={Download} label="Today's minutes" fileName="minutes.txt" fetchFile={() => downloadMinutes(pack.packId)} />
      </div>
      <p className="muted">An action needs a property.</p>
      {save.isError && <Banner kind="danger" title="Not saved"><p>{saveProblem(save.error)}</p></Banner>}
      {captured.length > 0 && <ul aria-live="polite">{captured.map((c, i) => <li key={`${c}${i}`}>{c}</li>)}</ul>}
    </div>
  )
}
