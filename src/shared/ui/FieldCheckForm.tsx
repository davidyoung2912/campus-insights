import { useState } from 'react'
import { checklistRing } from '../../domain/pictures'
import { Picture } from '../visual/ui/Picture'
import type { CrewConditionCheckRequest, FieldKindData } from '../api/types'
import { Button } from './Button'
import { SelectField } from './Field'
import { Check, ClipboardCheck, Minus, TriangleAlert } from './icons'

const NOT_CHECKED = 'NOT_CHECKED'

/** One check as a phone checklist: pick the kind, tap an answer for each item, save once. Every item starts as not checked, so nothing passes unseen. */
export function FieldCheckForm({ kinds, busy, disabled, onSave }: { kinds: FieldKindData[]; busy: boolean; disabled?: boolean; onSave: (check: Required<Pick<CrewConditionCheckRequest, 'kind' | 'items'>>, done: () => void) => void }) {
  const [kindCode, setKindCode] = useState(kinds[0]?.code ?? '')
  const [answers, setAnswers] = useState<Readonly<Record<string, string>>>({})
  const kind = kinds.find((k) => k.code === kindCode) ?? kinds[0]
  if (!kind) return null
  const answer = (item: string) => answers[item] ?? NOT_CHECKED
  const looked = kind.items.some((i) => answer(i.code) !== NOT_CHECKED)
  return (
    <>
      <SelectField label="Kind of check" value={kind.code} options={kinds.map((k) => ({ value: k.code, label: k.label }))} onChange={(v) => { setKindCode(v); setAnswers({}) }} />
      <Picture id="field-checklist" data={checklistRing(kind.items, (code) => answer(code) !== NOT_CHECKED)} />
      {kind.items.map((item) => (
        <fieldset key={item.code} className="field-check">
          <legend>{item.label}</legend>
          {kind.conditions.map((c) => {
            const Icon = c.code === NOT_CHECKED ? Minus : c.flagged ? TriangleAlert : Check
            return (
              <button key={c.code} type="button" className="chip field-check__chip" aria-pressed={answer(item.code) === c.code} onClick={() => setAnswers((a) => ({ ...a, [item.code]: c.code }))}>
                <Icon className="btn__icon" aria-hidden />{c.label}
              </button>
            )
          })}
        </fieldset>
      ))}
      <Button icon={ClipboardCheck} disabled={busy || disabled || !looked} onClick={() => onSave({ kind: kind.code, items: kind.items.map((i) => ({ itemCode: i.code, conditionCode: answer(i.code) })) }, () => setAnswers({}))}>
        {busy ? 'Saving' : 'Save check'}
      </Button>
    </>
  )
}
