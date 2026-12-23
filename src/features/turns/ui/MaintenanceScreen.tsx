import { useState } from 'react'
import type { MaintenanceData, TriageItemData } from '../../../shared/api/types'
import { completePreventive, getMaintenance, triageWorkOrder } from '../../../shared/api/expansionEndpoints'
import { PropertySheet } from '../../../shared/property/PropertySheet'
import { usePropertySheet } from '../../../shared/property/usePropertySheet'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Dialog } from '../../../shared/ui/Dialog'
import { SelectField } from '../../../shared/ui/Field'
import { CalendarRange, Check, ClipboardCheck, PencilRuler, Save, Wrench } from '../../../shared/ui/icons'
import { ShareButton } from '../../../shared/share/ShareButton'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { ScenarioSwitcher } from '../../../shared/ui/ScenarioSwitcher'
import { ChartWidget } from '../../../shared/widgets/ui/ChartWidget'
import { repairPareto, replacementChart, titleWord } from '../logic/turnModel'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
import { ProposeReplacement } from './ProposeReplacement'
import { SectionedPage } from '../../../shared/sections/SectionedPage'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { queuePicture } from '../logic/pictures'

type Write = Parameters<ReturnType<typeof usePropertySheet<MaintenanceData>>['save']['mutate']>[0]

const PRIORITIES = ['CRITICAL', 'HIGH', 'MEDIUM', 'LOW'].map((v) => ({ value: v, label: titleWord(v) }))
const STATUSES = ['OPEN', 'IN_PROGRESS', 'ON_HOLD', 'COMPLETED', 'CANCELLED'].map((v) => ({ value: v, label: titleWord(v) }))

/** One property's open work, preventive visits and equipment. */
export default function MaintenanceScreen() {
  const [months, setMonths] = useState(24)
  const sheet = usePropertySheet<MaintenanceData>(`maintenance:${months}`, (id, signal) => getMaintenance(id, signal, months))
  return (
    <>
      <PageHeader title="Maintenance" subtext="Triage, preventive work and equipment" icon={Wrench} back />
      <div className="page">
        <PropertySheet sheet={sheet} figures={headlines}>{(d) => <Body key={d.propertyId} d={d} months={months} setMonths={setMonths} save={(w) => sheet.save.mutate(w)} busy={sheet.save.isPending} />}</PropertySheet>
        <div className="work-actions"><ShareButton /></div>
        <ScenarioSwitcher area="turns" />
      </div>
    </>
  )
}

const headlines = (d: MaintenanceData) => [
  { label: 'Work orders waiting', value: String(d.queueTotal) },
  { label: 'Preventive tasks overdue', value: String(d.preventiveOverdue) },
]

const REPAIR_WINDOWS = [12, 24, 36] as const

function Body({ d, months, setMonths, save, busy }: { d: MaintenanceData; months: number; setMonths: (m: number) => void; save: (w: Write) => void; busy: boolean }) {
  const [open, setOpen] = useState<TriageItemData | null>(null)
  const onAsk = useAskAboutMark('Triage queue')
  const watch = d.equipment.filter((e) => e.watch).sort((a, b) => a.conditionScore - b.conditionScore || b.repairCost - a.repairCost)
  return (
    <>
      <SectionedPage page="maintenance" items={[
        { id: 'overview', title: 'Summary', icon: 'overview', node: (
      <Card>
        <h3>{d.propertyName}</h3>
        <p><strong>{d.queueTotal}</strong> open work orders · <strong>{d.preventiveOverdue}</strong> preventive visits overdue · <strong>{watch.length}</strong> items of equipment to watch</p>
        <div className="work-actions"><LinkButton icon={ClipboardCheck} variant="secondary" to="/turns">Turn board</LinkButton></div>
        <p className="muted">{d.basis}</p>
      </Card>
        ) },
        { id: 'queue', title: 'Triage queue', icon: 'queue', bare: true, badge: d.queueTotal > 0 ? { count: d.queueTotal, noun: 'open work orders' } : undefined, node: (
      <Card>
        {d.queue.length === 0 && <><h3>Triage queue</h3><p className="muted">No open work orders.</p></>}
        {d.queueTotal > d.queue.length && <p className="muted">The most urgent {d.queue.length} of {d.queueTotal}.</p>}
        <Picture id="maintenance-queue" data={queuePicture(d)} onAsk={onAsk} />
        {d.queue.length > 0 && (
          <ManagedTable
            tableId="maintenance-triage"
            title="Triage queue"
            columns={[
              { key: 'workOrder', label: 'Work order', dataType: 'TEXT' },
              { key: 'unit', label: 'Unit', dataType: 'TEXT' },
              { key: 'category', label: 'Category', dataType: 'STATUS' },
              { key: 'priority', label: 'Priority', dataType: 'STATUS' },
              { key: 'status', label: 'Status', dataType: 'STATUS' },
              { key: 'age', label: 'Age', dataType: 'NUMBER' },
            ]}
            rows={d.queue.map((w) => ({ id: w.workOrderId, workOrder: w.workOrderCode, unit: w.unitCode ?? null, category: titleWord(w.categoryCode), priority: titleWord(w.priorityCode), status: titleWord(w.statusCode), age: w.ageDays }))}
            rowKey={(r) => String(r.id)}
            renderCell={(col, r) => (col.key === 'age' ? `${String(r.age)} days` : undefined)}
            {...(d.canWork ? { rowActions: { label: 'Triage', render: (r) => { const w = d.queue.find((x) => x.workOrderId === r.id); return w ? <Button icon={PencilRuler} variant="secondary" onClick={() => setOpen(w)}>Triage</Button> : null } } } : {})}
          />
        )}
      </Card>
        ) },
        { id: 'preventive', title: 'Preventive visits due', icon: 'lifecycle', bare: true, badge: d.preventiveOverdue > 0 ? { count: d.preventiveOverdue, noun: 'visits overdue', attention: true } : undefined, node: (
      <Card>
        <h3>Preventive visits due</h3>
        {d.preventive.length === 0 && <p className="muted">Nothing is due soon.</p>}
        <ul className="notes">
          {d.preventive.slice(0, 40).map((t) => (
            <li key={t.taskId} className="item">
              <p><strong>{t.equipmentCode}</strong> · {titleWord(t.systemCode)} · due {t.dueDate} {t.overdueDays > 0 && <span className="badge badge--bad">{t.overdueDays} days overdue</span>}</p>
              {d.canWork && <div className="work-actions"><Button icon={Check} variant="secondary" disabled={busy} onClick={() => save(() => completePreventive(t.taskId, months))}>Mark done</Button></div>}
            </li>
          ))}
        </ul>
      </Card>
        ) },
        { id: 'equipment', title: 'Equipment and repairs', icon: 'equipment', node: (
          <>
      <div className="chart-filters" role="group" aria-label="Repairs window">
        <span className="muted">Repairs window</span>
        {REPAIR_WINDOWS.map((m) => (
          <button key={m} type="button" className="chip" aria-pressed={d.repairMonths === m} onClick={() => setMonths(m)}>
            <CalendarRange aria-hidden="true" className="btn__icon" /> Last {m} months
          </button>
        ))}
      </div>
      <ChartWidget chart={repairPareto(d)} headingLevel={3} />
      <ChartWidget chart={replacementChart(d)} headingLevel={3} />
      {d.charts?.map((c) => <ChartWidget key={c.title} chart={c} headingLevel={3} />)}
      <Card>
        <ManagedTable
          tableId="maintenance-equipment"
          title="Equipment to watch"
          columns={[
            { key: 'equipment', label: 'Equipment', dataType: 'TEXT' },
            { key: 'system', label: 'System', dataType: 'STATUS' },
            { key: 'age', label: 'Age', dataType: 'NUMBER' },
            { key: 'condition', label: 'Condition', dataType: 'NUMBER' },
            { key: 'repairs', label: 'Repairs', dataType: 'NUMBER' },
            { key: 'repairCost', label: 'Repair cost', dataType: 'CURRENCY' },
            { key: 'replace', label: 'Replace', dataType: 'CURRENCY' },
          ]}
          rows={watch.slice(0, 40).map((e) => ({ id: e.equipmentId, equipment: e.equipmentCode, warranty: e.underWarranty, system: titleWord(e.systemCode), age: e.ageYears, condition: e.conditionScore, repairs: e.repairs, repairCost: e.repairCost, replace: e.replacementCost }))}
          rowKey={(r) => String(r.id)}
          renderCell={(col, r) => (col.key === 'equipment' ? `${String(r.equipment)}${r.warranty ? ' (in warranty)' : ''}` : col.key === 'age' ? `${String(r.age)} years` : col.key === 'condition' ? `${String(r.condition)} of 5` : undefined)}
          rowActions={{ label: 'Actions', render: (r) => { const e = watch.find((x) => x.equipmentId === r.id); return e ? <ProposeReplacement equipment={e} propertyId={d.propertyId} asOf={d.asOfDate} /> : null } }}
        />
        <p className="muted">Poor condition, or past its expected life.</p>
      </Card>
          </>
        ) },
      ]} />
      {open && <TriageDialog item={open} d={d} months={months} save={(w) => { save(w); setOpen(null) }} busy={busy} onClose={() => setOpen(null)} />}
    </>
  )
}

function TriageDialog({ item, d, months, save, busy, onClose }: { item: TriageItemData; d: MaintenanceData; months: number; save: (w: Write) => void; busy: boolean; onClose: () => void }) {
  const [priorityCode, setPriority] = useState(item.priorityCode)
  const [statusCode, setStatus] = useState(item.statusCode)
  const [vendorCode, setVendor] = useState(item.vendorCode ?? '')
  return (
    <Dialog title={`Work order ${item.workOrderCode}`} subtext="Set priority, status and vendor" icon={Wrench} onClose={onClose}>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); save(() => triageWorkOrder(item.workOrderId, { priorityCode, statusCode, vendorCode: vendorCode || undefined }, months)) }}>
        <SelectField label="Priority" value={priorityCode} options={PRIORITIES} onChange={setPriority} />
        <SelectField label="Status" value={statusCode} options={STATUSES} onChange={setStatus} />
        <SelectField label="Vendor" value={vendorCode} emptyLabel="Not assigned" options={d.vendors.map((v) => ({ value: v.vendorCode, label: v.vendorName }))} onChange={setVendor} />
        <Button icon={Save} type="submit" disabled={busy}>Save triage</Button>
      </form>
    </Dialog>
  )
}
