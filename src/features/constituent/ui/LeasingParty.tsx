import { useState, type ReactNode } from 'react'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { acceptedRingPicture, correctionPoints, documentStepsPicture, eventRowId, identityStepsPicture, signerTilesPicture, statusTimelinePicture, taskPoints, taskRailPicture, taskRingPicture, taskRowId } from '../domain/leasingApplicantPictures'
import { isApiError } from '../../../shared/api/errors'
import type { PartyWorkspace } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { SelectField } from '../../../shared/ui/Field'
import { Play, RefreshCw, Save, ShieldCheck } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { appBase, APPS } from '../domain/apps'
import { formatDay } from '../domain/familyTasks'
import { APPLICATION_SLUGS, checklistSummary, identityTone, needsCorrection, OWNER_WORDS, stageTone, TASK_LABEL, taskStatusTone } from '../domain/leasingApplication'
import { useReportPartyIdentity, useSavePartyDetails, useSignAsParty, useStartPartyIdentity, usePartyWorkspace } from '../hooks/useLeasingApplication'
import { Failed, ReviewControl, SendControl, Versions } from './LeasingApplication'
import { SignatureList, SignButtons } from './LeasingHandover'

/** A co-applicant's or guarantor's pages (LSG11). They draw only that person's own part; the server returns nothing of the applicant's beyond a first name. */

const path = (slug: string) => `${appBase(APPS.leasing)}/application/${slug}`
const day = (iso: string) => formatDay(iso.slice(0, 10))

function Part({ children, open = false }: { children: (d: PartyWorkspace) => ReactNode; open?: boolean }) {
  const q = usePartyWorkspace()
  if (q.isPending) return <Skeleton height="8rem" />
  if (q.isError || !q.data)
    return (
      <Banner kind="warning" title="Your part could not load" action={<Button icon={RefreshCw} variant="secondary" onClick={() => void q.refetch()}>Try again</Button>}>
        <p>{isApiError(q.error) && q.error.code === 'forbidden' ? 'You are not on an application.' : 'The server could not be reached. Nothing was changed.'}</p>
      </Banner>
    )
  const d = q.data.data
  if (!open && !d.hasPart) return <Banner kind="info" title="No application"><p>{d.note}</p></Banner>
  if (!open && d.locked)
    return <Banner kind="info" title="Check who you are first" action={<LinkButton icon={ShieldCheck} to={path(APPLICATION_SLUGS.identity)}>Identity check</LinkButton>}><p>{d.lockedNote}</p></Banner>
  return <>{children(d)}<p className="muted">{d.simulationNote}</p></>
}

export function PartyIdentityPage() {
  const start = useStartPartyIdentity()
  const report = useReportPartyIdentity()
  const ask = useHelpAboutPictures()
  return (
    <Part open>
      {(d) => !d.identity ? <Banner kind="info" title="No application"><p>{d.note}</p></Banner> : (
        <>
        <Picture id="leasing-identity" data={identityStepsPicture(d.identity)} points={[]} onAsk={ask} />
        <Card labelledBy="lp-id-h">
          <div className="family-doc__head">
            <h2 id="lp-id-h">Identity check</h2>
            <span className={`family-badge family-badge--${identityTone(d.identity.state)}`}>{d.identity.label}</span>
          </div>
          <p role="status">{d.identity.note}</p>
          {d.identity.canStart && <Button icon={Play} onClick={() => start.mutate(undefined)} disabled={start.isPending}>Start the check</Button>}
          {d.identity.canReport.length > 0 && (
            <>
              <h3>Simulated identity service</h3>
              <p className="button-row">
                {d.identity.canReport.map((s) => <Button key={s.code} icon={ShieldCheck} variant="secondary" disabled={report.isPending} onClick={() => report.mutate(s.code)}>Report: {s.label}</Button>)}
              </p>
            </>
          )}
          <Failed error={start.error ?? report.error} />
        </Card>
        </>
      )}
    </Part>
  )
}

function TypeForm({ d }: { d: PartyWorkspace }) {
  const save = useSavePartyDetails()
  const [type, setType] = useState(d.applicantType ?? '')
  return (
    <Card labelledBy="lp-type-h">
      <h2 id="lp-type-h">Your details</h2>
      <div className="form-flow">
        <SelectField label="What best describes you?" value={type} emptyLabel="Choose…" options={d.options.applicantTypes.map((c) => ({ value: c.code, label: c.label }))} onChange={setType} />
        <Button icon={Save} disabled={!type || save.isPending} onClick={() => save.mutate(type)}>Save</Button>
        {save.isSuccess && <p role="status">Saved.</p>}
        <Failed error={save.error} />
      </div>
    </Card>
  )
}

export function PartyChecklistPage() {
  const ask = useHelpAboutPictures()
  return (
    <Part>
      {(d) => (
        <>
          <Picture id="leasing-tasks" data={taskRingPicture(d.tasks)} points={taskPoints(d.tasks)} onAsk={ask} />
          <Picture id="leasing-due" data={taskRailPicture(d.tasks)} points={[]} onAsk={ask} />
          <Card labelledBy="lp-check-h">
            <h2 id="lp-check-h">Your part for {d.propertyName}</h2>
            <p role="status">{checklistSummary(d.tasks)}</p>
            <ul className="family-tasks">
              {d.tasks.map((t) => (
                <li key={t.code} id={taskRowId(t.code)} className="family-task">
                  <div>
                    <strong>{t.title}</strong>
                    <p className="muted">{t.explain}</p>
                    <p className="muted">{t.note} Owner: {OWNER_WORDS[t.owner] ?? 'You'}.</p>
                  </div>
                  <span className={`family-badge family-badge--${taskStatusTone(t.status)}`}>{TASK_LABEL[t.status] ?? t.status}</span>
                </li>
              ))}
            </ul>
          </Card>
          {d.canChooseType && <TypeForm d={d} />}
        </>
      )}
    </Part>
  )
}

export function PartyDocumentsPage() {
  const ask = useHelpAboutPictures()
  return (
    <Part>
      {(d) => d.documents.length === 0 ? <Banner kind="info" title="No documents asked for yet" action={<LinkButton icon={Save} to={path(APPLICATION_SLUGS.checklist)} variant="secondary">Your checklist</LinkButton>}><p>Say what best describes you and the documents appear.</p></Banner> : (
        <>
          <p className="muted">A document here is a sample picked from a list and a reference. Do not use real documents: no file is uploaded or kept.</p>
          {d.documents.some((x) => x.versions.length > 0) && <Picture id="leasing-documents" data={documentStepsPicture(d.documents)} points={[]} onAsk={ask} />}
          {d.documents.map((doc) => (
            <Card key={doc.requirementCode} labelledBy={`lp-doc-${doc.requirementCode}`}>
              <h2 id={`lp-doc-${doc.requirementCode}`}>{doc.title}</h2>
              <Versions doc={doc} />
              {doc.canSubmit && <SendControl doc={doc} choices={d.options} party />}
              {doc.versions[0]?.canReview && <ReviewControl version={doc.versions[0]} choices={d.options} party />}
            </Card>
          ))}
        </>
      )}
    </Part>
  )
}

export function PartyCorrectionsPage() {
  const ask = useHelpAboutPictures()
  return (
    <Part>
      {(d) => {
        const open = needsCorrection(d.documents)
        return (
          <>
            {d.documents.length > 0 && <Picture id="leasing-accepted" data={acceptedRingPicture(d.documents)} points={correctionPoints(d.documents)} onAsk={ask} />}
            {open.length === 0 && <Banner kind="success" title="Nothing to correct"><p>No document of yours is waiting for a replacement.</p></Banner>}
            {open.map((doc) => (
              <Card key={doc.requirementCode} labelledBy={`lp-fix-${doc.requirementCode}`}>
                <h2 id={`lp-fix-${doc.requirementCode}`}>{doc.title}</h2>
                <Versions doc={doc} />
                {doc.canSubmit && <SendControl doc={doc} choices={d.options} party />}
              </Card>
            ))}
          </>
        )
      }}
    </Part>
  )
}

export function PartyTimelinePage() {
  const ask = useHelpAboutPictures()
  return (
    <Part>
      {(d) => (
        <>
        <Picture id="leasing-timeline" data={statusTimelinePicture(d.timeline)} points={[]} onAsk={ask} />
        <Card labelledBy="lp-time-h">
          <div className="family-doc__head">
            <h2 id="lp-time-h">Where it stands</h2>
            {d.stage && <span className={`family-badge family-badge--${stageTone(d.stage)}`}>{d.stageLabel}</span>}
          </div>
          <ol className="family-tasks">
            {d.timeline.map((e) => (
              <li key={`${e.status}-${e.observedAtUtc}`} id={eventRowId(e.status, e.observedAtUtc)} className="family-task">
                <div><strong>{e.label}</strong><p className="muted">{e.source} said “{e.sourceStatus}”.</p></div>
                <span>Last observed {day(e.observedAtUtc)}</span>
              </li>
            ))}
          </ol>
        </Card>
        </>
      )}
    </Part>
  )
}

export function PartyInvitationPage() {
  return (
    <Part open>
      {(d) => !d.hasPart ? <Banner kind="info" title="No application"><p>{d.note}</p></Banner> : (
        <Card labelledBy="lp-inv-h">
          <h2 id="lp-inv-h">Your invitation</h2>
          <p>{d.note} {d.invitedBy} invited you to the application for {d.propertyName}.</p>
          <p className="muted">You see your own tasks and where the application stands. You never see their documents, details, messages or payments, and they never see yours.</p>
        </Card>
      )}
    </Part>
  )
}

export function PartySignaturePage() {
  const sign = useSignAsParty()
  const ask = useHelpAboutPictures()
  return (
    <Part>
      {(d) => (
        <>
        {d.signatures.length > 0 && <Picture id="leasing-signers" data={signerTilesPicture(d.signatures)} points={[]} onAsk={ask} />}
        <Card labelledBy="lp-sign-h">
          <h2 id="lp-sign-h">Your signature</h2>
          {d.stage !== 'LEASE_PREPARATION' && d.stage !== 'LEASE_EXECUTED' && <p className="muted">Signing opens when the application system says the lease is being prepared.</p>}
          <SignatureList signatures={d.signatures} />
          {d.canSign && <SignButtons pending={sign.isPending} onSign={(o) => sign.mutate(o)} />}
          <p className="muted">Only the status is kept. No document or signature is held here.</p>
          <Failed error={sign.error} />
        </Card>
        </>
      )}
    </Part>
  )
}

export function PartyTermsPage() {
  return (
    <Part open>
      {(d) => (
        <>
          <p className="muted">{d.explanationNote} Wording {d.explanationsVersion}.</p>
          {d.explanations.map((x) => (
            <Card key={x.code} labelledBy={`lp-term-${x.code}`}>
              <h2 id={`lp-term-${x.code}`}>{x.title}</h2>
              <p>{x.text}</p>
            </Card>
          ))}
        </>
      )}
    </Part>
  )
}
