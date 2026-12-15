import { useNavigate } from 'react-router'
import { useQueryClient } from '@tanstack/react-query'
import { Card } from '../../../shared/ui/Card'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { ArrowLeft, CircleUser, LogIn, LogOut, Users } from '../../../shared/ui/icons'
import { DisplayControls } from '../../../shared/ui/DisplayControls'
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
        <Card labelledBy="cs-display-h">
          <h2 id="cs-display-h">Display</h2>
          <DisplayControls />
        </Card>
        <Card labelledBy="cs-preview-h">
          <h2 id="cs-preview-h">{signedIn ? 'Your account' : 'Preview'}</h2>
          <Banner kind="info" title={signedIn ? 'Demonstration account' : 'Visitor'}><p>{signedIn ? `You are signed in as ${profile.name}, a fictional demonstration account. The server decides which pages it reaches; nothing is saved or sent from the placeholder pages. Sign in as someone else to see how the pages change with the relationship.` : `You are looking at this app as ${profile.name}. Nothing is signed in, saved or sent.`}</p></Banner>
          <p className="row">
            <LinkButton icon={app.publicEntry ? LogIn : Users} to={`/${app.id}/sign-in`} variant="secondary">{signedIn ? 'Sign in as someone else' : 'Sign in'}</LinkButton>
            <Button icon={LogOut} variant="secondary" onClick={() => void leave()}>{signedIn ? 'Sign out' : 'Leave'}</Button>
            <LinkButton icon={ArrowLeft} to="/" variant="tertiary">Choose another app</LinkButton>
          </p>
        </Card>
      </div>
    </>
  )
}
