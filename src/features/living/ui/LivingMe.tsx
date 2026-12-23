import { useState } from 'react'
import { LivingAsks } from './LivingAsks'
import { useNavigate } from 'react-router'
import { useQueryClient } from '@tanstack/react-query'
import { advanceDemoPhase } from '../../../shared/api/livingEndpoints'
import { authProvider } from '../../../shared/auth/instance'
import { clearDeviceData } from '../../../shared/data/deviceStorage'
import { resetSettings } from '../../../shared/settings/store'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { LinkList } from '../../../shared/ui/LinkList'
import { Card } from '../../../shared/ui/Card'
import { ArrowRight, BookOpen, CircleHelp, CircleUser, FileText, ListChecks, LogOut, RotateCcw, Settings, ShieldCheck, Users } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { longDate, whenPhrase } from '../domain/livingNav'
import { STAGE_LABELS } from '../domain/livingCopy'
import { useLiving } from '../hooks/livingContext'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { journeyPicture, journeyPoints, leaseSpanPicture } from '../domain/pictures'

/** Me: the resident's details and lease dates, display settings, all sections, the demonstration controls and sign-out. */
export default function LivingMe() {
  const { me, apply } = useLiving()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const ask = useHelpAboutPictures()
  const [busy, setBusy] = useState(false)
  const [problem, setProblem] = useState('')
  const [wasReset, setWasReset] = useState(false)
  if (!me) return null
  const { profile, stage } = me
  const next = stage.nextStageCode ? STAGE_LABELS[stage.nextStageCode] : undefined
  const journey = journeyPicture(stage, profile, me.today)

  const signOut = async () => { await authProvider.signOut(); queryClient.clear(); void navigate('/living/sign-in') }
  const moveOn = async () => {
    setBusy(true)
    setProblem('')
    try {
      apply(await advanceDemoPhase())
      void navigate('/living')
    } catch {
      setProblem('The demonstration could not move you on. It may be switched off, or you may already be in the last phase. Nothing was changed.')
    } finally {
      setBusy(false)
    }
  }
  const resetDemo = () => { clearDeviceData(); resetSettings(); setWasReset(true) }

  return (
    <>
      <PageHeader title="Me" subtext="Your details and settings" icon={CircleUser} />
      <div className="page">
        <Card labelledBy="lv-me-h">
          <h2 id="lv-me-h">{profile.firstName}</h2>
          <p>{profile.propertyName}, unit {profile.unitCode}</p>
          <dl className="living-facts">
            <div><dt>Phase</dt><dd>{stage.label}</dd></div>
            <div><dt>Move-in</dt><dd>{longDate(profile.moveInDate)} ({whenPhrase(profile.daysToMoveIn)})</dd></div>
            <div><dt>Lease starts</dt><dd>{longDate(profile.leaseStart)}</dd></div>
            <div><dt>Lease ends</dt><dd>{longDate(profile.leaseEnd)} ({whenPhrase(profile.daysToLeaseEnd)})</dd></div>
          </dl>
        </Card>
        <Picture id="living-me-journey" data={journey} points={journeyPoints(journey)} onAsk={ask} />
        <Picture id="living-me-lease" data={leaseSpanPicture(profile, me.today)} points={[]} onAsk={ask} />
        {me.isDemo && (
          <Card labelledBy="lv-demo-h">
            <h2 id="lv-demo-h">Demonstration</h2>
            <p>This is a demonstration resident. You can move to the next lease phase to see how the tabs and pages change.</p>
            {me.demoControls && !next && <p className="muted">You are in the last phase.</p>}
            {!me.demoControls && <p className="muted">Moving between phases is switched off on this server.</p>}
            {problem && <Banner kind="warning" title="Not moved"><p>{problem}</p></Banner>}
            <div className="row">
              {me.demoControls && next && <Button icon={ArrowRight} disabled={busy} onClick={() => void moveOn()}>{busy ? 'Moving on…' : `Move to ${next}`}</Button>}
              <Button icon={RotateCcw} variant="secondary" onClick={resetDemo}>Reset Demonstration</Button>
            </div>
            <div role="status" aria-live="polite">{wasReset && <p>This device is back to its defaults, so each phase introduction will show again. Your lease on the server is unchanged.</p>}</div>
          </Card>
        )}
        <LivingAsks />
        <div className="button-stack">
          <Button variant="primary" icon={LogOut} onClick={() => void signOut()}>Sign out</Button>
          <hr className="button-stack__rule" />
        </div>
        <LinkList listKey="living-me" label="Your pages" items={[
          { code: 'intro', to: '/living/welcome', label: 'My phase introduction', icon: BookOpen, text: 'What this phase is for and what you can do in it.' },
          { code: 'sections', to: '/living/me/sections', label: 'All sections', icon: ListChecks, text: 'Every page you can open in this phase, and whether it works yet.' },
          { code: 'records', to: '/living/me/records', label: 'My records', icon: FileText, text: 'Your lease, confirmations, move-in record and repairs.' },
          { code: 'privacy', to: '/living/me/privacy', label: 'Privacy and my data', icon: ShieldCheck, text: 'What is kept, who sees it, and your copy as a file.' },
          { code: 'family', to: '/living/me/family', label: 'Family access', icon: Users, text: 'Invite a parent or move-in helper, choose what they see, and stop it.' },
          { code: 'words', to: '/living/me/words', label: 'Words we use', icon: CircleHelp, text: 'What the words in Campus Living mean.' },
          { code: 'settings', to: '/living/me/settings', label: 'Display settings', icon: Settings, text: 'Text size, colours and motion on this device.' },
        ]} />
      </div>
    </>
  )
}
