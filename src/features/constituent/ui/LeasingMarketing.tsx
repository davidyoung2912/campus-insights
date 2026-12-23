import { useState, type ReactNode } from 'react'
import { Link } from 'react-router'
import { isApiError } from '../../../shared/api/errors'
import * as api from '../../../shared/api/leasingMarketingEndpoints'
import type { MarketingCampaign, MarketingWorkspace } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Archive, Check, CircleStop, FilePlus, ListPlus, Play, RefreshCw, Save, Send, ThumbsUp, Upload } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { TableWrap } from '../../../shared/ui/TableWrap'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import {
  audienceSplitPicture, campaignFormsPicture, campaignSpanPicture, coverageBarsPicture, experimentBarsPicture, feedbackRowId, landingRowId, landingStepsPicture, listingRailPicture,
  listingTilesPicture, packBarsPicture, qualityBarsPictures, ratingDotsPicture, spendBarsPicture, themeBarsPicture, versionRowId, versionStepsPicture,
} from '../domain/leasingMarketingPictures'
import { formatDay } from '../domain/familyTasks'
import { money, PACING_WORDS } from '../domain/leasingMarketing'
import { useMarketing, useMarketingWrite } from '../hooks/useLeasingMarketing'

const words = (code: string) => code.charAt(0) + code.slice(1).toLowerCase().replaceAll('_', ' ')
const percent = (v: number | null | undefined) => (v == null ? 'Not available' : `${v.toFixed(1)}%`)

function Failed({ error }: { error: unknown }) {
  if (!error) return null
  const fields = isApiError(error) ? Object.values(error.fieldErrors ?? {}).flat() : []
  return <p role="alert" className="field__error">{fields.length > 0 ? fields.join(' ') : isApiError(error) ? error.message : 'That did not work and nothing was saved.'}</p>
}

const Badge = ({ tone, children }: { tone: 'good' | 'warn' | 'neutral'; children: ReactNode }) => <span className={`family-badge family-badge--${tone}`}>{children}</span>
const Status = ({ status }: { status: string }) => <Badge tone={status === 'PUBLISHED' || status === 'APPROVED' || status === 'RUNNING' ? 'good' : status === 'IN_REVIEW' || status === 'SUBMITTED' ? 'warn' : 'neutral'}>{words(status)}</Badge>

function Block({ id, title, children }: { id: string; title: string; children: ReactNode }) {
  return <Card labelledBy={id}><h2 id={id}>{title}</h2>{children}</Card>
}

function Table({ columns, rows, empty }: { columns: readonly string[]; rows: readonly (readonly ReactNode[])[]; empty: string }) {
  if (rows.length === 0) return <p className="muted">{empty}</p>
  return (
    <TableWrap>
      <table className="table">
        <thead><tr>{columns.map((c) => <th key={c} scope="col">{c}</th>)}</tr></thead>
        <tbody>{rows.map((r, i) => <tr key={i}><th scope="row">{r[0]}</th>{r.slice(1).map((c, j) => <td key={j}>{c}</td>)}</tr>)}</tbody>
      </table>
    </TableWrap>
  )
}

type Write = ReturnType<typeof useMarketingWrite>

/** One read feeds every page; each page has its own write state. */
function Workspace({ children }: { children: (d: MarketingWorkspace, write: Write) => ReactNode }) {
  const q = useMarketing()
  const write = useMarketingWrite()
  if (q.isPending) return <Skeleton height="12rem" />
  if (q.isError || !q.data) {
    return (
      <Banner kind="warning" title="This page could not load" action={<Button icon={RefreshCw} variant="secondary" onClick={() => void q.refetch()}>Try again</Button>}>
        <p>{isApiError(q.error) && q.error.code === 'forbidden' ? 'Only a marketing manager has these pages.' : 'The server could not be reached. Nothing was changed.'}</p>
      </Banner>
    )
  }
  return <><Failed error={write.error} />{children(q.data.data, write)}<p className="muted">{q.data.data.note}</p></>
}

const properties = (d: MarketingWorkspace) => d.properties.map((p) => ({ value: p.id, label: p.name }))
const campaignOptions = (list: readonly MarketingCampaign[]) => list.map((c) => ({ value: c.id, label: `${c.name} (${c.code})` }))

function ContentForm({ d, write }: { d: MarketingWorkspace; write: Write }) {
  const [propertyId, setProperty] = useState(d.properties[0]?.id ?? '')
  const latest = d.versions.find((v) => v.propertyId === propertyId && v.status === 'PUBLISHED')
  const [draft, setDraft] = useState<{ headline: string; summary: string; walkNote: string } | null>(null)
  const text = draft ?? { headline: latest?.headline ?? '', summary: latest?.summary ?? '', walkNote: latest?.walkNote ?? '' }
  const [checked, setChecked] = useState(false)
  return (
    <Block id="mk-new-content" title="Draft new listing words">
      <div className="form-flow">
        <SelectField label="Property" value={propertyId} options={properties(d)} onChange={(v) => { setProperty(v); setDraft(null); setChecked(false) }} />
        <Field label="Headline" maxLength={120} value={text.headline} onChange={(e) => setDraft({ ...text, headline: e.target.value })} />
        <Field label="Description" maxLength={600} value={text.summary} onChange={(e) => setDraft({ ...text, summary: e.target.value })} />
        <Field label="Getting to campus (optional)" maxLength={200} value={text.walkNote} onChange={(e) => setDraft({ ...text, walkNote: e.target.value })} />
        <label className="choice"><input type="checkbox" checked={checked} onChange={(e) => setChecked(e.target.checked)} /><span>I checked these words today.</span></label>
        <Button icon={FilePlus} disabled={write.isPending || !checked}
          onClick={() => write.mutate(() => api.addContent({ propertyId, headline: text.headline, summary: text.summary, walkNote: text.walkNote || null, verifiedOn: d.today }), { onSuccess: () => { setDraft(null); setChecked(false) } })}>Save draft</Button>
      </div>
    </Block>
  )
}

export function MarketingContentPage() {
  const ask = useHelpAboutPictures()
  return (
    <Workspace>
      {(d, write) => (
        <>
          <p className="muted">Publishing changes the public property page. Someone other than the author publishes, and earlier versions are kept.</p>
          <Picture id="leasing-marketing-content" data={versionStepsPicture(d.versions)} points={[]} onAsk={ask} />
          <ul className="family-tasks">
            {d.versions.map((v) => (
              <li key={v.id} id={versionRowId(v.id)} className="family-task">
                <div>
                  <strong>{v.propertyName}, version {v.versionNo}</strong> <Status status={v.status} />
                  <p><strong>{v.headline}</strong><br />{v.summary}{v.walkNote && <><br />{v.walkNote}</>}</p>
                  <p className="muted">By {v.owner}{v.reviewer ? `, published by ${v.reviewer}` : ''}. Checked {formatDay(v.verifiedOn)}.</p>
                  {v.status === 'DRAFT' && v.mine && <Button icon={Upload} disabled={write.isPending} onClick={() => write.mutate(() => api.stepContent(v.id, 'submit'))}>Send for review</Button>}
                  {v.status === 'IN_REVIEW' && (v.mine
                    ? <p className="muted">Waiting for someone else to publish it.</p>
                    : <Button icon={ThumbsUp} disabled={write.isPending} onClick={() => write.mutate(() => api.stepContent(v.id, 'publish'))}>Publish</Button>)}
                  {v.status === 'PUBLISHED' && <Button icon={Archive} variant="secondary" disabled={write.isPending} onClick={() => write.mutate(() => api.stepContent(v.id, 'retire'))}>Take off the public pages</Button>}
                </div>
              </li>
            ))}
          </ul>
          <ContentForm d={d} write={write} />
        </>
      )}
    </Workspace>
  )
}

export function MarketingListingsPage() {
  const ask = useHelpAboutPictures()
  return (
    <Workspace>
      {(d) => (
        <>
          <Picture id="leasing-marketing-listings" data={listingTilesPicture(d.listings)} points={[]} onAsk={ask} />
          <Picture id="leasing-marketing-listing-dates" data={listingRailPicture(d.listings, d.today)} points={[]} onAsk={ask} />
          {d.listings.map((l) => (
            <Block key={l.propertyId} id={`mk-l-${l.propertyId}`} title={l.propertyName}>
              <p className="muted">{l.owner ? `Owner of the words: ${l.owner}.` : 'No published words with an owner.'} {l.verifiedOn ? `Checked ${formatDay(l.verifiedOn)}.` : 'Never checked.'}</p>
              {l.issues.length === 0 ? <p>Nothing to fix.</p> : <ul>{l.issues.map((i) => <li key={i.code}>{i.text} {i.blocks && <Badge tone="warn">Fix first</Badge>}</li>)}</ul>}
            </Block>
          ))}
        </>
      )}
    </Workspace>
  )
}

function LandingForm({ d, write }: { d: MarketingWorkspace; write: Write }) {
  const [campaignId, setCampaign] = useState(d.campaigns[0]?.id ?? '')
  const [heroTitle, setTitle] = useState('')
  const [blocks, setBlocks] = useState<readonly string[]>(['HIGHLIGHTS', 'TOUR'])
  return (
    <Block id="mk-new-landing" title="Draft a landing page">
      <div className="form-flow">
        <SelectField label="Campaign" value={campaignId} options={campaignOptions(d.campaigns)} onChange={setCampaign} />
        <Field label="Title" maxLength={100} hint="No figures, prices or promises." value={heroTitle} onChange={(e) => setTitle(e.target.value)} />
        <fieldset>
          <legend>Blocks</legend>
          {d.blocks.map((b) => (
            <label key={b.code} className="choice">
              <input type="checkbox" checked={blocks.includes(b.code)} onChange={(e) => setBlocks(e.target.checked ? [...blocks, b.code] : blocks.filter((x) => x !== b.code))} />
              <span>{b.label}</span>
            </label>
          ))}
        </fieldset>
        <Button icon={FilePlus} disabled={write.isPending || !campaignId || !heroTitle || blocks.length === 0}
          onClick={() => write.mutate(() => api.addLanding(campaignId, { heroTitle, blocks: [...blocks] }), { onSuccess: () => setTitle('') })}>Save draft</Button>
      </div>
    </Block>
  )
}

export function MarketingLandingPageBuilder() {
  const ask = useHelpAboutPictures()
  return (
    <Workspace>
      {(d, write) => (
        <>
          <Picture id="leasing-marketing-landing" data={landingStepsPicture(d.landingPages)} points={[]} onAsk={ask} />
          <ul className="family-tasks">
            {d.landingPages.map((p) => (
              <li key={p.id} id={landingRowId(p.id)} className="family-task">
                <div>
                  <strong>{p.campaignCode}, version {p.versionNo}</strong> <Status status={p.status} />
                  <p>{p.heroTitle}</p>
                  <p className="muted">By {p.owner}. Blocks: {p.blocks.map((b) => d.blocks.find((x) => x.code === b)?.label ?? b).join(', ')}.</p>
                  {p.status === 'PUBLISHED' && <p><Link to={`/leasing/landing/${p.campaignCode}`}>Open the public page</Link></p>}
                  {p.status === 'DRAFT' && p.mine && <Button icon={Upload} disabled={write.isPending} onClick={() => write.mutate(() => api.stepLanding(p.id, 'submit'))}>Send for review</Button>}
                  {(p.status === 'IN_REVIEW' || p.status === 'SUPERSEDED') && !p.mine && (
                    <Button icon={ThumbsUp} disabled={write.isPending} onClick={() => write.mutate(() => api.stepLanding(p.id, 'publish'))}>{p.status === 'SUPERSEDED' ? 'Go back to this version' : 'Publish'}</Button>
                  )}
                  {p.status === 'PUBLISHED' && <Button icon={Archive} variant="secondary" disabled={write.isPending} onClick={() => write.mutate(() => api.stepLanding(p.id, 'retire'))}>Retire</Button>}
                </div>
              </li>
            ))}
          </ul>
          <LandingForm d={d} write={write} />
        </>
      )}
    </Workspace>
  )
}

function CampaignForm({ d, write }: { d: MarketingWorkspace; write: Write }) {
  const [v, set] = useState({ propertyId: d.properties[0]?.id ?? '', code: '', name: '', channel: d.channels[0]?.code ?? '', startDate: d.today, endDate: '', budget: '' })
  const field = (key: keyof typeof v) => (value: string) => set((x) => ({ ...x, [key]: value }))
  return (
    <Block id="mk-new-campaign" title="Register a campaign">
      <div className="form-flow">
        <SelectField label="Property" value={v.propertyId} options={properties(d)} onChange={field('propertyId')} />
        <Field label="Code" maxLength={40} hint="Capital letters, numbers and dashes. It goes in links as c=CODE." value={v.code} onChange={(e) => field('code')(e.target.value.toUpperCase())} />
        <Field label="Name" maxLength={100} value={v.name} onChange={(e) => field('name')(e.target.value)} />
        <SelectField label="Channel" value={v.channel} options={d.channels.map((c) => ({ value: c.code, label: c.label }))} onChange={field('channel')} />
        <Field label="Starts" type="date" value={v.startDate} onChange={(e) => field('startDate')(e.target.value)} />
        <Field label="Ends" type="date" min={v.startDate} value={v.endDate} onChange={(e) => field('endDate')(e.target.value)} />
        <Field label="Planned budget, dollars" type="number" min={0} value={v.budget} onChange={(e) => field('budget')(e.target.value)} />
        <Button icon={ListPlus} disabled={write.isPending || !v.code || !v.name || !v.endDate || v.budget === ''}
          onClick={() => write.mutate(
            () => api.addCampaign({ ...v, termCode: null, budget: Number(v.budget) }),
            { onSuccess: () => set((x) => ({ ...x, code: '', name: '', endDate: '', budget: '' })) },
          )}>Register</Button>
      </div>
    </Block>
  )
}

function UnknownCodes({ d, write }: { d: MarketingWorkspace; write: Write }) {
  const [choice, setChoice] = useState<Record<string, string>>({})
  return (
    <Block id="mk-unknown" title="Unknown codes">
      {d.unknownCodes.length === 0 ? <p className="muted">Every code that arrived belongs to a campaign.</p> : d.unknownCodes.map((u) => (
        <div key={u.code} className="form-flow">
          <p><strong>{u.code}</strong>: {u.leads} {u.leads === 1 ? 'form' : 'forms'}, first on {formatDay(u.firstSeen)}.</p>
          <SelectField label={`Campaign for ${u.code}`} value={choice[u.code] ?? ''} emptyLabel="Choose" options={campaignOptions(d.campaigns)} onChange={(v) => setChoice({ ...choice, [u.code]: v })} />
          <Button icon={Save} disabled={write.isPending || !choice[u.code]} onClick={() => write.mutate(() => api.mapSource(u.code, choice[u.code]!))}>Map it</Button>
        </div>
      ))}
    </Block>
  )
}

export function MarketingRegistryPage() {
  const ask = useHelpAboutPictures()
  return (
    <Workspace>
      {(d, write) => (
        <>
          <Block id="mk-campaigns" title="Campaigns">
            <Picture id="leasing-marketing-coverage" data={coverageBarsPicture(d.sourceCoveragePercent)} points={[]} onAsk={ask} />
            <Picture id="leasing-marketing-campaign-forms" data={campaignFormsPicture(d.campaigns, 'Interest forms by campaign')} points={[]} onAsk={ask} />
            <Table empty="No campaign yet." columns={['Campaign', 'Code', 'Channel', 'Property', 'Runs', 'Forms']}
              rows={d.campaigns.map((c) => [c.name, c.code, c.channelLabel, c.propertyName, `${formatDay(c.startDate)} to ${formatDay(c.endDate)}`, c.leads])} />
            <p>{d.sourceCoveragePercent == null ? 'No interest form yet.' : `${percent(d.sourceCoveragePercent)} of interest forms have a known campaign.`}</p>
          </Block>
          <UnknownCodes d={d} write={write} />
          <CampaignForm d={d} write={write} />
        </>
      )}
    </Workspace>
  )
}

function ExperimentForm({ d, write }: { d: MarketingWorkspace; write: Write }) {
  const [v, set] = useState({ campaignId: d.campaigns[0]?.id ?? '', hypothesis: '', variantTitle: '', startDate: d.today, endDate: '', minimumViews: '200' })
  const field = (key: keyof typeof v) => (value: string) => set((x) => ({ ...x, [key]: value }))
  return (
    <Block id="mk-new-exp" title="Try a second title">
      <div className="form-flow">
        <SelectField label="Campaign" value={v.campaignId} options={campaignOptions(d.campaigns)} onChange={field('campaignId')} />
        <Field label="What you expect" maxLength={200} value={v.hypothesis} onChange={(e) => field('hypothesis')(e.target.value)} />
        <Field label="Second title" maxLength={100} hint="No figures, prices or promises." value={v.variantTitle} onChange={(e) => field('variantTitle')(e.target.value)} />
        <Field label="Starts" type="date" min={d.today} value={v.startDate} onChange={(e) => field('startDate')(e.target.value)} />
        <Field label="Ends" type="date" min={v.startDate} value={v.endDate} onChange={(e) => field('endDate')(e.target.value)} />
        <Field label="Views needed for each title" type="number" min={100} value={v.minimumViews} onChange={(e) => field('minimumViews')(e.target.value)} />
        <Button icon={FilePlus} disabled={write.isPending || !v.hypothesis || !v.variantTitle || !v.endDate}
          onClick={() => write.mutate(
            () => api.addExperiment(v.campaignId, { hypothesis: v.hypothesis, variantTitle: v.variantTitle, startDate: v.startDate, endDate: v.endDate, minimumViews: Number(v.minimumViews) }),
            { onSuccess: () => set((x) => ({ ...x, hypothesis: '', variantTitle: '', endDate: '' })) },
          )}>Save draft</Button>
      </div>
    </Block>
  )
}

export function MarketingExperimentsPage() {
  const ask = useHelpAboutPictures()
  return (
    <Workspace>
      {(d, write) => (
        <>
          {d.experiments.map((e) => (
            <Card key={e.id} labelledBy={`mk-e-${e.id}`}>
              <h2 id={`mk-e-${e.id}`}>{e.campaignCode}: {e.variantTitle}</h2>
              <p><Status status={e.status} /> {formatDay(e.startDate)} to {formatDay(e.endDate)}. {e.hypothesis}</p>
              <Picture id={`leasing-experiment-${e.id}`} data={experimentBarsPicture(e)} points={[]} onAsk={ask} />
              <Table empty="" columns={['Title', 'Words', 'Views', 'Forms']} rows={[['A', e.currentTitle ?? 'No published page', e.viewsA, e.leadsA], ['B', e.variantTitle, e.viewsB, e.leadsB]]} />
              <p className="muted">{e.note}</p>
              {e.status === 'DRAFT' && (e.mine
                ? <p className="muted">Waiting for someone else to start it.</p>
                : <Button icon={Play} disabled={write.isPending} onClick={() => write.mutate(() => api.stepExperiment(e.id, 'start'))}>Start</Button>)}
              {e.status === 'RUNNING' && <Button icon={CircleStop} variant="secondary" disabled={write.isPending} onClick={() => write.mutate(() => api.stepExperiment(e.id, 'end'))}>End</Button>}
            </Card>
          ))}
          <ExperimentForm d={d} write={write} />
        </>
      )}
    </Workspace>
  )
}

export function MarketingCalendarPage() {
  const ask = useHelpAboutPictures()
  return (
    <Workspace>
      {(d) => (
        <>
          <Picture id="leasing-marketing-calendar" data={campaignSpanPicture(d.campaigns, d.today)} points={[]} onAsk={ask} />
          {d.campaigns.map((c) => (
            <Block key={c.id} id={`mk-c-${c.id}`} title={`${c.name}, ${c.propertyName}`}>
              <p>{formatDay(c.startDate)} to {formatDay(c.endDate)}{c.termCode ? `, for ${words(c.termCode)}` : ''}.</p>
              {c.warnings.length === 0 ? <p className="muted">{c.endDate < d.today ? 'Ended.' : 'Nothing to flag.'}</p> : <ul>{c.warnings.map((w) => <li key={w}><Badge tone="warn">Look</Badge> {w}</li>)}</ul>}
            </Block>
          ))}
        </>
      )}
    </Workspace>
  )
}

export function MarketingReferralPage() {
  const ask = useHelpAboutPictures()
  return (
    <Workspace>
      {(d) => {
        const list = d.campaigns.filter((c) => c.channel === 'REFERRAL' || c.channel === 'UNIVERSITY')
        return (
          <>
            <p className="muted">Share the link or the code. A campus contact gets these public words only, never anything about a person. A QR image is not built.</p>
            {list.length === 0 && <p className="muted">No referral or university campaign yet.</p>}
            <Picture id="leasing-marketing-referral" data={campaignFormsPicture(list, 'Interest forms by link')} points={[]} onAsk={ask} />
            {list.map((c) => (
              <Block key={c.id} id={`mk-r-${c.id}`} title={c.name}>
                <p>{c.channelLabel}, {c.propertyName}. Code <strong>{c.code}</strong>.</p>
                <p><Link to={c.link}>{c.link}</Link></p>
                <p>{c.leads} {c.leads === 1 ? 'interest form' : 'interest forms'} with this code.</p>
              </Block>
            ))}
          </>
        )
      }}
    </Workspace>
  )
}

export function MarketingSpendPage() {
  const ask = useHelpAboutPictures()
  return (
    <Workspace>
      {(d) => (
        <Block id="mk-spend" title="Spend against plan">
          <Picture id="leasing-marketing-spend" data={spendBarsPicture(d.campaigns)} points={[]} onAsk={ask} />
          <Table empty="No campaign yet." columns={['Campaign', 'Budget', 'Planned to date', 'Spent', 'Pace', 'Loaded to', 'Missing months', 'Reported by the source', 'Forms here']}
            rows={d.campaigns.map((c) => [c.name, money(c.budget), money(c.plannedToDate), money(c.spent),
              <Badge key="p" tone={c.pacing === 'ON' ? 'good' : c.pacing === 'NO_DATA' ? 'neutral' : 'warn'}>{PACING_WORDS[c.pacing] ?? c.pacing}</Badge>,
              c.lastMonth ? formatDay(c.lastMonth).replace(/^\d+ /, '') : 'Nothing', c.missingMonths, c.platformLeads, c.leads])} />
          <p className="muted">Spend is a simulated monthly feed. The source's own lead count is not reconciled with leasing records and is usually higher than the forms received here.</p>
        </Block>
      )}
    </Workspace>
  )
}

function PackForm({ d, write }: { d: MarketingWorkspace; write: Write }) {
  const [start, setStart] = useState(`${d.today.slice(0, 4)}-01-01`)
  const [end, setEnd] = useState(d.today)
  return (
    <Block id="mk-new-pack" title="Draft a pack">
      <div className="form-flow">
        <Field label="From" type="date" max={d.today} value={start} onChange={(e) => setStart(e.target.value)} />
        <Field label="To" type="date" min={start} value={end} onChange={(e) => setEnd(e.target.value)} />
        <Button icon={FilePlus} disabled={write.isPending} onClick={() => write.mutate(() => api.draftPack(start, end))}>Draft</Button>
      </div>
    </Block>
  )
}

export function MarketingPackPage() {
  const ask = useHelpAboutPictures()
  return (
    <Workspace>
      {(d, write) => (
        <>
          {d.packs.map((p) => (
            <Card key={p.id} labelledBy={`mk-p-${p.id}`}>
              <h2 id={`mk-p-${p.id}`}>{formatDay(p.periodStart)} to {formatDay(p.periodEnd)}, version {p.versionNo}</h2>
              <p><Status status={p.status} /> By {p.createdBy}{p.approvedBy ? `, approved by ${p.approvedBy}` : ''}. Figures as of {formatDay(p.content.lastRefreshed)}.</p>
              <Picture id={`leasing-pack-${p.id}`} data={packBarsPicture(p)} points={[]} onAsk={ask} />
              <Table empty="No campaign ran in this period." columns={['Campaign', 'Property', 'Channel', 'Spent', 'Forms', 'Toured', 'Applied']}
                rows={p.content.rows.map((r) => [r.campaignCode, r.propertyName, r.channel, money(r.spent), r.leads, r.toured, r.applied])} />
              <p>Spend with no matching form: {money(p.content.unmatchedSpend)}. Forms with no known campaign: {p.content.unattributedLeads}.</p>
              <ul>{p.content.definitions.map((x) => <li key={x} className="muted">{x}</li>)}</ul>
              {p.status === 'DRAFT' && p.mine && <Button icon={Upload} disabled={write.isPending} onClick={() => write.mutate(() => api.stepPack(p.id, 'submit'))}>Send for sign-off</Button>}
              {p.status === 'SUBMITTED' && (p.mine
                ? <p className="muted">Waiting for someone else to approve it.</p>
                : <Button icon={Check} disabled={write.isPending} onClick={() => write.mutate(() => api.stepPack(p.id, 'approve'))}>Approve</Button>)}
            </Card>
          ))}
          <PackForm d={d} write={write} />
        </>
      )}
    </Workspace>
  )
}

export function MarketingQualityPage() {
  const ask = useHelpAboutPictures()
  return (
    <Workspace>
      {(d) => (
        <Block id="mk-quality" title="Lead quality by source">
          {qualityBarsPictures(d.quality).map((p, i) => <Picture key={p.title} id={`leasing-marketing-quality-${i}`} data={p} points={[]} onAsk={ask} />)}
          <Table empty="No interest form yet." columns={['Source', 'Forms', 'Contacted', 'Toured', 'Applied', 'Repeat forms']}
            rows={d.quality.map((q) => [
              <>{q.source} {q.tooFew && <Badge tone="neutral">Too few to compare</Badge>}</>, q.leads,
              `${q.reached} (${percent(q.reachedPercent)})`, `${q.toured} (${percent(q.touredPercent)})`, `${q.applied} (${percent(q.appliedPercent)})`, q.repeats,
            ])} />
          <p className="muted">
            {d.sourceCoveragePercent == null ? '' : `${percent(d.sourceCoveragePercent)} of forms have a known campaign. `}
            These are outcomes of groups of forms. No person is scored.
          </p>
        </Block>
      )}
    </Workspace>
  )
}

function Reply({ id, write }: { id: string; write: Write }) {
  const [reply, setReply] = useState('')
  return (
    <div className="form-flow">
      <Field label="Your reply" maxLength={500} value={reply} onChange={(e) => setReply(e.target.value)} />
      <Button icon={Save} disabled={write.isPending || !reply.trim()} onClick={() => write.mutate(() => api.replyFeedback(id, reply), { onSuccess: () => setReply('') })}>Save reply</Button>
    </div>
  )
}

export function MarketingReputationPage() {
  const ask = useHelpAboutPictures()
  return (
    <Workspace>
      {(d, write) => (
        <>
          <Block id="mk-themes" title="Themes">
            <Picture id="leasing-marketing-themes" data={themeBarsPicture(d.themes)} points={[]} onAsk={ask} />
            <Picture id="leasing-marketing-ratings" data={ratingDotsPicture(d.feedback)} points={[]} onAsk={ask} />
            <Table empty="No review or survey theme." columns={['Theme', 'Comments', 'Rated 2 or less']} rows={d.themes.map((t) => [t.label, t.count, t.lowRatings])} />
            <p className="muted">Fictional, seeded comments. A reply is written by a person, recorded here and never sent.</p>
          </Block>
          <ul className="family-tasks">
            {d.feedback.map((f) => (
              <li key={f.id} id={feedbackRowId(f.id)} className="family-task">
                <div>
                  <strong>{f.themeLabel}</strong> <Badge tone={f.rating <= 2 ? 'warn' : 'neutral'}>{f.rating} of 5</Badge>
                  <p>{f.comment}</p>
                  <p className="muted">{f.propertyName}. {words(f.source)}, {formatDay(f.receivedOn)}.</p>
                  {f.reply ? <p>Reply by {f.repliedBy}: {f.reply}</p> : <Reply id={f.id} write={write} />}
                </div>
              </li>
            ))}
          </ul>
        </>
      )}
    </Workspace>
  )
}

export function MarketingPreferencesPage() {
  const ask = useHelpAboutPictures()
  return (
    <Workspace>
      {(d, write) => (
        <>
          <p>{d.preferenceRule}</p>
          {d.audiences.map((a) => (
            <Block key={a.campaignId} id={`mk-a-${a.campaignId}`} title={a.campaignCode}>
              <Picture id={`leasing-audience-${a.campaignId}`} data={audienceSplitPicture(a)} points={[]} onAsk={ask} />
              <Table empty="" columns={['People with a form', 'No marketing consent', 'At the limit', 'Can be sent']} rows={[[a.people, a.noConsent, a.atLimit, a.eligible]]} />
              <Button icon={Send} disabled={write.isPending || a.eligible === 0} onClick={() => write.mutate(() => api.sendPromotion(a.campaignId))}>Record a send to {a.eligible}</Button>
              <p className="muted">Simulated: nothing is sent.</p>
            </Block>
          ))}
          <Block id="mk-sends" title="Recorded sends">
            <Table empty="Nothing has been recorded." columns={['Campaign', 'Day', 'People']} rows={d.sends.map((s) => [s.campaignCode, formatDay(s.sentOn), s.recipients])} />
          </Block>
        </>
      )}
    </Workspace>
  )
}
