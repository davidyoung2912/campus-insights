import { useState } from 'react'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Ban, Copy, UserPlus } from '../../../shared/ui/icons'
import { formatDate } from '../../../shared/widgets/logic/format'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
import { useFamilyInvitations, useOfferFamilyInvitation, useRevokeFamilyInvitation } from '../hooks/useFamilyInvitations'
import { FAMILY_OFFERS, inviteLink, offerProblems, revokeAction, statusLabel, type OfferForm } from '../logic/familyInvitations'
import { changeProblem } from '../logic/problem'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { invitationRiver } from '../logic/pictures'

/**
 * The Campus Family support view for access administrators (FAM1): offer a guarantor, payer or emergency-contact relationship, see every invitation with its state, withdraw one or end
 * an accepted relationship. Emails are masked and the link is shown once, to the person who offered it: nothing is emailed. Reading and every change is audited on the server.
 */
export function FamilyInvitations() {
  const q = useFamilyInvitations(true)
  const offer = useOfferFamilyInvitation()
  const revoke = useRevokeFamilyInvitation()
  const [form, setForm] = useState<OfferForm>({ residentAccountCode: '', relationshipCode: '', inviteeEmail: '' })
  const [errors, setErrors] = useState<Record<string, string>>({})
  const [link, setLink] = useState<string | null>(null)
  const [copied, setCopied] = useState(false)
  const onAsk = useAskAboutMark('Family invitations')
  const rows = q.data?.data ?? []
  const submit = (e: React.FormEvent) => {
    e.preventDefault()
    const found = offerProblems(form)
    setErrors(found)
    if (Object.keys(found).length > 0) return
    offer.mutate({ residentAccountCode: form.residentAccountCode.trim(), relationshipCode: form.relationshipCode, inviteeEmail: form.inviteeEmail.trim() }, {
      onSuccess: (r) => { setLink(inviteLink(window.location.origin, r.data.relativeLink)); setCopied(false); setForm({ residentAccountCode: '', relationshipCode: '', inviteeEmail: '' }) },
    })
  }
  const copy = async () => {
    if (!link) return
    try { await navigator.clipboard.writeText(link); setCopied(true) } catch { setCopied(false) }
  }
  return (
    <section aria-labelledby="fam-inv-h" className="page__section">
      <h3 id="fam-inv-h">Campus Family invitations</h3>
      <p className="muted">Offer a family member a relationship to a resident. They make their own account and see only what the relationship allows. Nothing is emailed: you give them the link.</p>
      <form onSubmit={submit} noValidate>
        <Field label="Resident account code" value={form.residentAccountCode} onChange={(e) => setForm({ ...form, residentAccountCode: e.target.value })} {...(errors.residentAccountCode ? { error: errors.residentAccountCode } : {})} />
        <SelectField label="Relationship" value={form.relationshipCode} emptyLabel="Choose a relationship" options={FAMILY_OFFERS} onChange={(v) => setForm({ ...form, relationshipCode: v })} {...(errors.relationshipCode ? { error: errors.relationshipCode } : {})} />
        <Field label="Email address of the invitee" inputMode="email" autoCapitalize="none" spellCheck={false} value={form.inviteeEmail} onChange={(e) => setForm({ ...form, inviteeEmail: e.target.value })} {...(errors.inviteeEmail ? { error: errors.inviteeEmail } : {})} />
        <Button icon={UserPlus} type="submit" disabled={offer.isPending}>{offer.isPending ? 'Offering…' : 'Offer invitation'}</Button>
      </form>
      {offer.isError && <Banner kind="danger" title="The invitation was not created">{changeProblem(offer.error)}</Banner>}
      {link && (
        <Banner kind="success" title="Invitation created" action={<Button icon={Copy} variant="secondary" onClick={() => void copy()}>{copied ? 'Copied' : 'Copy link'}</Button>}>
          <p>Give this link to the invitee. It is shown only now and is open for 14 days.</p>
          <p><code>{link}</code></p>
        </Banner>
      )}
      {q.isError && <p role="alert">The invitations could not be loaded.</p>}
      {q.isSuccess && rows.length === 0 && <p>No invitations yet.</p>}
      <Picture id="access-invitations" data={invitationRiver(rows)} onAsk={onAsk} />
      {rows.length > 0 && (
        <ManagedTable
          sensitive
          tableId="access-family-invitations"
          title="Invitations"
          headingLevel={3}
          columns={[
            { key: 'relationship', label: 'Relationship', dataType: 'TEXT' },
            { key: 'resident', label: 'Resident', dataType: 'TEXT' },
            { key: 'property', label: 'Property', dataType: 'TEXT' },
            { key: 'invitee', label: 'Invitee', dataType: 'TEXT' },
            { key: 'state', label: 'State', dataType: 'TEXT' },
            { key: 'expires', label: 'Expires', dataType: 'DATE' },
          ]}
          rows={rows.map((r) => ({ id: r.id, relationship: r.relationshipName, resident: r.residentAccountCode, property: r.propertyName ?? '', invitee: r.inviteeEmailMasked, state: statusLabel(r.status), expires: r.expiresAtUtc }))}
          rowKey={(r) => String(r.id)}
          rowActions={{
            label: 'Action',
            render: (row) => {
              const r = rows.find((x) => x.id === row.id)
              const act = r ? revokeAction(r.status) : null
              if (!r || !act) return <span className="muted">{r?.acceptedAtUtc ? `Accepted ${formatDate(r.acceptedAtUtc)}` : 'Ended'}</span>
              return <Button icon={Ban} variant="secondary" disabled={revoke.isPending} title={act.effect} onClick={() => revoke.mutate(r.id)}>{act.label} {r.relationshipName}</Button>
            },
          }}
        />
      )}
      {revoke.isError && <Banner kind="danger" title="That was not changed">{changeProblem(revoke.error)}</Banner>}
    </section>
  )
}
