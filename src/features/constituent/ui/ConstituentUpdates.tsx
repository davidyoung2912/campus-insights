import { Link } from 'react-router'
import { Card } from '../../../shared/ui/Card'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { canReachTab, pagesFor } from '../domain/apps'
import { applicantUpdates, connectUpdates, crewUpdates, familyUpdates, householdUpdates, partyUpdates, prospectUpdates, type Update } from '../domain/updates'
import { useConstituent } from '../hooks/constituentContext'
import { useConnectAgreements } from '../hooks/useConnectAgreements'
import { useCrewJobs } from '../hooks/useCrewJobs'
import { useFamilyTasks } from '../hooks/useFamilyTasks'
import { useApplicantWorkspace, usePartyWorkspace } from '../hooks/useLeasingApplication'
import { useLeasingProspect } from '../hooks/useLeasingProspect'
import { useHouseholdWorkspace } from '../hooks/useLivingHousehold'

interface Source { isPending: boolean; isError: boolean; updates: Update[] | undefined }

function UpdatesCard({ isPending, isError, updates }: Source) {
  return (
    <Card labelledBy="cs-updates-h">
      <h2 id="cs-updates-h">Updates</h2>
      {isPending && <PageLoading label="Loading your updates" />}
      {isError && <p className="muted">Your updates could not load. Your sections below still work.</p>}
      {updates?.length === 0 && <p className="muted">Nothing new. You are up to date.</p>}
      {updates && updates.length > 0 && (
        <ul className="item-list">
          {updates.map((u) => (
            <li className="item" key={u.key}>
              <p className="item__title">{u.route ? <Link to={u.route}>{u.title}</Link> : u.title}</p>
              <p className="item__meta"><span>{u.status}</span></p>
            </li>
          ))}
        </ul>
      )}
    </Card>
  )
}

// One component per source, so each calls only the read its own relationship is allowed.
function Family() {
  const q = useFamilyTasks(useConstituent().me?.relationship.id)
  return <UpdatesCard {...q} updates={q.data && familyUpdates(q.data.data.tasks)} />
}
function Crew() {
  const q = useCrewJobs(useConstituent().me?.relationship.id)
  return <UpdatesCard {...q} updates={q.data && crewUpdates(q.data.data.jobs)} />
}
function Connect() {
  const q = useConnectAgreements(useConstituent().me?.relationship.id)
  return <UpdatesCard {...q} updates={q.data && connectUpdates(q.data.data)} />
}
function Household() {
  const q = useHouseholdWorkspace()
  return <UpdatesCard {...q} updates={q.data && householdUpdates(q.data.data)} />
}
function Applicant() {
  const q = useApplicantWorkspace()
  return <UpdatesCard {...q} updates={q.data && applicantUpdates(q.data.data)} />
}
function Party() {
  const q = usePartyWorkspace()
  return <UpdatesCard {...q} updates={q.data && partyUpdates(q.data.data)} />
}
function Prospect() {
  const q = useLeasingProspect()
  return <UpdatesCard {...q} updates={q.data && prospectUpdates(q.data.data)} />
}

/** The Updates list on a signed-in constituent's Home (MYW-10). Staff apps have an inbox instead, and Campus Living residents have their own Updates page. */
export default function ConstituentUpdates() {
  const { app, profile, signedIn } = useConstituent()
  if (!signedIn) return null
  if (app.base === '/living/household') return <Household />
  if (app.id === 'crew') return canReachTab(profile, 'jobs') ? <Crew /> : null
  if (app.id === 'connect') return <Connect />
  if (app.id === 'family') {
    const documents = app.tabs.find((t) => t.key === 'documents')
    return documents && canReachTab(profile, 'documents') && pagesFor(profile, documents).some((p) => p.key === 'tasks') ? <Family /> : null
  }
  if (app.id === 'leasing') {
    if (profile.code === 'applicant') return <Applicant />
    if (profile.code === 'co_applicant' || profile.code === 'guarantor') return <Party />
    return !profile.team && canReachTab(profile, 'apply') ? <Prospect /> : null
  }
  return null
}
