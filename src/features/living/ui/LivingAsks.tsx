import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { createLivingAsk, getLivingAsks } from '../../../shared/api/askEndpoints'
import { isApiError } from '../../../shared/api/errors'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Send } from '../../../shared/ui/icons'
import { useLiving } from '../hooks/livingContext'

/** Ask the office: one short form, and what has been asked with where it stands. The server says what can be asked. */
export function LivingAsks() {
  const { owner } = useLiving()
  const queryClient = useQueryClient()
  const key = ['living-asks', owner]
  const q = useQuery({ queryKey: key, queryFn: ({ signal }) => getLivingAsks(signal), select: (a) => a.data })
  const [kind, setKind] = useState('')
  const [choice, setChoice] = useState('')
  const [note, setNote] = useState('')
  const send = useMutation({
    mutationFn: () => createLivingAsk({ kind, choice: choice || null, note: note.trim() || null }),
    onSuccess: (answer) => {
      queryClient.setQueryData(key, answer)
      setKind('')
      setChoice('')
      setNote('')
    },
  })
  if (!q.data) return null
  const chosen = q.data.kinds.find((k) => k.code === kind)
  const problem = send.isError ? (isApiError(send.error) && send.error.code !== 'invalid' ? send.error.message : 'That did not work and nothing was sent. Check the form and try again.') : ''
  return (
    <Card labelledBy="lv-ask-h">
      <h2 id="lv-ask-h">Ask the office</h2>
      <div className="form-flow">
        <SelectField label="What do you need?" value={kind} emptyLabel="Pick one" options={q.data.kinds.map((k) => ({ value: k.code, label: k.label }))}
          onChange={(v) => { setKind(v); setChoice(''); send.reset() }} />
        {chosen && chosen.choices.length > 0 && (
          <SelectField label="Which?" value={choice} emptyLabel="Pick one" options={chosen.choices.map((c) => ({ value: c.code, label: c.label }))} onChange={setChoice} />
        )}
        {chosen && <Field label="Anything to add (optional)" hint={chosen.code === 'ACCOMMODATION_ASK' ? 'Do not include medical details. A person will contact you.' : undefined} maxLength={300} value={note} onChange={(e) => setNote(e.target.value)} />}
        <Button icon={Send} disabled={!chosen || (chosen.choices.length > 0 && !choice) || send.isPending} onClick={() => send.mutate()}>Send</Button>
        {problem && <p role="alert" className="field__error">{problem}</p>}
      </div>
      {q.data.asks.length > 0 && (
        <ul>
          {q.data.asks.map((a, i) => (
            <li key={i}><strong>{a.label}</strong>{a.choice ? `, ${a.choice}` : ''}: {a.status}</li>
          ))}
        </ul>
      )}
    </Card>
  )
}
