import { useState } from 'react'
import type { TurnBoardData, TurnItemData } from '../../../shared/api/types'
import { advanceTurn, failTurnInspection, getTurnBoard, raiseDamageCharge, setTurnVendor } from '../../../shared/api/expansionEndpoints'
import { PropertySheet } from '../../../shared/property/PropertySheet'
import { usePropertySheet } from '../../../shared/property/usePropertySheet'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { ArrowRight, Ban, ClipboardCheck, Coins, PencilRuler, Wrench } from '../../../shared/ui/icons'
import { ShareButton } from '../../../shared/share/ShareButton'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { ScenarioSwitcher } from '../../../shared/ui/ScenarioSwitcher'
import { ChartWidget } from '../../../shared/widgets/ui/ChartWidget'
import { boardColumns, readyChart, riskLabel, TURN_STAGES } from '../logic/turnModel'
import { MoveOutsCard } from './MoveOutsCard'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { unitPicture } from '../logic/pictures'

type Write = Parameters<ReturnType<typeof usePropertySheet<TurnBoardData>>['save']['mutate']>[0]

/** The turn board: every unit being turned, by stage, with the ones that may miss move-in first. */
export default function TurnBoardScreen() {
  const sheet = usePropertySheet<TurnBoardData>('turns', getTurnBoard)
  return (
    <>
      <PageHeader title="Turn board" subtext="Units being turned and which may miss move-in" icon={ClipboardCheck} back />
      <div className="page">
        <PropertySheet sheet={sheet} figures={headlines}>{(d) => <Body key={d.propertyId} d={d} save={(w) => sheet.save.mutate(w)} busy={sheet.save.isPending} />}</PropertySheet>
        <div className="work-actions"><ShareButton /></div>
        <ScenarioSwitcher area="turns" />
      </div>
    </>
  )
}

const headlines = (d: TurnBoardData) => [
  { label: 'Units ready', value: `${d.ready} of ${d.total}` },
  { label: 'At risk', value: String(d.atRisk) },
  { label: 'Late', value: String(d.late) },
]

function Body({ d, save, busy }: { d: TurnBoardData; save: (w: Write) => void; busy: boolean }) {
  const [onlyRisk, setOnlyRisk] = useState(false)
  const [openId, setOpenId] = useState<string | null>(null)
  const open = d.items.find((i) => i.turnId === openId)
  const onAsk = useAskAboutMark('Turn board')
  return (
    <>
      <Card>
        <h2>{d.propertyName}</h2>
        <p><strong>{d.ready}</strong> of {d.total} ready · <strong>{d.atRisk}</strong> at risk · <strong>{d.late}</strong> late</p>
        <div className="work-actions">
          <button type="button" className="chip" aria-pressed={onlyRisk} onClick={() => setOnlyRisk((v) => !v)}><Ban aria-hidden="true" className="btn__icon" />Only Late and at Risk</button>
          <LinkButton icon={Wrench} variant="secondary" to="/maintenance">Maintenance</LinkButton>
        </div>
        <p className="muted">{d.basis}</p>
      </Card>
      <Picture id="turn-units" data={unitPicture(d)} onAsk={onAsk} />
      <div className="board">
        {boardColumns(d.items, onlyRisk).map((c) => (
          <section key={c.code} className="board__column" aria-label={`${c.label}: ${c.items.length} units`}>
            <h3>{c.label} <span className="muted">{c.items.length}</span></h3>
            <ul>
              {c.items.map((i) => {
                const r = riskLabel(i.riskCode)
                return (
                  <li key={i.turnId}>
                    <button type="button" id={`turn-${i.turnId}`} className={`board__card board__card--${r.tone}`} onClick={() => setOpenId(i.turnId)}>
                      <PencilRuler aria-hidden="true" className="btn__icon" />
                      <span><strong>{i.unitCode}</strong> <span className={`badge badge--${r.tone}`}>{r.text}</span><br />
                        <span className="muted">Move-in {i.moveInDate} · {i.daysInStage} days here{i.failedInspections > 0 ? ` · ${i.failedInspections} failed` : ''}</span></span>
                    </button>
                  </li>
                )
              })}
            </ul>
          </section>
        ))}
      </div>
      <MoveOutsCard propertyId={d.propertyId} asOf={d.asOfDate} />
      <ChartWidget chart={readyChart(d)} headingLevel={2} />
      {d.charts?.map((c) => <ChartWidget key={c.title} chart={c} headingLevel={2} />)}
      {open && <TurnDialog item={open} d={d} save={save} busy={busy} onClose={() => setOpenId(null)} />}
    </>
  )
}

function TurnDialog({ item, d, save, busy, onClose }: { item: TurnItemData; d: TurnBoardData; save: (w: Write) => void; busy: boolean; onClose: () => void }) {
  const [amount, setAmount] = useState('')
  const stage = TURN_STAGES.find((c) => c.code === item.stageCode)?.label ?? item.stageCode
  return (
    <Dialog title={`Unit ${item.unitCode}`} subtext="Move the turn on, assign a vendor or raise a charge" icon={ClipboardCheck} onClose={onClose}>
      <p>{stage} · move-in {item.moveInDate} · {item.vendorName ?? 'no vendor assigned'}</p>
      {!d.canWork && <p className="muted">You can look at this turn but not change it.</p>}
      {d.canWork && (
        <>
          <div className="work-actions">
            {item.stageCode !== 'READY' && <Button icon={ArrowRight} disabled={busy} onClick={() => save(() => advanceTurn(item.turnId))}>Move to next stage</Button>}
            {(item.stageCode === 'INSPECT' || item.stageCode === 'SIGN_OFF') && <Button icon={Ban} variant="secondary" disabled={busy} onClick={() => save(() => failTurnInspection(item.turnId))}>Fail inspection</Button>}
          </div>
          {item.stageCode !== 'READY' && <SelectField label="Vendor" value={item.vendorCode ?? ''} emptyLabel="Not assigned" options={d.vendors.map((v) => ({ value: v.vendorCode, label: v.vendorName }))} onChange={(code) => { if (code) save(() => setTurnVendor(item.turnId, code)) }} />}
          <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (amount) { save(() => raiseDamageCharge(item.turnId, Number(amount))); setAmount('') } }}>
            <Field label="Damage charge" hint="Goes to the unit's resident account, due in 14 days." inputMode="decimal" value={amount} onChange={(e) => setAmount(e.target.value)} />
            <Button icon={Coins} variant="secondary" type="submit" disabled={busy || !amount}>Raise charge</Button>
          </form>
        </>
      )}
    </Dialog>
  )
}
