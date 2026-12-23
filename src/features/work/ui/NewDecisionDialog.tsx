import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router'
import { askForDecision } from '../../../shared/api/decisionEndpoints'
import type { DecisionPerson } from '../../../shared/api/types'
import { coordinationProblem } from '../../../shared/coordination/logic/coordination'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Gavel, ListPlus, Send, Trash2, X } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { optionLines } from '../logic/decisions'
import { DECISION_KINDS, emptyFigure, FIGURE_UNITS, figureRequests, type FigureRow } from '../logic/decisionFigures'

/** Ask one person for a choice: the question, the options, what you recommend, who is consulted or votes, and by when. */
export function NewDecisionDialog({ people, caseId, onClose }: { people: DecisionPerson[]; caseId: string | null; onClose: () => void }) {
  const navigate = useNavigate()
  const client = useQueryClient()
  const { filters } = useWorkspace()
  const [title, setTitle] = useState('')
  const [question, setQuestion] = useState('')
  const [text, setText] = useState('')
  const [recommended, setRecommended] = useState('')
  const [recommendation, setRecommendation] = useState('')
  const [decider, setDecider] = useState('')
  const [committee, setCommittee] = useState(false)
  const [others, setOthers] = useState<string[]>([])
  const [neededBy, setNeededBy] = useState('')
  const [review, setReview] = useState('')
  const [propertyId, setPropertyId] = useState('')
  const [kind, setKind] = useState('')
  const [figures, setFigures] = useState<FigureRow[]>([])
  const options = optionLines(text)
  const set = (index: number, change: Partial<FigureRow>) => setFigures((now) => now.map((f, i) => (i === index ? { ...f, ...change } : f)))
  const ask = useMutation({
    mutationFn: () => askForDecision({
      title, question, options, recommendedOption: Number(recommended), recommendation: recommendation || undefined, deciderId: decider, isCommittee: committee,
      consultedIds: committee ? undefined : others, voterIds: committee ? others : undefined, neededBy, reviewDate: review || undefined, propertyId: propertyId || undefined, caseId: caseId ?? undefined,
      kind: kind || undefined, figures: kind ? figureRequests(figures, options.length) : undefined,
    }),
    onSuccess: (r) => {
      void client.invalidateQueries({ queryKey: ['decision-requests'] })
      void navigate(`/work/decision-requests/${r.data.summary.id}`, { replace: true })
    },
  })
  const submit = (e: FormEvent) => {
    e.preventDefault()
    ask.mutate()
  }
  return (
    <Dialog title="Ask for a decision" subtext={committee ? 'A committee votes and the chair records it' : 'One person decides; others may be consulted'} icon={Gavel} onClose={onClose}>
      <form className="form-flow" onSubmit={submit} noValidate>
        <Field label="Title" maxLength={160} value={title} onChange={(e) => setTitle(e.target.value)} />
        <label className="field__label" htmlFor="decision-question">Question</label>
        <textarea id="decision-question" className="field__input" rows={2} maxLength={500} value={question} onChange={(e) => setQuestion(e.target.value)} />
        <label className="field__label" htmlFor="decision-options">Options, one per line (2 to 5)</label>
        <textarea id="decision-options" className="field__input" rows={3} value={text} onChange={(e) => setText(e.target.value)} />
        <SelectField label="You recommend" value={recommended} emptyLabel="Choose an option" options={options.map((o, i) => ({ value: String(i + 1), label: o }))} onChange={setRecommended} />
        <Field label="Why (optional)" maxLength={500} value={recommendation} onChange={(e) => setRecommendation(e.target.value)} />
        <SelectField label="Kind (optional)" value={kind} emptyLabel="None" options={[...DECISION_KINDS]} onChange={setKind} />
        {kind && (
          <fieldset>
            <legend>Projected figures (optional)</legend>
            {figures.map((f, i) => (
              <div key={i} className="form-flow">
                <SelectField label="Option" value={f.option} options={options.map((o, n) => ({ value: String(n + 1), label: o }))} onChange={(v) => set(i, { option: v })} />
                <Field label="Figure" maxLength={60} value={f.label} onChange={(e) => set(i, { label: e.target.value })} />
                <SelectField label="In" value={f.unit} options={[...FIGURE_UNITS]} onChange={(v) => set(i, { unit: v })} />
                <Field label="Projected" type="number" value={f.projected} onChange={(e) => set(i, { projected: e.target.value })} />
                <Field label="Rests on" maxLength={200} value={f.basis} onChange={(e) => set(i, { basis: e.target.value })} />
                <Button icon={Trash2} variant="tertiary" type="button" onClick={() => setFigures((now) => now.filter((_, n) => n !== i))}>Remove</Button>
              </div>
            ))}
            <Button icon={ListPlus} variant="secondary" type="button" disabled={options.length < 2} onClick={() => setFigures((now) => [...now, emptyFigure()])}>Add a figure</Button>
          </fieldset>
        )}
        <SelectField label="Property (optional)" value={propertyId} emptyLabel="None" options={(filters?.properties ?? []).map((p) => ({ value: p.propertyId, label: p.propertyName }))} onChange={setPropertyId} />
        <label className="check-row"><input type="checkbox" checked={committee} onChange={(e) => setCommittee(e.target.checked)} /> A committee votes</label>
        <SelectField label={committee ? 'Chair' : 'Who decides'} value={decider} emptyLabel="Choose…" options={people.map((p) => ({ value: p.id, label: p.name }))} onChange={(v) => { setDecider(v); setOthers(others.filter((o) => o !== v)) }} />
        <fieldset>
          <legend>{committee ? 'Voters (at least 3)' : 'Consulted (optional)'}</legend>
          {people.filter((p) => p.id !== decider).map((p) => (
            <label key={p.id} className="check-row"><input type="checkbox" checked={others.includes(p.id)} onChange={(e) => setOthers(e.target.checked ? [...others, p.id] : others.filter((x) => x !== p.id))} /> {p.name}</label>
          ))}
        </fieldset>
        <Field label="Needed by" type="date" value={neededBy} onChange={(e) => setNeededBy(e.target.value)} />
        <Field label="Look back on (optional)" type="date" value={review} onChange={(e) => setReview(e.target.value)} />
        {ask.isError && <p role="alert" className="field__error">{coordinationProblem(ask.error)}</p>}
        <div className="button-row">
          <Button icon={Send} type="submit" disabled={!title.trim() || !question.trim() || options.length < 2 || !recommended || !decider || !neededBy || ask.isPending}>Ask</Button>
          <Button icon={X} variant="secondary" onClick={onClose}>Cancel</Button>
        </div>
      </form>
    </Dialog>
  )
}
