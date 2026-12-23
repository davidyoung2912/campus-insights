import { useNavigate } from 'react-router'
import { HelperIntroCards } from '../../../shared/helper/HelperIntroCards'
import { markConstituentIntroSeen } from '../../../shared/welcome/constituentIntro'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { CircleHelp, Handshake, House, LayoutGrid, Rocket } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PRODUCTS } from '../../../shared/product/product'
import { appBase, pagesFor, tabsFor } from '../domain/apps'
import { canExplore, EXPLORE_QUESTIONS } from '../domain/explorers'
import { DataScopePromo } from '../../../shared/datascope/DataScopePromo'
import { IntroSections } from '../../../shared/persona/IntroSections'
import { WorkingTogether } from '../../../shared/persona/WorkingTogether'
import { PROFILE_TOGETHER, PROPOSED_COLLAB } from '../domain/introCollaboration'
import { useConstituent } from '../hooks/constituentContext'
import { constituentTabIcon } from '../shell/constituentIcons'
import { firstStepsFlow } from '../domain/homePictures'
import { Visual } from './Visual'
import welcomeLogo from '../../../assets/logos/welcome-logo.webp'

/**
 * The first-visit introduction for one app as one relationship: what the app is, who the person is in it, what that includes and leaves out, and where to go. Continuing
 * records it as seen on this device (never on a server) and opens Home. A preview, like everything else here, and it says so.
 */
export default function ConstituentWelcome() {
  const { app, profile, signedIn, preview } = useConstituent()
  const navigate = useNavigate()
  const product = PRODUCTS[app.id]
  const go = () => { markConstituentIntroSeen(app.id, profile.code); void navigate(appBase(app), { replace: true }) }
  const tabs = tabsFor(app, profile).filter((t) => t.key !== 'home' && t.key !== 'me')
  const exploring = canExplore(app.id, profile.code)
  const proposedScope = tabs.some((t) => pagesFor(profile, t).some((p) => p.key === 'datascope'))
  const together = PROFILE_TOGETHER[app.id + ':' + profile.code]
  return (
    <>
      <PageHeader title="Welcome" subtext={product.tagline.toLowerCase().replace(/^./, (c) => c.toUpperCase())} icon={House} />
      <div className="page persona">
        <Card hero>
          <div className="persona__hero">
            <div>
              <h2 id="cs-welcome-h">Welcome to {product.name}</h2>
              <p>{product.slogan} {product.closing}</p>
              <p>You are looking at it as <strong>{profile.name}</strong>: {profile.story.toLowerCase()}.</p>
              <p>{profile.welcome.intro}</p>
              <p className="muted">This is a demonstration: every person and figure is fictional.{preview ? ' The pages are placeholders until the functionality is added.' : ''}</p>
              <Button icon={House} onClick={go}>{signedIn || preview ? 'Go to my Home' : 'Start browsing'}</Button>
            </div>
            <img src={welcomeLogo} alt="" width={200} height={200} className="persona__art" />
          </div>
        </Card>
        {(exploring || proposedScope) && app.id !== 'family' && (
          <DataScopePromo to={product.aboutPath + '/datascope'} action={proposedScope ? 'See the idea' : 'See what DataScope does'}
            title={proposedScope ? 'Proposed for you: DataScope' : 'New for you: DataScope'}
            text={proposedScope ? 'Not built for this app yet. These are questions it could answer for you.' : 'Explore your own figures: start from a ready question, then turn the answer round. Look for “Explore your data” on Home.'}
            questions={EXPLORE_QUESTIONS[app.id]} />
        )}
        <IntroSections key={app.id + profile.code} sections={[
          { label: 'Getting Started', icon: Rocket, content: (<>
        <Visual id="welcome-steps" data={firstStepsFlow(profile)} />
        {profile.goals && profile.goals.length > 0 && (
          <Card labelledBy="cs-w-goals"><h2 id="cs-w-goals">What you are working towards</h2><ul>{profile.goals.map((x) => <li key={x}>{x}</li>)}</ul></Card>
        )}
        <Card labelledBy="cs-w-first"><h2 id="cs-w-first">Your first steps</h2><ol>{profile.welcome.firstSteps.map((x) => <li key={x}>{x}</li>)}</ol></Card>
          </>) },
          { label: 'What You Can Do', icon: LayoutGrid, content: (<>
        <div className="persona__pair">
          <Card labelledBy="cs-w-in"><h2 id="cs-w-in">What you can do</h2><ul>{profile.includes.map((x) => <li key={x}>{x}</li>)}</ul></Card>
          <Card labelledBy="cs-w-out"><h2 id="cs-w-out">What is kept out</h2><ul>{profile.excludes.map((x) => <li key={x}>{x}</li>)}</ul></Card>
        </div>
        {tabs.length > 0 && (
          <Card labelledBy="cs-w-where">
            <h2 id="cs-w-where">Where to look</h2>
            <ul>{tabs.map((t) => { const Icon = constituentTabIcon(app.id, t.key); return <li key={t.key}><Icon aria-hidden="true" className="btn__icon" /> <strong>{t.label}.</strong> {t.blurb}</li> })}</ul>
          </Card>
        )}
          </>) },
          ...(together ? [{ label: 'Working Together', icon: Handshake, content: <WorkingTogether rows={together} note={PROPOSED_COLLAB.has(app.id) ? 'Proposed: working together is not built in this app yet. This is how it would work.' : undefined} /> }] : []),
          { label: 'Help And Tools', icon: CircleHelp, content: (<>
        <HelperIntroCards appName={product.name} />
          </>) },
        ]} />
      </div>
    </>
  )
}
