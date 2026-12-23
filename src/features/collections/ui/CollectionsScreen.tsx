import { useState } from 'react'
import type { CollectionAccountData, ResidentCollectionsData } from '../../../shared/api/types'
import { decideWriteOff, getCollections, requestWriteOff, setCollectionCase } from '../../../shared/api/expansionEndpoints'
import { PropertySheet } from '../../../shared/property/PropertySheet'
import { usePropertySheet } from '../../../shared/property/usePropertySheet'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Ban, Check, Coins, PencilRuler, Save, Send } from '../../../shared/ui/icons'
import { ShareButton } from '../../../shared/share/ShareButton'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { ChartWidget } from '../../../shared/widgets/ui/ChartWidget'
import { formatValue } from '../../../shared/widgets/logic/format'
import { agingChart, BUCKET_LABEL, BUCKETS, curveChart, promisePicture, rollChart, rollGrid, stageLabel, STAGES, WRITE_OFF_REASONS } from '../logic/collectionsModel'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { TableWrap } from '../../../shared/ui/TableWrap'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
import { formatDate } from '../../../shared/widgets/logic/format'
import { SectionedPage } from '../../../shared/sections/SectionedPage'

type Write = Parameters<ReturnType<typeof usePropertySheet<ResidentCollectionsData>>['save']['mutate']>[0]

/** Resident balances for one property: how old they are, how they are moving, and the accounts to chase. Accounts are codes and units, never names. */
export default function CollectionsScreen() {
  const sheet = usePropertySheet<ResidentCollectionsData>('collections', getCollections)
  return (
    <>
      <PageHeader title="Collections" subtext="Resident balances and the next step on each" icon={Coins} back />
      <div className="page">
        <PropertySheet sheet={sheet} figures={headlines}>{(d) => <Body key={d.propertyId} d={d} save={(w) => sheet.save.mutate(w)} busy={sheet.save.isPending} />}</PropertySheet>
        <div className="work-actions"><ShareButton /></div>
      </div>
    </>
  )
}

const money = (v: number | null | undefined) => formatValue(v, 'CURRENCY')

const headlines = (d: ResidentCollectionsData) => [
  { label: 'Past due', value: money(d.pastDue) },
  { label: 'Accounts behind', value: `${d.accountsPastDue} of ${d.accountCount}` },
  { label: 'Broken promises', value: String(d.brokenPromises) },
  { label: 'All open', value: money(d.openBalance) },
]

function Body({ d, save, busy }: { d: ResidentCollectionsData; save: (w: Write) => void; busy: boolean }) {
  const [open, setOpen] = useState<CollectionAccountData | null>(null)
  const onAsk = useAskAboutMark('Collections')
  return (
    <>
      <SectionedPage page="collections" items={[
        { id: 'balances', title: 'Balances', icon: 'balances', node: (
          <>
      <Card>
        <h3>{d.propertyName} at {d.asOfDate}</h3>
        <dl className="facts">
          <dt>Past due</dt><dd>{money(d.pastDue)}</dd>
          <dt>Accounts behind</dt><dd>{d.accountsPastDue} of {d.accountCount}</dd>
          <dt>Broken promises</dt><dd>{d.brokenPromises}</dd>
          <dt>All open</dt><dd>{money(d.openBalance)}</dd>
        </dl>
        <p className="muted">{d.basis}</p>
      </Card>
      <ChartWidget chart={agingChart(d)} headingLevel={3} />
          </>
        ) },
        ...(d.writeOffs.length > 0 ? [{ id: 'writeoffs', title: 'Write-offs waiting', icon: 'approvals' as const, bare: true, badge: { count: d.writeOffs.length, noun: 'write-offs waiting' }, node: (
        <Card>
          <h3>Write-offs waiting</h3>
          <ul className="notes">
            {d.writeOffs.map((w) => (
              <li key={w.writeOffId} className="item">
                <p><strong>{w.accountCode}</strong>: {money(w.amount)}</p>
                <p className="item__meta">{WRITE_OFF_REASONS.find((r) => r.value === w.reasonCode)?.label ?? w.reasonCode} · asked by {w.requestedByName}</p>
                {w.canDecide && (
                  <div className="work-actions">
                    <Button icon={Check} disabled={busy} onClick={() => save(() => decideWriteOff(w.writeOffId, true))}>Approve</Button>
                    <Button icon={Ban} variant="secondary" disabled={busy} onClick={() => save(() => decideWriteOff(w.writeOffId, false))}>Reject</Button>
                  </div>
                )}
              </li>
            ))}
          </ul>
        </Card>

        ) }] : []),
        { id: 'chase', title: 'Accounts to chase', icon: 'queue', bare: true, badge: d.worklistTotal > 0 ? { count: d.worklistTotal, noun: 'accounts behind', attention: d.brokenPromises > 0 } : undefined, node: (
          <>
      <Picture id="collections-promises" data={promisePicture(d)} onAsk={onAsk} />
      <Card>
        {d.worklist.length === 0 && <><h3>Accounts to chase</h3><p className="muted">Nothing is past due.</p></>}
        {d.worklistTotal > d.worklist.length && <p className="muted">The largest {d.worklist.length} of {d.worklistTotal}.</p>}
        {d.worklist.length > 0 && (
          <ManagedTable
            tableId="collections-accounts"
            title="Accounts to chase"
            columns={[
              { key: 'account', label: 'Account', dataType: 'TEXT' },
              { key: 'unit', label: 'Unit', dataType: 'TEXT' },
              { key: 'pastDue', label: 'Past due', dataType: 'CURRENCY' },
              { key: 'oldest', label: 'Oldest', dataType: 'NUMBER' },
              { key: 'step', label: 'Step', dataType: 'STATUS' },
              { key: 'promise', label: 'Promise', dataType: 'DATE' },
            ]}
            rows={d.worklist.map((a) => ({ id: a.accountId, account: a.accountCode, unit: a.unitCode, pastDue: a.pastDue, oldest: a.oldestDays, step: stageLabel(a.stageCode), promise: a.promiseDate ?? null, broken: a.promiseBroken }))}
            rowKey={(r) => String(r.id)}
            renderCell={(col, r) => (col.key === 'oldest' ? `${String(r.oldest)} days` : col.key === 'promise' ? (r.promise ? <>{formatDate(String(r.promise))} {r.broken === true && <span className="badge badge--bad">Broken</span>}</> : <span className="muted">No promise</span>) : undefined)}
            rowActions={{ label: 'Work', render: (r) => { const a = d.worklist.find((x) => x.accountId === r.id); return a ? <Button icon={PencilRuler} variant="secondary" onClick={() => setOpen(a)}>Work</Button> : null } }}
          />
        )}
      </Card>
          </>
        ) },
        { id: 'movement', title: 'Balance movement', icon: 'movement', node: (
          <>
      <RollGrid d={d} />
      <ChartWidget chart={rollChart(d)} headingLevel={3} />
      <ChartWidget chart={curveChart(d)} headingLevel={3} />
      {d.charts?.map((c) => <ChartWidget key={c.title} chart={c} headingLevel={3} />)}
          </>
        ) },
      ]} />
      {open && <AccountDialog account={open} save={(w) => { save(w); setOpen(null) }} busy={busy} onClose={() => setOpen(null)} />}
    </>
  )
}

function RollGrid({ d }: { d: ResidentCollectionsData }) {
  const rows = rollGrid(d.rollRates)
  return (
    <Card>
      <h3>How balances moved in 30 days</h3>
      <p className="muted">Rows are where an account was; columns are where it is now. Darker means a larger share of the row.</p>
      <TableWrap>
        <table className="table">
          <thead><tr><th scope="col">Was</th>{BUCKETS.map((b) => <th key={b} scope="col" className="num">{BUCKET_LABEL[b]}</th>)}</tr></thead>
          <tbody>
            {rows.map((r) => (
              <tr key={r.from}>
                <th scope="row">{BUCKET_LABEL[r.from]}</th>
                {r.cells.map((c) => <td key={c.to} className={`num heat heat--${c.direction}`} style={{ ['--heat' as string]: c.share }}>{c.accounts}</td>)}
              </tr>
            ))}
          </tbody>
        </table>
      </TableWrap>
    </Card>
  )
}

function AccountDialog({ account, save, busy, onClose }: { account: CollectionAccountData; save: (w: Write) => void; busy: boolean; onClose: () => void }) {
  const [stage, setStage] = useState(account.stageCode ?? 'REMINDER')
  const [date, setDate] = useState('')
  const [amount, setAmount] = useState('')
  const [writeOff, setWriteOff] = useState('')
  const [reason, setReason] = useState(WRITE_OFF_REASONS[0]!.value)
  return (
    <Dialog title={`Account ${account.accountCode}`} subtext="Record the next step or ask for a write-off" icon={Coins} onClose={onClose}>
      <p>{account.unitCode} · {money(account.pastDue)} past due · {account.hasGuarantor ? 'has a guarantor' : 'no guarantor'}</p>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); save(() => setCollectionCase(account.accountId, { stageCode: stage, promiseDate: date || undefined, promiseAmount: amount ? Number(amount) : undefined })) }}>
        <SelectField label="Next step" value={stage} options={STAGES} onChange={setStage} />
        <Field label="Promised date (optional)" type="date" value={date} onChange={(e) => setDate(e.target.value)} />
        <Field label="Promised amount (optional)" inputMode="decimal" value={amount} onChange={(e) => setAmount(e.target.value)} />
        <Button icon={Save} type="submit" disabled={busy}>Record</Button>
      </form>
      {!account.pendingWriteOff && (
        <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (writeOff) save(() => requestWriteOff(account.accountId, { amount: Number(writeOff), reasonCode: reason })) }}>
          <h3>Ask to write off</h3>
          <Field label="Amount" inputMode="decimal" value={writeOff} onChange={(e) => setWriteOff(e.target.value)} />
          <SelectField label="Reason" value={reason} options={WRITE_OFF_REASONS} onChange={setReason} />
          <Button icon={Send} variant="secondary" type="submit" disabled={busy || !writeOff}>Send for approval</Button>
        </form>
      )}
    </Dialog>
  )
}
