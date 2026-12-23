import { appBase } from '../domain/apps'
import { useNavigate } from 'react-router'
import { PRODUCTS } from '../../../shared/product/product'
import { useQueryClient } from '@tanstack/react-query'
import { Card } from '../../../shared/ui/Card'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { ArrowLeft, BookOpen, CircleUser, ListChecks, LogIn, LogOut, Settings, Users } from '../../../shared/ui/icons'
import { LinkList } from '../../../shared/ui/LinkList'
import { tipKey } from '../../../domain/constituentApps/tipKey'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useConstituent } from '../hooks/constituentContext'
import { choosePersona, previewKey } from '../../../shared/constituent/personaChoice'
import { authProvider } from '../../../shared/auth/instance'
import { ConnectAgreements } from './ConnectAgreements'
import { pagesOf } from '../../../shared/ui/onDemand'

// Each is for one relationship, so it loads only for that one, and shows nothing while it does.
const CrewCompany = pagesOf(() => import('./CrewCompany'), null)('CrewCompany')
const FamilyNotifications = pagesOf(() => import('./FamilyNotifications'), null)('FamilyNotifications')
const LeasingGroupEnquiryCard = pagesOf(() => import('./LeasingGroupEnquiry'), null)('LeasingGroupEnquiryCard')
const leasingProspect = pagesOf(() => import('./LeasingProspect'), null)
const LeasingVerifyCard = leasingProspect('LeasingVerifyCard')
const LeasingPreferencesCard = leasingProspect('LeasingPreferencesCard')

/** Me: the relationship in plain words, the page's plan, display settings and the account controls (sign in as someone else, sign out). */
export default function ConstituentMe() {
  const { app, profile, signedIn, preview, me: server } = useConstituent()
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const product = PRODUCTS[app.id]
  const me = app.tabs.find((t) => t.key === 'me')!
  const meBlurb = app.id === 'leasing' && !['visitor', 'verified', 'applicant'].includes(profile.code) ? 'Your role and settings.' : me.blurb
  const leave = async () => {
    if (signedIn) { await authProvider.signOut(); queryClient.clear() }
    if (preview) choosePersona(app.base ? previewKey(app.id) : app.id, null)
    void navigate(signedIn || preview ? PRODUCTS[app.id].signInPath : '/')
  }
  return (
    <>
      <PageHeader title="Me" subtext={meBlurb} icon={CircleUser} tipId={tipKey(app, profile.code, 'me', 'me')} />
      <div className="page">
        <Card labelledBy="cs-me-h">
          <h2 id="cs-me-h">{app.relationshipHeading}: {profile.name}</h2>
          <p>{profile.story}</p>
          {server?.relationship.organizationName && <p>Organization: {server.relationship.organizationName}</p>}
          {server?.relationship.propertyName && <p>Property: {server.relationship.propertyName}</p>}
          <h3>What this includes</h3>
          <ul>{profile.includes.map((x) => <li key={x}>{x}</li>)}</ul>
          <h3>What it does not include</h3>
          <ul>{profile.excludes.map((x) => <li key={x}>{x}</li>)}</ul>
        </Card>
        {app.id === 'family' && signedIn && (profile.code === 'guarantor' || profile.code === 'payer' || profile.code === 'emergency') && <FamilyNotifications />}
        {app.id === 'crew' && signedIn && <CrewCompany />}
        {app.id === 'connect' && signedIn && <ConnectAgreements />}
        {app.id === 'leasing' && signedIn && (profile.code === 'verified' || profile.code === 'applicant') && <><LeasingVerifyCard /><LeasingPreferencesCard /><LeasingGroupEnquiryCard /></>}
        <Banner kind="info" title={signedIn ? 'Signed in' : preview ? 'Preview' : 'Visitor'}><p>{preview ? `You are looking around as ${profile.name}. There are no accounts yet; sign out to try another persona.` : signedIn ? `You are signed in as ${profile.name}. Which pages you see follows your relationship. Sign in as someone else to see the difference.` : `You are browsing as ${profile.name}. Sign in to save choices.`}</p></Banner>
        <div className="button-stack">
          <Button variant="primary" icon={LogOut} onClick={() => void leave()}>{signedIn || preview ? 'Sign out' : 'Leave'}</Button>
          <hr className="button-stack__rule" />
        </div>
        <LinkList listKey={`${app.id}-me`} label="Your pages" items={[
          { code: 'intro', to: `${appBase(app)}/welcome`, label: 'My introduction', icon: BookOpen, text: 'What this app is for and what your relationship lets you do.' },
          { code: 'sections', to: `${appBase(app)}/me/sections`, label: 'All sections', icon: ListChecks, text: 'Every page you can open, and whether it works yet.' },
          { code: 'settings', to: `${appBase(app)}/me/settings`, label: 'Display settings', icon: Settings, text: 'Text size, colours and motion on this device.' },
          { code: 'sign-in', to: product.signInPath, label: signedIn || preview ? 'Sign in as someone else' : 'Sign in', icon: app.publicEntry ? LogIn : Users, text: 'Try another demonstration relationship.' },
          { code: 'apps', to: '/', label: 'Choose another app', icon: ArrowLeft, text: 'Go back to the list of Campus apps.' },
        ]} />
      </div>
    </>
  )
}
