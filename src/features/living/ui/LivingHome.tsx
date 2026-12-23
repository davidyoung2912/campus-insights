import { IncidentStatusLines } from '../../../shared/coordination/ui/IncidentStatusLines'
import { Fragment, useState, type ReactNode } from 'react'
import { Link } from 'react-router'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Companion } from '../../../shared/ui/Companion'
import { House, ListChecks, Pin, Send, SlidersHorizontal } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { journeyPicture, journeyPoints, leaseSpanPicture } from '../domain/pictures'
import { askLine } from '../domain/newForResident'
import { allSections, HOME_ROUTE, landingOf, phaseLine, phaseTabs } from '../domain/livingNav'
import type { HomeBlockId } from '../domain/homeLayout'
import { useHomeLayout } from '../hooks/useHomeLayout'
import { HomeArrange } from './HomeArrange'
import { LivingIntroGate } from './LivingIntroGate'
import { LivingConnect } from './LivingConnect'
import { NeedsYou } from './NeedsYou'
import { PAGE_BLURBS, STAGE_LABELS, STAGE_POSE } from '../domain/livingCopy'
import { useLiving } from '../hooks/livingContext'
import { livingTabIcon } from '../shell/livingIcons'

/**
 * Home: a greeting from Hudson, the phase card and one card for each tab of the phase. Everything comes from `GET /living/me`; nothing is worked out in the browser
 * except the sentence under the phase name, from dates the server sent. The first time a phase is open on this device the resident is sent to its introduction first.
 */
export default function LivingHome() {
  return <LivingIntroGate><HomeBody /></LivingIntroGate>
}

function HomeBody() {
  const { me } = useLiving()
  const ask = useHelpAboutPictures()
  const { layout, save, reset } = useHomeLayout()
  const [arranging, setArranging] = useState(false)
  if (!me) return null
  const { profile, stage } = me
  const journey = journeyPicture(stage, profile, me.today)
  const next = stage.nextStageCode ? STAGE_LABELS[stage.nextStageCode] : undefined
  // Only pages that work can be pinned; a pin from an earlier phase is kept but not drawn until that page is back.
  const pages = allSections(me).flatMap((g) => g.items).filter((i) => i.status === 'LIVE' && i.route !== HOME_ROUTE)
  const pinned = layout.pins.flatMap((r) => pages.filter((p) => p.route === r))
  const blocks: Record<HomeBlockId, ReactNode> = {
    needs: <NeedsYou />,
    university: <LivingConnect />,
    pins: pinned.length > 0 && (
      <>
        <h2>Pinned</h2>
        <ul className="living-tiles">
          {pinned.map((p) => (
            <li key={p.route}>
              <Link to={p.route} className="card living-tile">
                <Pin aria-hidden="true" className="living-tile__icon" />
                <span className="living-tile__text"><strong>{p.label}</strong>{p.key && <span className="muted">{PAGE_BLURBS[p.key]}</span>}</span>
              </Link>
            </li>
          ))}
        </ul>
      </>
    ),
    phase: (
      <>
        <h2>In this phase</h2>
        <ul className="living-tiles">
          {phaseTabs(me.tabs).map((t) => {
            const Icon = livingTabIcon(t.key)
            const landing = landingOf(t)
            return (
              <li key={t.key}>
                <Link to={t.route} className="card living-tile">
                  <Icon aria-hidden="true" className="living-tile__icon" />
                  <span className="living-tile__text">
                    <strong>{t.label}</strong>
                    {landing && <span className="muted">{PAGE_BLURBS[landing.key] ?? landing.label}</span>}
                  </span>
                  {landing?.availability !== 'PREVIEW' && <span className={`badge badge--${landing?.availability === 'LIVE' ? 'good' : 'neutral'}`}>{landing?.availability === 'LIVE' ? 'Working' : 'Planned'}</span>}
                </Link>
              </li>
            )
          })}
        </ul>
      </>
    ),
  }
  return (
    <>
      <PageHeader title={`Hi, ${profile.firstName}`} subtext="Your home, one phase at a time" icon={House} />
      <div className="page">
        <IncidentStatusLines source="/living/incident-status" />
        <Card hero labelledBy="lv-phase-h">
          <div className="living-phase">
            <Companion pose={STAGE_POSE[stage.code] ?? 'wave'} size={120} />
            <div>
              <p className="muted">Your phase</p>
              <h2 id="lv-phase-h">{stage.label}</h2>
              <p>{stage.summary}</p>
              <p>{phaseLine(stage.code, profile)}</p>
              {next && <p className="muted">Next: {next}</p>}
            </div>
          </div>
        </Card>
        <Picture id="living-home-journey" data={journey} points={journeyPoints(journey)} onAsk={ask} headline />
        <Picture id="living-home-lease" data={leaseSpanPicture(profile, me.today)} points={[]} onAsk={ask} />
        <Card labelledBy="lv-new-h">
          <h2 id="lv-new-h">Ask the office</h2>
          <p>{askLine(stage.code)}</p>
          <p className="row"><LinkButton icon={Send} to="/living/me" variant="secondary">Send a request</LinkButton></p>
        </Card>
        {layout.order.filter((id) => !layout.hidden.includes(id)).map((id) => <Fragment key={id}>{blocks[id]}</Fragment>)}
        <p className="row">
          <Button icon={SlidersHorizontal} variant="secondary" aria-haspopup="dialog" onClick={() => setArranging(true)}>Arrange Home</Button>
          <LinkButton icon={ListChecks} to="/living/me/sections" variant="secondary">All sections</LinkButton>
        </p>
        {arranging && <HomeArrange layout={layout} pages={pages} onChange={save} onReset={reset} onClose={() => setArranging(false)} />}
      </div>
    </>
  )
}
