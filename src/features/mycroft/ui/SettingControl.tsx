import { useState } from 'react'
import { isApiError } from '../../../shared/api/errors'
import type { MycroftProposalKind, MycroftSettingItem } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Pause, Play, Power, RotateCcw, Save } from '../../../shared/ui/icons'
import { useSettingChange } from '../hooks/useMycroft'
import { codesOf, flipTo, sourceLabel, switchState, toggleCode } from '../logic/consoleModel'

interface Props {
  item: MycroftSettingItem
  canEdit: boolean
  kinds: readonly MycroftProposalKind[]
}

const problemText = (e: unknown): string => (isApiError(e) ? (e.fieldErrors?.value?.[0] ?? e.message) : 'The change could not be saved. Try again shortly.')

/** One editable setting: its state, where the value comes from, and the one control that changes it. Every change is audited on the server; a change is returned to the configuration with the second button. */
export function SettingControl({ item, canEdit, kinds }: Props) {
  const change = useSettingChange()
  const [draft, setDraft] = useState<string | null>(null)
  const isList = item.type === 'TEXT'
  const shown = draft ?? item.value
  const state = isList ? null : switchState(item)
  const flip = isList ? null : flipTo(item)
  const Icon = item.code.startsWith('mycroft.pause.') ? (flip?.value === 'true' ? Pause : Play) : Power
  const dirty = draft !== null && draft !== item.value

  return (
    <Card>
      <h4>{item.title}</h4>
      <p className="muted">{item.description}</p>
      <p>
        {state && <span className={'badge badge--' + state.tone}>{state.label}</span>} <span className="muted">{sourceLabel(item.source)}</span>
        {item.source === 'DATABASE' && item.fileValue !== null && <span className="muted"> (the server configuration says {item.fileValue === '' ? 'none' : item.fileValue})</span>}
      </p>
      {isList && (
        <fieldset>
          <legend>Switched off</legend>
          <ul className="list">
            {kinds.map((k) => (
              <li key={k.code} className="list__row">
                <label>
                  <input type="checkbox" checked={codesOf(shown).includes(k.code)} disabled={!canEdit || change.isPending} onChange={() => setDraft(toggleCode(shown, k.code))} /> {k.title}
                </label>
              </li>
            ))}
          </ul>
        </fieldset>
      )}
      {canEdit ? (
        <p>
          {flip && <Button variant={flip.value === 'true' && item.code.startsWith('mycroft.pause.') ? 'danger' : 'secondary'} icon={Icon} disabled={change.isPending} onClick={() => change.mutate({ code: item.code, value: flip.value })}>{flip.button}</Button>}
          {isList && <Button icon={Save} disabled={!dirty || change.isPending} onClick={() => change.mutate({ code: item.code, value: shown }, { onSuccess: () => setDraft(null) })}>Save</Button>}{' '}
          {item.source === 'DATABASE' && <Button variant="tertiary" icon={RotateCcw} disabled={change.isPending} onClick={() => change.mutate({ code: item.code, value: null }, { onSuccess: () => setDraft(null) })}>Use the configuration</Button>}
        </p>
      ) : (
        <p className="muted">Changing this needs the Mycroft administrator permission.</p>
      )}
      {change.isError && <Banner kind="danger" title="That did not save">{problemText(change.error)}</Banner>}
    </Card>
  )
}
