import { useState } from 'react'
import { isApiError } from '../../../shared/api/errors'
import type { FamilyChargeData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Dialog } from '../../../shared/ui/Dialog'
import { CircleCheck, CircleSlash, ListChecks, ShieldCheck, X } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { VisualLinkProvider } from '../../../shared/visual/ui/VisualLinkProvider'
import type { PictureData } from '../../../shared/visual/logic/model'
import { chargeFacts, chargeRailPicture, chargeRowId, chargeSplitPicture } from '../domain/familyPictures'
import { CHARGE_STATE_LABEL, chargeTone, chargeWhen, formatMoney, moneySummary, whyNotPayable } from '../domain/familyMoney'
import { formatDay } from '../domain/familyTasks'
import { useConstituent } from '../hooks/constituentContext'
import { useFamilyCharges, useFamilyPay } from '../hooks/useFamilyMoney'

function useMoneyView() {
  const { me } = useConstituent()
  const relationshipId = me?.relationship.id
  return { query: useFamilyCharges(relationshipId), pay: useFamilyPay(relationshipId) }
}

function Loading({ query }: { query: ReturnType<typeof useFamilyCharges> }) {
  if (query.isPending) return <Skeleton height="8rem" />
  return (
    <Banner kind="warning" title="Your charges could not load" action={<Button icon={ListChecks} variant="secondary" onClick={() => void query.refetch()}>Try again</Button>}>
      <p>{isApiError(query.error) && query.error.code === 'forbidden' ? query.error.message : 'The server could not be reached. Nothing was changed.'}</p>
    </Banner>
  )
}

function ChargeRow({ charge, currency, action }: { charge: FamilyChargeData; currency: string; action?: React.ReactNode }) {
  return (
    <li id={chargeRowId(charge.id)} className="family-task">
      <div>
        <strong>{charge.title}</strong>
        <p className="muted">{charge.explanation}</p>
        {charge.statementReference && <p className="muted">Statement {charge.statementReference}</p>}
        {charge.paymentStatusLabel && <p className="muted">Latest payment: {charge.paymentStatusLabel}</p>}
        {charge.confirmationReference && <p className="muted">Confirmation {charge.confirmationReference} (demonstration reference)</p>}
      </div>
      <div className="family-task__when">
        <strong>{formatMoney(charge.amount, currency)}</strong>
        <span className={`family-badge family-badge--${chargeTone(charge.state)}`}>{CHARGE_STATE_LABEL[charge.state]}</span>
        <span>{chargeWhen(charge)}</span>
        {action}
      </div>
    </li>
  )
}

/** The charges this relationship may see, each with a plain-words explanation of the statement line. Read only. */
export function FamilyChargesPage() {
  const { query } = useMoneyView()
  const ask = useHelpAboutPictures()
  if (!query.data) return <Loading query={query} />
  const d = query.data.data
  return (
    <VisualLinkProvider>
    <Picture id="family-charges-rail" data={chargeRailPicture(d)} facts={chargeFacts(d)} onAsk={ask} headline scrub />
    <Picture id="family-charges-split" data={chargeSplitPicture(d)} points={[]} onAsk={ask} />
    <Card labelledBy="family-charges-h">
      <h2 id="family-charges-h">Your charges</h2>
      <p role="status">{moneySummary(d)}</p>
      <p className="muted">As of {formatDay(d.asOfDate)}, {new Date(d.asOfUtc).toLocaleTimeString('en-US', { hour: 'numeric', minute: '2-digit' })}. Only the charges raised for a {d.relationshipName.toLowerCase()}{d.propertyName ? ` for a resident at ${d.propertyName}` : ''} are shown.</p>
      {d.charges.length > 0 && <ul className="family-tasks">{d.charges.map((c) => <ChargeRow key={c.id} charge={c} currency={d.currency} />)}</ul>}
      <p className="muted">{d.note}</p>
    </Card>
    </VisualLinkProvider>
  )
}

/** The simulated hosted payment page. It stands in for a provider's own page: confirming here is what the provider's "finish" would report. No card or bank field is drawn. */
function PaymentDialog({ charge, currency, onClose, onConfirm, busy, error }: { charge: FamilyChargeData; currency: string; onClose: () => void; onConfirm: (outcome: 'APPROVE' | 'DECLINE') => void; busy: boolean; error: string }) {
  return (
    <Dialog title={`Pay ${charge.title.toLowerCase()}`} subtext="Simulated payment page" icon={ShieldCheck} onClose={onClose} compact>
      <Banner kind="info" title="Demonstration only"><p>This stands in for an approved payment provider's own page. No card or bank details are asked for, nothing is sent to anyone, and no money moves.</p></Banner>
      <p>You are paying <strong>{formatMoney(charge.amount, currency)}</strong> for {charge.title.toLowerCase()}.</p>
      {error && <Banner kind="warning" title="That did not work"><p>{error}</p></Banner>}
      <p className="row">
        <Button icon={ShieldCheck} onClick={() => onConfirm('APPROVE')} disabled={busy}>{busy ? 'Paying…' : `Confirm and pay ${formatMoney(charge.amount, currency)}`}</Button>
        <Button icon={CircleSlash} variant="secondary" onClick={() => onConfirm('DECLINE')} disabled={busy}>Simulate a decline</Button>
        <Button icon={X} variant="secondary" onClick={onClose}>Cancel</Button>
      </p>
    </Dialog>
  )
}

/** Payable charges, each handing off to the simulated payment page, and the confirmation afterwards. */
export function FamilyPayPage() {
  const { query, pay } = useMoneyView()
  const [open, setOpen] = useState<FamilyChargeData | null>(null)
  const ask = useHelpAboutPictures()
  if (!query.data) return <Loading query={query} />
  const d = query.data.data
  const payable = d.charges.filter((c) => c.canPay)
  const message = pay.isError ? (isApiError(pay.error) ? pay.error.message : 'That did not work and nothing was changed. Try again.') : ''
  // Only the payable charges have a row here; a mark without one offers no "Show in list".
  const inList = (picture: PictureData): PictureData => ({ ...picture, marks: picture.marks.map((m) => (payable.some((c) => c.id === m.id) ? m : { ...m, row: undefined })) })
  return (
    <VisualLinkProvider>
    <Picture id="family-pay-rail" data={inList(chargeRailPicture(d))} facts={chargeFacts(d)} onAsk={ask} />
    <Picture id="family-pay-split" data={inList(chargeSplitPicture(d))} points={[]} onAsk={ask} />
    <Card labelledBy="family-pay-h">
      <h2 id="family-pay-h">Pay a charge</h2>
      {pay.isSuccess && !open && pay.data.data.status === 'DECLINED' && (
        <Banner kind="warning" title="Payment declined">
          <p>Nothing was paid and nothing will be retried (demonstration reference {pay.data.data.confirmationReference}). The charge is still due.</p>
        </Banner>
      )}
      {pay.isSuccess && !open && pay.data.data.status !== 'DECLINED' && (
        <Banner kind="success" title="Payment confirmed">
          <p>{formatMoney(pay.data.data.amount, pay.data.data.currency)} was confirmed (demonstration reference {pay.data.data.confirmationReference}).</p>
        </Banner>
      )}
      {payable.length === 0 ? (
        <p className="muted"><CircleCheck className="btn__icon" aria-hidden="true" /> {d.charges.length === 0 ? 'There are no charges for you.' : 'Nothing is waiting to be paid.'}</p>
      ) : (
        <ul className="family-tasks">
          {payable.map((c) => (
            <ChargeRow key={c.id} charge={c} currency={d.currency}
              action={<Button icon={ShieldCheck} onClick={() => { pay.reset(); setOpen(c) }}>Open the payment page</Button>} />
          ))}
        </ul>
      )}
      {d.charges.filter((c) => !c.canPay && c.state !== 'PAID').map((c) => <p key={c.id} className="muted">{c.title}: {whyNotPayable(c)}</p>)}
      <p className="muted">Nothing is paid by itself. No card or bank details are ever entered in this app.</p>
      {open && (
        <PaymentDialog charge={open} currency={d.currency} busy={pay.isPending} error={message} onClose={() => setOpen(null)}
          onConfirm={(outcome) => pay.mutate({ chargeId: open.id, outcome }, { onSuccess: () => setOpen(null) })} />
      )}
    </Card>
    </VisualLinkProvider>
  )
}
