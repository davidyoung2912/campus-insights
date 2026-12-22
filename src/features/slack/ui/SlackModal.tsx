import { type FormEvent, useState } from 'react'
import type { ModalView } from '../../../shared/slack/card'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { MessageSquare, Send, X } from '../../../shared/ui/icons'

/** A Slack modal, drawn from its stored view in our own design (SIM-04). Errors come back against the block that is wrong. */
export function SlackModal({ view, errors, busy, onSubmit, onClose }: {
  view: ModalView
  errors: Record<string, string>
  busy: boolean
  onSubmit: (values: Record<string, string>) => void
  onClose: () => void
}) {
  const [values, setValues] = useState<Record<string, string>>(() => Object.fromEntries(view.fields.map((f) => [f.id, f.initial || (f.kind === 'select' ? f.options[0]?.value ?? '' : '')])))
  const set = (id: string) => (value: string) => setValues((v) => ({ ...v, [id]: value }))
  const submit = (e: FormEvent) => {
    e.preventDefault()
    onSubmit(values)
  }
  return (
    <Dialog title={view.title} subtext="Simulated Slack" icon={MessageSquare} onClose={onClose}>
      <form onSubmit={submit} noValidate>
        {view.notes.map((n) => (
          <p key={n.value}>{n.value} {n.links?.map((l) => <a key={l.to} href={l.to}>{l.label}</a>)}</p>
        ))}
        {view.fields.map((f) => (
          <div key={f.id}>
            {f.kind === 'select' && <SelectField label={f.label} value={values[f.id] ?? ''} options={f.options} onChange={set(f.id)} />}
            {f.kind === 'date' && <Field label={f.label} type="date" value={values[f.id] ?? ''} onChange={(e) => set(f.id)(e.target.value)} />}
            {f.kind === 'text' && !f.multiline && <Field label={f.label} value={values[f.id] ?? ''} maxLength={f.maxLength} onChange={(e) => set(f.id)(e.target.value)} />}
            {f.kind === 'text' && f.multiline && (
              <label className="field" htmlFor={`slack-${f.id}`}>
                <span>{f.label}</span>
                <textarea id={`slack-${f.id}`} className="field__input" rows={4} maxLength={f.maxLength} value={values[f.id] ?? ''} onChange={(e) => set(f.id)(e.target.value)} />
              </label>
            )}
            {errors[f.id] && <p role="alert">{errors[f.id]}</p>}
          </div>
        ))}
        <div className="dialog__actions">
          <Button icon={X} variant="secondary" type="button" onClick={onClose}>{view.close}</Button>
          {view.submit && <Button icon={Send} type="submit" disabled={busy}>{view.submit}</Button>}
        </div>
      </form>
    </Dialog>
  )
}
