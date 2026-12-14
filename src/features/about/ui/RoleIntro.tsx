import { useState } from 'react'
import { PersonaIntroBody } from '../../../shared/persona/PersonaIntroBody'
import { INTRO_FOR_ACCOUNT, personaIntroFor } from '../../../shared/persona/personaIntros'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { BookOpen } from '../../../shared/ui/icons'
import { TryAs } from './TryAs'

/** Opens the first-sign-in introduction for a demonstration account. Reading it marks nothing as seen and signs nobody in. */
export function RoleIntro({ username }: { username: string }) {
  const [open, setOpen] = useState(false)
  const intro = personaIntroFor(INTRO_FOR_ACCOUNT[username])
  if (!intro) return null
  return (
    <>
      <Button icon={BookOpen} variant="secondary" className="mk-try" onClick={() => setOpen(true)}>Read the introduction</Button>
      {open && (
        <Dialog title={intro.name} subtext={intro.subtext} icon={BookOpen} onClose={() => setOpen(false)}>
          <div className="page persona">
            <PersonaIntroBody intro={intro} action={<TryAs username={username} />} />
          </div>
        </Dialog>
      )}
    </>
  )
}
