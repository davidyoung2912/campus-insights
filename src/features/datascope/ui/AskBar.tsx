import { useState, type FormEvent } from 'react'
import { useMutation } from '@tanstack/react-query'
import { draftDataScope } from '../../../shared/api/dataScopeEndpoints'
import type { DataScopeAnalysisSpec } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field } from '../../../shared/ui/Field'
import { ArrowRight, MessageCircleQuestion } from '../../../shared/ui/icons'

/** A question in words. The server reads it into a spec; what it understood is shown, and Back undoes it like any step. */
export function AskBar({ current, apply }: { current: DataScopeAnalysisSpec; apply: (spec: DataScopeAnalysisSpec) => void }) {
  const [question, setQuestion] = useState('')
  const ask = useMutation({
    mutationFn: (text: string) => draftDataScope({ question: text, current }),
    onSuccess: (r) => { if (r.data.spec) apply(r.data.spec) },
  })
  const answer = ask.data?.data
  const submit = (e: FormEvent) => {
    e.preventDefault()
    if (question.trim() && !ask.isPending) ask.mutate(question.trim())
  }
  return (
    <Card labelledBy="ds-ask">
      <h2 id="ds-ask">Ask in words</h2>
      <form onSubmit={submit} className="ds-ask">
        <Field label="Your question" value={question} onChange={(e) => setQuestion(e.target.value)} maxLength={500} placeholder="Work orders by vendor since June" autoComplete="off" />
        <Button type="submit" icon={MessageCircleQuestion} disabled={ask.isPending || !question.trim()}>Ask</Button>
      </form>
      {ask.isError && <Banner kind="danger" title="The question could not be read"><p>{saveProblem(ask.error)}</p></Banner>}
      <div role="status">
        {answer?.notice && <p className="muted">{answer.notice}</p>}
        {answer?.message && <p>{answer.message}</p>}
        {answer && answer.understood.length > 0 && (
          <>
            <p className="muted">Read as:</p>
            <ul className="ds-chips">{answer.understood.map((c, i) => <li key={`${c.kind}-${i}`} className="badge">{c.label}</li>)}</ul>
          </>
        )}
        {answer && answer.notUnderstood.length > 0 && <p className="muted">Not used: {answer.notUnderstood.join(', ')}.</p>}
      </div>
      {answer && answer.choices.length > 0 && (
        <div className="work-actions">
          <span className="muted">Or did you mean:</span>
          {answer.choices.map((c) => <Button key={c.label} icon={ArrowRight} variant="secondary" onClick={() => apply(c.spec)}>{c.label}</Button>)}
        </div>
      )}
    </Card>
  )
}
