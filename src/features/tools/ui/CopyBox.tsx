import { useId, useRef, useState } from 'react'
import { Button } from '../../../shared/ui/Button'
import { Copy } from '../../../shared/ui/icons'

interface Props {
  label: string
  text: string
  /** A draft the person may change before copying. */
  editable?: boolean
  note?: string
}

/** Text a tool made, to copy. Edits last until the tool makes different text. */
export function CopyBox({ label, text, editable = false, note }: Props) {
  const [said, setSaid] = useState('')
  const box = useRef<HTMLTextAreaElement>(null)
  const id = useId()
  const copy = () => {
    // Over plain http (not localhost) there is no clipboard; the box can still be selected and copied by hand.
    if (!navigator.clipboard) { setSaid('Copying needs an https or localhost address. Select the text instead.'); return }
    void navigator.clipboard.writeText(box.current?.value ?? text).then(() => setSaid('Copied.'), () => setSaid('The text could not be copied. Select it instead.'))
  }
  return (
    <div className="stack tool-card">
      <label htmlFor={id}>{label}</label>
      <textarea key={text} ref={box} id={id} className="field__input tool-brief" readOnly={!editable} rows={10} defaultValue={text} />
      <div><Button icon={Copy} variant="secondary" className="btn--small" onClick={copy}>Copy</Button></div>
      {note && <p className="muted">{note}</p>}
      <p role="status">{said}</p>
    </div>
  )
}
