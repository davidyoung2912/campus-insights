import { useState } from 'react'
import { ACCOUNT_DETAILS } from '../persona/accountDetails'
import { Button } from './Button'
import { Dialog } from './Dialog'
import { CircleUser, Info, LogIn } from './icons'

interface PersonaCardProps {
  /** The key into ACCOUNT_DETAILS. */
  detailKey: string
  name: string
  /** The card's second line, also the dialog's sub-text. */
  line: string
  onSignIn: () => void
  disabled?: boolean
  current?: boolean
  /** A persona with no account: the dialog says what opening it gives. */
  preview?: boolean
  firstSteps?: readonly string[]
  sees?: readonly string[]
  notSeen?: readonly string[]
}

function Points({ title, items }: { title: string; items?: readonly string[] }) {
  if (!items?.length) return null
  return (
    <section>
      <h3>{title}</h3>
      <ul>{items.map((i) => <li key={i}>{i}</li>)}</ul>
    </section>
  )
}

/** One persona on a sign-in page: pressing the card signs in; Details, at the lower right, explains who they are first. */
export function PersonaCard({ detailKey, name, line, onSignIn, disabled, current, preview, firstSteps, sees, notSeen }: PersonaCardProps) {
  const [open, setOpen] = useState(false)
  const detail = ACCOUNT_DETAILS[detailKey]
  return (
    <li className="persona-card">
      <button type="button" className="persona-card__pick" disabled={disabled} aria-current={current ? 'true' : undefined} onClick={onSignIn}>
        <CircleUser aria-hidden="true" focusable="false" className="btn__icon" />
        <span className="demo-accounts__name">{name}</span>
        <span className="demo-accounts__role">{line}</span>
      </button>
      <Button variant="secondary" icon={Info} className="persona-card__details" onClick={() => setOpen(true)}>
        Details<span className="visually-hidden"> about {name}</span>
      </Button>
      {open && (
        <Dialog title={name} subtext={line} icon={CircleUser} onClose={() => setOpen(false)}>
          <div className="stack">
            {preview && <p className="card card--info">A preview with no account or password. It opens planned pages on this device; nothing behind them works yet.</p>}
            <Points title="What this persona covers" items={detail?.covers} />
            {detail && (
              <section>
                <h3>Why sign in as them</h3>
                <p>{detail.why}</p>
              </section>
            )}
            <Points title="Things to try first" items={firstSteps} />
            <Points title="What they can see" items={sees} />
            <Points title="What they cannot see" items={notSeen} />
            <div className="row">
              <Button icon={LogIn} disabled={disabled} onClick={() => { setOpen(false); onSignIn() }}>Sign In</Button>
            </div>
          </div>
        </Dialog>
      )}
    </li>
  )
}
