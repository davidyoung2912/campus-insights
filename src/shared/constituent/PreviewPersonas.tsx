import { useNavigate } from 'react-router'
import { previewPersonas } from '../../domain/constituentApps/preview/personas'
import { PersonaCard } from '../ui/PersonaCard'
import { AccountGroup } from '../ui/AccountGroup'
import type { ExpandedGroups } from '../hooks/useExpandedGroups'
import { choosePersona, previewKey } from './personaChoice'

/** The "more personas" list on a sign-in page: personas with no account yet, opened with one tap as a preview. */
export function PreviewPersonas({ app, groups }: { app: string; groups: ExpandedGroups }) {
  const navigate = useNavigate()
  const personas = previewPersonas(app)
  if (personas.length === 0) return null
  const enter = (code: string) => { groups.remember(); choosePersona(previewKey(app), code); void navigate(`/${app}/preview`) }
  return (
    <AccountGroup title="More Personas (Preview)" blurb="No account or password. Each opens its own menu of planned pages on this device." open={groups.isOpen('preview')} onToggle={() => groups.toggle('preview')}>
        {personas.map((p) => (
          <PersonaCard key={p.code} detailKey={`preview:${p.code}`} name={p.name} line={p.story} preview onSignIn={() => enter(p.code)}
            firstSteps={p.firstSteps} sees={p.includes} notSeen={p.excludes} />
        ))}
    </AccountGroup>
  )
}
