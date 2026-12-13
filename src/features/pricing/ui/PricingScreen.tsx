import { useState } from 'react'
import type { PricingData } from '../../../shared/api/types'
import { decideRate, endConcession, getPricing, proposeRate, startConcession, withdrawRate } from '../../../shared/api/expansionEndpoints'
import { PropertySheet } from '../../../shared/property/PropertySheet'
import { usePropertySheet } from '../../../shared/property/usePropertySheet'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Ban, Check, Coins, Plus, RotateCcw, Send } from '../../../shared/ui/icons'
import { ShareButton } from '../../../shared/share/ShareButton'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { ScenarioSwitcher } from '../../../shared/ui/ScenarioSwitcher'
import { ChartWidget } from '../../../shared/widgets/ui/ChartWidget'
import { formatValue, fromPercent } from '../../../shared/widgets/logic/format'
import { positionChart, positionLabel, rateChart, reasonLabel, sellOutText, REASONS } from '../logic/pricingModel'
import { TableWrap } from '../../../shared/ui/TableWrap'
import { SectionedPage } from '../../../shared/sections/SectionedPage'

type Save = (write: Parameters<ReturnType<typeof usePropertySheet<PricingData>>['save']['mutate']>[0]) => void

/** Floor plan rates against surveyed rents and signing, with rate changes decided by a second person and concession programmes. */
export default function PricingScreen() {
  const sheet = usePropertySheet<PricingData>('pricing', getPricing)
  const save: Save = (write) => sheet.save.mutate(write)
  return (
    <>
      <PageHeader title="Pricing" subtext="Floor plan rates, signing and the market" icon={Coins} back />
      <div className="page">
        <PropertySheet sheet={sheet} figures={headlines}>{(d) => <Body key={d.propertyId} d={d} save={save} busy={sheet.save.isPending} />}</PropertySheet>
        <div className="work-actions"><ShareButton /></div>
        <ScenarioSwitcher area="pricing" />
      </div>
    </>
  )
}

const money = (v: number | null | undefined) => formatValue(v, 'CURRENCY')
const percent = (v: number | null | undefined) => formatValue(fromPercent(v), 'PERCENT')

const headlines = (d: PricingData) => [
  { label: `Signed for ${d.nextYearName}`, value: percent(d.propertySignedPercent) },
  ...d.floorPlans.map((f) => ({ label: `${f.floorPlanName}, next year’s rent`, value: money(f.nextRate) })),
]

function Body({ d, save, busy }: { d: PricingData; save: Save; busy: boolean }) {
  return (
    <>
      <SectionedPage page="pricing" items={[
        { id: 'position', title: 'Rates and market position', icon: 'rates', node: (
          <>
      <Card>
        <h3>{d.propertyName}: {d.nextYearName}</h3>
        <p>Signed so far: <strong>{percent(d.propertySignedPercent)}</strong></p>
        <TableWrap>
          <table className="table">
            <thead><tr><th scope="col">Floor plan</th><th scope="col" className="num">Beds</th><th scope="col" className="num">{d.currentYearName}</th><th scope="col" className="num">{d.nextYearName}</th><th scope="col" className="num">Market</th><th scope="col" className="num">Filled last</th><th scope="col" className="num">Signed next</th><th scope="col">At last cycle’s timing</th><th scope="col">Position</th></tr></thead>
            <tbody>
              {d.floorPlans.map((f) => {
                const p = positionLabel(f.positionCode)
                return (
                  <tr key={f.floorPlanCode}>
                    <th scope="row">{f.floorPlanName}</th><td className="num">{f.totalBeds}</td><td className="num">{money(f.currentRate)}</td><td className="num">{money(f.nextRate)}</td>
                    <td className="num">{money(f.compLow)} to {money(f.compHigh)}</td><td className="num">{percent(f.lastYearLeasedPercent)}</td><td className="num">{percent(f.nextYearSignedPercent)}</td>
                    <td>{sellOutText(f)}</td>
                    <td><span className={`badge badge--${p.tone}`}>{p.text}</span></td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </TableWrap>
        <p className="muted">{d.basis}</p>
      </Card>
      <ChartWidget chart={positionChart(d)} headingLevel={3} />
      <ChartWidget chart={rateChart(d)} headingLevel={3} />
      {d.charts?.map((c) => <ChartWidget key={c.title} chart={c} headingLevel={3} />)}
          </>
        ) },
        { id: 'changes', title: 'Rate changes', icon: 'rates', bare: true, node: <RateChanges d={d} save={save} busy={busy} /> },
        { id: 'concessions', title: 'Concessions', icon: 'balances', bare: true, node: <Concessions d={d} save={save} busy={busy} /> },
      ]} />
    </>
  )
}

function RateChanges({ d, save, busy }: { d: PricingData; save: Save; busy: boolean }) {
  const [plan, setPlan] = useState('')
  const [rate, setRate] = useState('')
  const [reason, setReason] = useState(REASONS[0]!.value)
  const submit = (e: React.FormEvent) => {
    e.preventDefault()
    const proposedRate = Number(rate)
    if (!plan || !Number.isFinite(proposedRate) || proposedRate <= 0) return
    save(() => proposeRate({ propertyId: d.propertyId, floorPlanCode: plan, proposedRate, reasonCode: reason }))
    setRate('')
  }
  return (
    <Card>
      <h3>Rate changes</h3>
      {d.rateChanges.length === 0 && <p className="muted">None yet.</p>}
      <ul className="notes">
        {d.rateChanges.map((r) => (
          <li key={r.rateChangeId} className="item">
            <p><strong>{r.floorPlanName}</strong>: {money(r.currentRate)} to {money(r.proposedRate)} <span className="badge badge--neutral">{r.statusCode.toLowerCase()}</span></p>
            <p className="item__meta">{reasonLabel(r.reasonCode)} · asked by {r.requestedByName}{r.decidedByName ? ` · decided by ${r.decidedByName}` : ''}</p>
            {(r.canDecide || r.canWithdraw) && (
              <div className="work-actions">
                {r.canDecide && <Button icon={Check} disabled={busy} onClick={() => save(() => decideRate(r.rateChangeId, true))}>Approve</Button>}
                {r.canDecide && <Button icon={Ban} variant="secondary" disabled={busy} onClick={() => save(() => decideRate(r.rateChangeId, false))}>Reject</Button>}
                {r.canWithdraw && <Button icon={RotateCcw} variant="secondary" disabled={busy} onClick={() => save(() => withdrawRate(r.rateChangeId))}>Withdraw</Button>}
              </div>
            )}
          </li>
        ))}
      </ul>
      {d.canPropose && (
        <form className="form-flow" onSubmit={submit}>
          <h3>Propose a change</h3>
          <SelectField label="Floor plan" value={plan} emptyLabel="Choose…" options={d.floorPlans.map((f) => ({ value: f.floorPlanCode, label: `${f.floorPlanName} (now ${money(f.nextRate)})` }))} onChange={setPlan} />
          <Field label={`New ${d.nextYearName} rate`} inputMode="decimal" value={rate} onChange={(e) => setRate(e.target.value)} />
          <SelectField label="Reason" value={reason} options={REASONS} onChange={setReason} />
          <Button icon={Send} type="submit" disabled={busy || !plan || !rate}>Send for approval</Button>
        </form>
      )}
    </Card>
  )
}

function Concessions({ d, save, busy }: { d: PricingData; save: Save; busy: boolean }) {
  const [name, setName] = useState('')
  const [amount, setAmount] = useState('')
  const [cap, setCap] = useState('')
  const submit = (e: React.FormEvent) => {
    e.preventDefault()
    if (!name.trim() || !amount || !cap) return
    save(() => startConcession({ propertyId: d.propertyId, programName: name.trim(), amountPerBed: Number(amount), bedCap: Number(cap) }))
    setName(''); setAmount(''); setCap('')
  }
  return (
    <Card>
      <h3>Concessions</h3>
      {d.concessions.length === 0 && <p className="muted">None running.</p>}
      <ul className="notes">
        {d.concessions.map((c) => (
          <li key={c.concessionId} className="item">
            <p><strong>{c.programName}</strong>: {money(c.amountPerBed)} a bed · {c.bedsUsed} of {c.bedCap} beds {c.overCap && <span className="badge badge--bad">Over cap</span>} {c.statusCode === 'ENDED' && <span className="badge badge--neutral">ended</span>}</p>
            {d.canPropose && c.statusCode === 'ACTIVE' && <div className="work-actions"><Button icon={Ban} variant="secondary" disabled={busy} onClick={() => save(() => endConcession(c.concessionId))}>End now</Button></div>}
          </li>
        ))}
      </ul>
      {d.canPropose && (
        <form className="form-flow" onSubmit={submit}>
          <h3>Start a concession</h3>
          <Field label="Name" maxLength={120} value={name} onChange={(e) => setName(e.target.value)} />
          <Field label="Amount per bed" inputMode="decimal" value={amount} onChange={(e) => setAmount(e.target.value)} />
          <Field label="Bed cap" inputMode="numeric" value={cap} onChange={(e) => setCap(e.target.value)} />
          <Button icon={Plus} type="submit" disabled={busy || !name.trim() || !amount || !cap}>Start</Button>
        </form>
      )}
    </Card>
  )
}
