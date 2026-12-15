import { useNavigate } from 'react-router'
import { useQueryClient } from '@tanstack/react-query'
import { Card } from '../../../shared/ui/Card'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { ArrowLeft, BookOpen, CircleUser, ListChecks, LogIn, LogOut, Settings, Users } from '../../../shared/ui/icons'
import { LinkList } from '../../../shared/ui/LinkList'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useConstituent } from '../hooks/constituentContext'
import { authProvider } from '../../../shared/auth/instance'
import { ConnectAgreements } from './ConnectAgreements'
import { CrewCompany } from './CrewCompany'
import { FamilyNotifications } from './FamilyNotifications'
import { LeasingVerifyCard } from './LeasingProspect'
import { PagePlan } from './PagePlan'

/** Me: the relationship in plain words, the page's plan, display settings and the account controls (sign in as someone else, sign out). */
export default function ConstituentMe() {
  const { app, profile, signedIn, me: server } = useConstituent()
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const me = app.tabs.find((t) => t.key === 'me')!
  const leave = async () => {
    if (signedIn) { await authProvider.signOut(); queryClient.clear() }
    void navigate('/')
  }
  return (
    <>
      <PageHeader title="Me" subtext={me.blurb} icon={CircleUser} />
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
        {app.id === 'family' && signedIn && <FamilyNotifications />}
        {app.id === 'crew' && signedIn && <CrewCompany />}
        {app.id === 'connect' && signedIn && <ConnectAgreements />}
        {app.id === 'leasing' && signedIn && <LeasingVerifyCard />}
        <PagePlan page={me.pages[0]!} />
        <Banner kind="info" title={signedIn ? 'Demonstration account' : 'Visitor'}><p>{signedIn ? `You are signed in as ${profile.name}, a fictional demonstration account. The server decides which pages it reaches. Sign in as someone else to see how the pages change with the relationship.` : `You are looking at this app as ${profile.name}. Nothing is signed in, saved or sent.`}</p></Banner>
        <div className="button-stack">
          <Button variant="primary" icon={LogOut} onClick={() => void leave()}>{signedIn ? 'Sign out' : 'Leave'}</Button>
          <hr className="button-stack__rule" />
        </div>
        <LinkList listKey={`${app.id}-me`} label="Your pages" items={[
          { code: 'intro', to: `/${app.id}/welcome`, label: 'My introduction', icon: BookOpen, text: 'What this app is for and what your relationship lets you do.' },
          { code: 'sections', to: `/${app.id}/me/sections`, label: 'All sections', icon: ListChecks, text: 'Every page you can open, and whether it works yet.' },
          { code: 'settings', to: `/${app.id}/me/settings`, label: 'Display settings', icon: Settings, text: 'Text size, colours and motion on this device.' },
          { code: 'sign-in', to: `/${app.id}/sign-in`, label: signedIn ? 'Sign in as someone else' : 'Sign in', icon: app.publicEntry ? LogIn : Users, text: 'Try another demonstration relationship.' },
          { code: 'apps', to: '/', label: 'Choose another app', icon: ArrowLeft, text: 'Go back to the list of Campus apps.' },
        ]} />
      </div>
    </>
  )
}
