import { useState } from 'react'
import type { EquipmentData } from '../../../shared/api/types'
import { actOnReview } from '../../../shared/api/reviewEndpoints'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { ArrowRight, Check, Coins } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { replacementRequest } from '../logic/turnModel'

/** Turns failing equipment into a capital request on the capital review, where a second person decides it. */
export function ProposeReplacement({ equipment, propertyId, asOf }: { equipment: EquipmentData; propertyId: string; asOf: string }) {
  const { user } = useWorkspace()
  const [open, setOpen] = useState(false)
  const [state, setState] = useState<'idle' | 'sending' | 'sent'>('idle')
  const [failed, setFailed] = useState<string | null>(null)
  if (!(user?.permissions ?? []).includes('PLAN.WORK')) return null
  const send = () => {
    setState('sending')
    setFailed(null)
    actOnReview('capital', 'submit-request', replacementRequest(equipment, propertyId, asOf))
      .then(() => setState('sent'))
      .catch((e: unknown) => { setState('idle'); setFailed(e instanceof Error ? e.message : 'The request was not saved.') })
  }
  return (
    <>
      <Button icon={Coins} variant="secondary" onClick={() => setOpen(true)}>Propose replacement</Button>
      {open && (
        <Dialog title="Propose replacement" icon={Coins} onClose={() => setOpen(false)}>
          {state === 'sent' ? (
            <>
              <p>Sent for a decision.</p>
              <LinkButton icon={ArrowRight} to="/reviews/capital">Capital review</LinkButton>
            </>
          ) : (
            <>
              <p>A capital request to replace {equipment.equipmentCode}, at its recorded replacement cost, needed within a year. No yearly benefit is claimed.</p>
              {failed && <p role="alert">{failed}</p>}
              <Button icon={Check} disabled={state === 'sending'} onClick={send}>Send for decision</Button>
            </>
          )}
        </Dialog>
      )}
    </>
  )
}
