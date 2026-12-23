import { useId, useState } from 'react'
import { isApiError } from '../../../shared/api/errors'
import type { ChoresData, HouseholdAgreementData, HouseholdData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Check, Play, Save, Send, Users } from '../../../shared/ui/icons'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { agreementRingPicture, choreRingPicture, choreRowId, choreTilesPicture, introTilesPicture, personRowId, pointAt, roommateRowId } from '../domain/residentLaterPictures'
import { AGREEMENT_LABELS, AGREEMENT_TONES, agreementLine, choreLine, INTRO_MAX, introProblem, notSharedLine, toggleInterest } from '../domain/community'
import { useAgreement, useChores, useConfirmAgreement, useDemoConfirmAgreement, useHousehold, useMarkChoreDone, useProposeAgreement, useSaveSharing } from '../hooks/useHousehold'
import { LivePage, type LiveProps } from './LivePage'

const SUBTEXT: Readonly<Record<string, string>> = {
  introductions: 'Meet the people you will share a home with',
  agreement: 'How your household will live together',
  chores: 'Whose turn it is this week',
}

const problemOf = (e: unknown) => (e ? (isApiError(e) ? e.message : 'That did not go through. Nothing was changed.') : '')

function Interests({ labels, codes }: { labels: Readonly<Record<string, string>>; codes: readonly string[] }) {
  if (codes.length === 0) return null
  return <p className="muted">{codes.map((c) => labels[c] ?? c).join(', ')}</p>
}

function SharingForm({ d, busy, onSave }: { d: HouseholdData; busy: boolean; onSave: (x: { shared: boolean; intro: string; interests: string[] }) => void }) {
  const id = useId()
  const [shared, setShared] = useState(d.mine.shared)
  const [intro, setIntro] = useState(d.mine.intro)
  const [interests, setInterests] = useState<string[]>([...d.mine.interests])
  const [touched, setTouched] = useState(false)
  const problem = introProblem(intro)
  return (
    <form className="stack" noValidate onSubmit={(e) => { e.preventDefault(); setTouched(true); if (!problem) onSave({ shared, intro: intro.trim(), interests }) }}>
      <label className="check"><input type="checkbox" checked={shared} onChange={(e) => setShared(e.target.checked)} /> Show my first name, intro and interests to my roommates</label>
      <div className="field">
        <div className="field__top"><label htmlFor={`${id}-i`}>A short intro</label></div>
        <textarea id={`${id}-i`} className="field__input" rows={3} maxLength={INTRO_MAX + 40} value={intro} aria-invalid={touched && problem ? true : undefined} aria-describedby={`${id}-e`} onChange={(e) => setIntro(e.target.value)} />
        <p id={`${id}-e`} className="field__error" role={touched && problem ? 'alert' : undefined}>{touched && problem ? problem : `${intro.trim().length} of ${INTRO_MAX} characters`}</p>
      </div>
      <fieldset className="field">
        <legend>Interests (up to {d.maxInterests})</legend>
        <div className="row">
          {d.interests.map((i) => (
            <label key={i.code} className="check"><input type="checkbox" checked={interests.includes(i.code)} onChange={() => setInterests(toggleInterest(interests, i.code))} /> {i.label}</label>
          ))}
        </div>
      </fieldset>
      <div className="row"><Button icon={Save} type="submit" disabled={busy}>Save what I share</Button></div>
    </form>
  )
}

function Introductions({ d, busy, onSave }: { d: HouseholdData; busy: boolean; onSave: (x: { shared: boolean; intro: string; interests: string[] }) => void }) {
  const labels = Object.fromEntries(d.interests.map((i) => [i.code, i.label]))
  const ask = useHelpAboutPictures()
  if (!d.hasHousehold) return <Banner kind="info" title="No household yet"><p>No roommates are recorded for you yet. When they are, you will meet them here.</p></Banner>
  return (
    <>
      <Banner kind="info" title="You choose what is shown"><p>{d.note}</p></Banner>
      <Picture id="living-intro-tiles" data={introTilesPicture(d)} points={[]} onAsk={ask} />
      <Card labelledBy="lv-rm-h">
        <h2 id="lv-rm-h">Your roommates</h2>
        {d.roommates.length === 0 ? <p>No roommate has shared an introduction yet.</p> : (
          <ul className="living-checks">
            {d.roommates.map((r) => (
              <li key={r.firstName} id={roommateRowId(r.firstName)} className="living-check">
                <div className="living-check__head"><Users aria-hidden="true" focusable="false" className="btn__icon" /><strong>{r.firstName}</strong></div>
                {r.intro && <p>{r.intro}</p>}
                <Interests labels={labels} codes={r.interests} />
              </li>
            ))}
          </ul>
        )}
        {d.notShared > 0 && <p className="muted">{notSharedLine(d.notShared)}</p>}
      </Card>
      <Card labelledBy="lv-me-h">
        <h2 id="lv-me-h">What you share</h2>
        <SharingForm key={`${d.mine.shared}|${d.mine.intro}|${d.mine.interests.join()}`} d={d} busy={busy} onSave={onSave} />
      </Card>
    </>
  )
}

function AgreementForm({ a, busy, onPropose }: { a: HouseholdAgreementData; busy: boolean; onPropose: (choices: { topic: string; option: string }[]) => void }) {
  const id = useId()
  const [pick, setPick] = useState<Record<string, string>>(() => Object.fromEntries(a.choices.map((c) => [c.topic, c.option])))
  const ready = a.topics.every((t) => pick[t.code])
  return (
    <form className="stack" noValidate onSubmit={(e) => { e.preventDefault(); if (ready) onPropose(a.topics.map((t) => ({ topic: t.code, option: pick[t.code]! }))) }}>
      {a.topics.map((t) => (
        <div className="field" key={t.code}>
          <div className="field__top"><label htmlFor={`${id}-${t.code}`}>{t.label}</label></div>
          <select id={`${id}-${t.code}`} className="field__input" value={pick[t.code] ?? ''} onChange={(e) => setPick({ ...pick, [t.code]: e.target.value })}>
            <option value="">Choose one</option>
            {t.options.map((o) => <option key={o.code} value={o.code}>{o.label}</option>)}
          </select>
        </div>
      ))}
      <div className="row"><Button icon={Send} type="submit" disabled={busy || !ready}>{a.version == null ? 'Propose this agreement' : 'Propose a change'}</Button></div>
      {a.version != null && <p className="muted">A change is a new version, and everyone is asked to confirm it again.</p>}
    </form>
  )
}

function Agreement({ a, busy, onPropose, onConfirm, onDemo }: { a: HouseholdAgreementData; busy: boolean; onPropose: (c: { topic: string; option: string }[]) => void; onConfirm: () => void; onDemo: () => void }) {
  const ask = useHelpAboutPictures()
  if (!a.hasHousehold) return <Banner kind="info" title="No household yet"><p>No roommates are recorded for you yet.</p></Banner>
  const ring = agreementRingPicture(a)
  return (
    <>
      <Banner kind="info" title="Your household's own understanding"><p>{a.note}</p></Banner>
      <Picture id="living-agreement-ring" data={ring} points={pointAt(ring, 'later', (m) => `Still to confirm: ${m.label}.`)} onAsk={ask} />
      <Card labelledBy="lv-ag-h">
        <div className="living-check__head"><h2 id="lv-ag-h">Where it stands</h2><span className={`badge badge--${AGREEMENT_TONES[a.status] ?? 'neutral'}`}>{AGREEMENT_LABELS[a.status] ?? a.status}</span></div>
        <p>{agreementLine(a)}</p>
        {a.choices.length > 0 && <ul className="living-checks">{a.choices.map((c) => <li key={c.topic} className="living-check"><strong>{c.topicLabel}</strong><p>{c.optionLabel}</p></li>)}</ul>}
        <ul className="living-checks">
          {a.people.map((p) => <li key={p.name} id={personRowId(p.name)} className="living-check"><div className="living-check__head"><strong>{p.name}</strong><span className={`badge badge--${p.confirmed ? 'good' : 'neutral'}`}>{p.confirmed ? 'Confirmed' : 'Not yet'}</span></div></li>)}
        </ul>
        <div className="row">
          {a.canConfirm && <Button icon={Check} disabled={busy} onClick={onConfirm}>Confirm this version</Button>}
          {a.canDemoConfirm && <Button icon={Play} variant="tertiary" disabled={busy} onClick={onDemo}>Demonstration: roommates confirm</Button>}
        </div>
      </Card>
      <Card labelledBy="lv-agn-h">
        <h2 id="lv-agn-h">{a.version == null ? 'Write it together' : 'Suggest a change'}</h2>
        <AgreementForm key={a.version ?? 0} a={a} busy={busy} onPropose={onPropose} />
      </Card>
    </>
  )
}

function Chores({ c, busy, onDone }: { c: ChoresData; busy: boolean; onDone: (code: string) => void }) {
  const ask = useHelpAboutPictures()
  if (!c.hasHousehold) return <Banner kind="info" title="No household yet"><p>No roommates are recorded for you yet.</p></Banner>
  const tiles = choreTilesPicture(c)
  return (
    <>
      <Banner kind="info" title="How the rota works"><p>{c.note}</p></Banner>
      <Picture id="living-chore-ring" data={choreRingPicture(c)} points={[]} onAsk={ask} />
      <Picture id="living-chore-tiles" data={tiles} points={pointAt(tiles, 'current', (m) => `Yours this week: ${m.label}.`)} onAsk={ask} />
      <Card labelledBy="lv-ch-h">
        <h2 id="lv-ch-h">Week of {c.weekStart}</h2>
        <ul className="living-checks">
          {c.chores.map((x) => (
            <li key={x.code} id={choreRowId(x.code)} className="living-check">
              <div className="living-check__head"><strong>{x.label}</strong><span className={`badge badge--${x.done ? 'good' : x.mine ? 'watch' : 'neutral'}`}>{x.done ? 'Done' : x.mine ? 'Yours' : 'Not yet'}</span></div>
              <p>{choreLine(x.assignee, x.mine, x.done)}</p>
              {x.mine && !x.done && <div className="row"><Button icon={Check} variant="secondary" disabled={busy} onClick={() => onDone(x.code)}>I did this</Button></div>}
            </li>
          ))}
        </ul>
      </Card>
    </>
  )
}

/** Roommate introductions, the household agreement and the chore rota (CL10). Each page reads its own answer; the server decides every limit and every turn. */
export default function LivingHousehold({ tab, page }: LiveProps) {
  const subtext = SUBTEXT[page.key] ?? ''
  const hh = useHousehold(), save = useSaveSharing()
  const ag = useAgreement(), propose = useProposeAgreement(), confirm = useConfirmAgreement(), demo = useDemoConfirmAgreement()
  const ch = useChores(), done = useMarkChoreDone()
  const q = page.key === 'introductions' ? hh : page.key === 'agreement' ? ag : ch
  if (q.status === 'pending') return <LivePage tab={tab} page={page} subtext={subtext}><PageLoading label="Loading" /></LivePage>
  if (q.status === 'error' || !q.data) return <LivePage tab={tab} page={page} subtext={subtext}><Banner kind="warning" title="This page could not load"><p>Nothing was changed. Try again in a moment.</p></Banner></LivePage>
  const problem = problemOf(page.key === 'introductions' ? save.error : page.key === 'agreement' ? (propose.error ?? confirm.error ?? demo.error) : done.error)
  return (
    <LivePage tab={tab} page={page} subtext={subtext}>
      {problem && <div role="alert"><Banner kind="warning" title="Not saved"><p>{problem}</p></Banner></div>}
      {page.key === 'introductions' && <Introductions d={hh.data!} busy={save.isPending} onSave={(x) => save.mutate(x)} />}
      {page.key === 'agreement' && <Agreement a={ag.data!} busy={propose.isPending || confirm.isPending || demo.isPending} onPropose={(choices) => propose.mutate({ choices })} onConfirm={() => confirm.mutate(undefined)} onDemo={() => demo.mutate(undefined)} />}
      {page.key === 'chores' && <Chores c={ch.data!} busy={done.isPending} onDone={(code) => done.mutate(code)} />}
    </LivePage>
  )
}
