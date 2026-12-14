import { useSession } from '../../../shared/auth/useSession'
import { LivingProvider } from '../hooks/LivingProvider'
import { LivingShell } from '../shell/LivingShell'
import '../../../styles/living.css'

/** The Campus Living app frame over the resident's own record. One lazy chunk, so Campus Insights users never download it. Mounted only for a resident session. */
export default function LivingRoot() {
  const session = useSession()
  if (!session) return null
  return (
    <LivingProvider key={session.user.userId} userId={session.user.userId}>
      <LivingShell />
    </LivingProvider>
  )
}
