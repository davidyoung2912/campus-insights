import { Link } from 'react-router'
import { LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Companion } from '../../../shared/ui/Companion'
import { House, ListChecks } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { landingOf, phaseLine, phaseTabs } from '../domain/livingNav'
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
  if (!me) return null
  const { profile, stage } = me
  const next = stage.nextStageCode ? STAGE_LABELS[stage.nextStageCode] : undefined
  return (
    <>
      <PageHeader title={`Hi, ${profile.firstName}`} subtext="Your home, one phase at a time" icon={House} />
      <div className="page">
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
        <NeedsYou />
        <LivingConnect />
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
        <p className="row"><LinkButton icon={ListChecks} to="/living/me/sections" variant="secondary">All sections</LinkButton></p>
      </div>
    </>
  )
}
