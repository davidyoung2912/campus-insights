import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { createAnnouncement } from '../../../shared/api/coordinationEndpoints'
import type { AnnouncementList } from '../../../shared/api/types'
import { coordinationProblem } from '../../../shared/coordination/logic/coordination'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Megaphone, Send, X } from '../../../shared/ui/icons'

export function NewAnnouncementDialog({ options: o, onClose, onCreated }: { options: AnnouncementList; onClose: () => void; onCreated: (id: string) => void }) {
  const client = useQueryClient()
  const [audience, setAudience] = useState('STAFF')
  const [scope, setScope] = useState('PROPERTY')
  const [propertyId, setProperty] = useState(o.properties[0]?.id ?? '')
  const [regionId, setRegion] = useState(o.regions[0]?.id ?? '')
  const [dutyCode, setDuty] = useState('')
  const [title, setTitle] = useState('')
  const [body, setBody] = useState('')
  const [expiry, setExpiry] = useState('')
  const [confirm, setConfirm] = useState(false)
  const [slack, setSlack] = useState(false)
  const [sourceType, setSourceType] = useState('')
  const [sourceText, setSourceText] = useState('')
  const staff = audience === 'STAFF'
  const create = useMutation({
    mutationFn: () => createAnnouncement({
      audience, scope, title: title.trim(), body: body.trim(), expiryDate: expiry || undefined,
      propertyId: scope === 'PROPERTY' ? propertyId : undefined, regionId: scope === 'REGION' ? regionId : undefined,
      dutyCode: staff && dutyCode ? dutyCode : undefined, needsConfirm: staff && confirm, postToSlack: staff && slack,
      sourceType: sourceType || undefined, sourceText: sourceType ? sourceText.trim() : undefined,
    }),
    onSuccess: (r) => { void client.invalidateQueries({ queryKey: ['announcements'] }); onCreated(r.data.announcement.id) },
  })
  const submit = (e: FormEvent) => {
    e.preventDefault()
    create.mutate()
  }
  const scopes = [{ value: 'PROPERTY', label: 'One property' }, ...(o.regions.length ? [{ value: 'REGION', label: 'One region' }] : []), ...(o.canCompanyWide ? [{ value: 'COMPANY', label: 'The whole company' }] : [])]
  return (
    <Dialog title="New announcement" subtext="Company-wide and resident or family ones need a second person" icon={Megaphone} onClose={onClose}>
      <form onSubmit={submit} noValidate>
        <SelectField label="For" value={audience} options={[{ value: 'STAFF', label: 'Staff' }, { value: 'RESIDENTS', label: 'Residents' }, { value: 'FAMILIES', label: 'Families' }]} onChange={setAudience} />
        <SelectField label="Where" value={scope} options={scopes} onChange={setScope} />
        {scope === 'PROPERTY' && <SelectField label="Property" value={propertyId} options={o.properties.map((p) => ({ value: p.id, label: p.name }))} onChange={setProperty} />}
        {scope === 'REGION' && <SelectField label="Region" value={regionId} options={o.regions.map((p) => ({ value: p.id, label: p.name }))} onChange={setRegion} />}
        {staff && <SelectField label="Only these people" value={dutyCode} emptyLabel="Everyone there" options={o.duties.map((d) => ({ value: d.code, label: d.label }))} onChange={setDuty} />}
        <Field label="Title" value={title} maxLength={80} onChange={(e) => setTitle(e.target.value)} required />
        <label className="field" htmlFor="announcement-body">
          <span>Message</span>
          <textarea id="announcement-body" className="field__input" rows={4} maxLength={400} value={body} onChange={(e) => setBody(e.target.value)} required />
        </label>
        <Field label="Shown until" type="date" value={expiry} onChange={(e) => setExpiry(e.target.value)} />
        <SelectField label="It comes from" value={sourceType} emptyLabel="Nothing in particular" options={o.sources.map((s) => ({ value: s.code, label: s.label }))} onChange={setSourceType} />
        {sourceType && <Field label="Which one" value={sourceText} maxLength={120} onChange={(e) => setSourceText(e.target.value)} />}
        {staff && <label className="check-row"><input type="checkbox" checked={confirm} onChange={(e) => setConfirm(e.target.checked)} /> Ask people to read and confirm</label>}
        {staff && <label className="check-row"><input type="checkbox" checked={slack} onChange={(e) => setSlack(e.target.checked)} /> Also post the title to the simulated Slack</label>}
        {create.isError && <Banner kind="danger" title="The announcement was not saved"><p>{coordinationProblem(create.error)}</p></Banner>}
        <div className="dialog__actions">
          <Button icon={X} variant="secondary" onClick={onClose}>Cancel</Button>
          <Button icon={Send} type="submit" disabled={create.isPending || !title.trim() || !body.trim()}>{create.isPending ? 'Saving' : 'Publish or send for approval'}</Button>
        </div>
      </form>
    </Dialog>
  )
}
