import { useState } from 'react'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { BookOpen, Save } from '../../../shared/ui/icons'
import { drafts, MAX_CAPTION, MAX_NAME, storyProblem, storySteps, visibilityChoices, type Draft } from '../logic/saved'
import { outline, type Trail } from '../logic/trail'
import { useSaved } from './useSaved'

/** Chosen trail steps, each with a caption, kept as a story to present. */
export function StoryDialog({ trail, saved, onClose }: { trail: Trail; saved: (id: string) => void; onClose: () => void }) {
  const { canPublish, save } = useSaved()
  const steps = outline(trail).map((o) => o.step)
  const [picked, setPicked] = useState<Draft[]>(() => drafts(steps))
  const [name, setName] = useState('')
  const [visibility, setVisibility] = useState('PERSONAL')
  const set = (id: number, patch: Partial<Draft>) => setPicked((was) => was.map((d) => (d.id === id ? { ...d, ...patch } : d)))
  const problem = storyProblem(picked)
  return (
    <Dialog title="Make a story" subtext="Choose steps from the trail and say what each shows." icon={BookOpen} onClose={onClose}>
      <form className="form-flow" onSubmit={(e) => {
        e.preventDefault()
        if (problem || !name.trim()) return
        save.mutate({ name: name.trim(), kind: 'STORY', visibility: visibility as 'PERSONAL', steps: storySteps(steps, picked) },
          { onSuccess: (r) => { saved(r.data.analysisId); onClose() } })
      }}>
        <Field label="Name" value={name} maxLength={MAX_NAME} required onChange={(e) => setName(e.target.value)} />
        <SelectField label="Who can open it" value={visibility} options={visibilityChoices(canPublish)} onChange={setVisibility} />
        <fieldset className="ds-checks">
          <legend>Steps</legend>
          {steps.map((s, i) => {
            const d = picked[i]!
            return (
              <div key={s.id}>
                <label><input type="checkbox" checked={d.chosen} onChange={() => set(s.id, { chosen: !d.chosen })} /> {s.label}</label>
                {d.chosen && <Field label={`Caption for: ${s.label}`} value={d.caption} maxLength={MAX_CAPTION} onChange={(e) => set(s.id, { caption: e.target.value })} />}
              </div>
            )
          })}
        </fieldset>
        {problem && <p className="muted" role="status">{problem}</p>}
        {save.isError && <Banner kind="danger" title="The story was not saved"><p>{saveProblem(save.error)}</p></Banner>}
        <div className="work-actions"><Button icon={Save} type="submit" disabled={!!problem || !name.trim() || save.isPending}>Save the story</Button></div>
      </form>
    </Dialog>
  )
}
