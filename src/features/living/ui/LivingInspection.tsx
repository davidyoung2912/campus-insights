import { useId, useState } from 'react'
import { titleCase } from '../../../shared/ui/titleCase'
import { isApiError } from '../../../shared/api/errors'
import type { InspectionAreaData, InspectionData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Check, CircleAlert, CircleCheck, Circle, Images, Save, Send } from '../../../shared/ui/icons'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { defectNoteProblem, DEFECT_NOTE_MAX } from '../domain/moveIn'
import { useInspection, useSaveInspectionArea, useSubmitInspection } from '../hooks/useMoveIn'
import { LivePage, type LiveProps } from './LivePage'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { areaRowId, inspectionPicture, inspectionPoints } from '../domain/residentPictures'

function Choice({ on, label, onPick }: { on: boolean; label: string; onPick: () => void }) {
  const Icon = on ? CircleCheck : Circle
  return <button type="button" role="radio" aria-checked={on} className="chip" onClick={onPick}><Icon aria-hidden="true" focusable="false" className="btn__icon" />{titleCase(label)}</button>
}

/** One area: fine, or a defect with a note and a sample photo. The draft is local until Save; the server keeps the answer and checks it again. */
function Area({ area, photos, locked, busy, onSave }: { area: InspectionAreaData; photos: InspectionData['photos']; locked: boolean; busy: boolean; onSave: (body: { condition: string; note?: string; photoCode?: string }) => void }) {
  const id = useId()
  const [condition, setCondition] = useState<string | null>(area.condition ?? null)
  const [note, setNote] = useState(area.note ?? '')
  const [photo, setPhoto] = useState<string | null>(area.photoCode ?? null)
  const [touched, setTouched] = useState(false)
  const problem = condition === 'DEFECT' ? defectNoteProblem(note) : null
  const changed = condition !== (area.condition ?? null) || (condition === 'DEFECT' && (note.trim() !== (area.note ?? '') || photo !== (area.photoCode ?? null)))
  if (locked) {
    return (
      <li className="living-area" id={areaRowId(area.code)}>
        <strong>{area.label}</strong> <span className={`badge badge--${area.condition === 'DEFECT' ? 'watch' : 'good'}`}>{area.condition === 'DEFECT' ? 'Needs attention' : 'Fine'}</span>
        {area.condition === 'DEFECT' && <p className="muted">{area.note}{area.photoCode ? ` (sample photo: ${photos.find((p) => p.code === area.photoCode)?.label ?? area.photoCode})` : ''}</p>}
      </li>
    )
  }
  return (
    <li className="living-area" id={areaRowId(area.code)}>
      <div id={`${id}-label`}><strong>{area.label}</strong> {area.condition && <span className={`badge badge--${area.condition === 'DEFECT' ? 'watch' : 'good'}`}>{area.condition === 'DEFECT' ? 'Needs attention' : 'Fine'}</span>}</div>
      <div role="radiogroup" aria-labelledby={`${id}-label`} className="subnav">
        <Choice on={condition === 'OK'} label="Fine" onPick={() => setCondition('OK')} />
        <Choice on={condition === 'DEFECT'} label="Needs attention" onPick={() => setCondition('DEFECT')} />
      </div>
      {condition === 'DEFECT' && (
        <div className="field">
          <div className="field__top"><label htmlFor={`${id}-note`}>What is wrong?</label></div>
          <textarea id={`${id}-note`} className="field__input" rows={2} maxLength={DEFECT_NOTE_MAX} value={note} aria-invalid={touched && problem ? true : undefined} aria-describedby={`${id}-err`}
            onChange={(e) => setNote(e.target.value)} onBlur={() => setTouched(true)} />
          <p id={`${id}-err`} className="field__error" role={touched && problem ? 'alert' : undefined}>{touched && problem ? problem : ''}</p>
          <div role="radiogroup" aria-label="Sample photo" className="subnav">
            {photos.map((p) => <Choice key={p.code} on={photo === p.code} label={p.label} onPick={() => setPhoto(photo === p.code ? null : p.code)} />)}
          </div>
        </div>
      )}
      {condition && changed && (
        <div className="row">
          <Button icon={Save} variant="secondary" disabled={busy} onClick={() => { setTouched(true); if (!problem) onSave(condition === 'OK' ? { condition } : { condition, note: note.trim(), photoCode: photo ?? undefined }) }}>Save {area.label.toLowerCase()}</Button>
        </div>
      )}
    </li>
  )
}

/** The photo inspection: eight areas, each fine or a defect, then one Submit. Photos are a picker of bundled samples; nothing is uploaded (decision D4). */
export default function LivingInspection({ tab, page }: LiveProps) {
  const q = useInspection()
  const save = useSaveInspectionArea()
  const submit = useSubmitInspection()
  const ask = useHelpAboutPictures()
  const subtext = 'Record how your home looks on day one'
  if (q.status === 'pending') return <LivePage tab={tab} page={page} subtext={subtext}><PageLoading label="Loading your inspection" /></LivePage>
  if (q.status === 'error' || !q.data) return <LivePage tab={tab} page={page} subtext={subtext}><Banner kind="warning" title="Your inspection could not load"><p>Nothing was changed. Try again in a moment.</p></Banner></LivePage>
  const d = q.data
  const rooms = inspectionPicture(d)
  const failure = save.error ?? submit.error
  const problem = failure ? (isApiError(failure) ? failure.message : 'That did not go through. Nothing was changed.') : ''
  return (
    <LivePage tab={tab} page={page} subtext={subtext}>
      {d.submitted
        ? <Banner kind="success" title="Inspection submitted"><p>Your answers are with the building. {d.defects > 0 ? `${d.defects} item${d.defects === 1 ? '' : 's'} ${d.defects === 1 ? 'was' : 'were'} noted.` : 'Everything was fine.'}</p></Banner>
        : <Banner kind="info" title="Sample photos"><p>{d.note}</p></Banner>}
      {problem && <div role="alert"><Banner kind="warning" title="Not saved"><p>{problem}</p></Banner></div>}
      <Picture id="living-inspection" data={rooms} points={inspectionPoints(rooms)} onAsk={ask} />
      <Card labelledBy="lv-insp-h">
        <h2 id="lv-insp-h">Your home, room by room</h2>
        <p role="status">{d.answered} of {d.total} areas answered{d.defects > 0 ? `, ${d.defects} needing attention` : ''}.</p>
        <ul className="living-areas">
          {d.areas.map((a) => <Area key={`${a.code}-${a.condition}-${a.note}-${a.photoCode}`} area={a} photos={d.photos} locked={d.submitted} busy={save.isPending} onSave={(body) => save.mutate({ areaCode: a.code, body })} />)}
        </ul>
        {!d.submitted && (
          <div className="row">
            <Button icon={Send} disabled={!d.canSubmit || submit.isPending} onClick={() => submit.mutate()}>Submit my inspection</Button>
            {!d.canSubmit && <span className="muted"><CircleAlert aria-hidden="true" focusable="false" className="btn__icon" /> Answer every area to turn on Submit.</span>}
          </div>
        )}
        {d.submitted && <p className="muted"><Check aria-hidden="true" focusable="false" className="btn__icon" /> <Images aria-hidden="true" focusable="false" className="btn__icon" /> Submitted answers cannot be changed here. Tell the front desk if something is missing.</p>}
      </Card>
    </LivePage>
  )
}
