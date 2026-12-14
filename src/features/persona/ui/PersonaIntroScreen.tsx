import { useMinimumDuration } from '../../../shared/hooks/useMinimumDuration'
import { useNavigate } from 'react-router'
import { markPersonaIntroSeen } from '../../../shared/welcome/personaIntro'
import { Button } from '../../../shared/ui/Button'
import { House } from '../../../shared/ui/icons'
import { NotFound } from '../../../shared/ui/NotFound'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { PersonaIntroBody } from '../../../shared/persona/PersonaIntroBody'
import { personaIntroFor } from '../../../shared/persona/personaIntros'

/**
 * The first-sign-in introduction for the active persona: who they are, what they are responsible for and aim for, what they need, and the features
 * that meet each need. Continuing marks it seen on this device, so the next
 * sign-in goes straight to Home until Reset Demonstration clears the flag. The words are data in `domain/personaIntros.ts`.
 */
export default function PersonaIntroScreen() {
  const { activePersona, status } = useWorkspace()
  const navigate = useNavigate()
  const loading = useMinimumDuration(!activePersona && status.workspace === 'pending')
  if (loading) return (
    <>
      <PageHeader title="Welcome" subtext="Getting your introduction ready" icon={House} />
      <PageLoading label="Loading your introduction" />
    </>
  )
  const intro = personaIntroFor(activePersona)
  if (!intro) return <NotFound />
  const proceed = () => {
    markPersonaIntroSeen(intro.code)
    void navigate('/', { replace: true })
  }
  return (
    <>
      <PageHeader title={intro.name} subtext={intro.subtext} icon={House} />
      <div className="page persona">
        <PersonaIntroBody intro={intro} action={<Button icon={House} onClick={proceed}>Go to my Home</Button>} />
        <div className="persona__go">
          <Button icon={House} onClick={proceed}>Go to my Home</Button>
        </div>
      </div>
    </>
  )
}
