import { useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useNavigate } from 'react-router'
import { chosenState } from '../../../shared/auth/chosenAccount'
import { DEMO_ACCOUNTS } from '../../../shared/auth/demoAccounts'
import { authProvider } from '../../../shared/auth/instance'
import { useSession } from '../../../shared/auth/useSession'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { LogIn, LogOut } from '../../../shared/ui/icons'

/** Takes a visitor to the sign-in page with this persona ready. Someone already signed in is told they will be signed out first. */
export function TryAs({ username }: { username: string }) {
  const session = useSession()
  const name = DEMO_ACCOUNTS.find((a) => a.username === username)?.name
  if (!name) return null
  if (session) return <SwitchTo username={username} name={name} />
  return <LinkButton icon={LogIn} to="/sign-in" state={chosenState(username)} variant="secondary" className="mk-try">Try as {name}</LinkButton>
}

function SwitchTo({ username, name }: { username: string; name: string }) {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [busy, setBusy] = useState(false)
  const go = async () => {
    setBusy(true)
    await authProvider.signOut()
    queryClient.clear()
    void navigate('/sign-in', { state: chosenState(username) })
  }
  return <Button icon={LogOut} variant="secondary" className="mk-try" disabled={busy} onClick={() => void go()}>Sign out and try as {name}</Button>
}
