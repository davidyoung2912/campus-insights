import { useNavigate } from 'react-router'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { ConstituentMeData, Envelope } from '../../../shared/api/types'
import { authProvider } from '../../../shared/auth/instance'
import { PRODUCTS } from '../../../shared/product/product'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { LogOut, RotateCcw } from '../../../shared/ui/icons'
import { Splash } from '../../../shared/ui/Splash'
import { profileFromServer, type AppDef } from '../domain/apps'
import { ConstituentContext } from '../hooks/constituentContext'
import { ConstituentShell } from '../shell/ConstituentShell'

/** Loads the signed-in person's own relationship (`GET /<app>/me`) and draws the frame for it. It mounts only for an account of this app, so it is gone at sign-out. */
export function SignedInFrame({ app, userId, load }: { app: AppDef; userId: string; load: (signal?: AbortSignal) => Promise<Envelope<ConstituentMeData>> }) {
  const queryClient = useQueryClient()
  const me = useQuery({ queryKey: queryKeys.constituent({ userId, persona: null }, app.id), queryFn: ({ signal }) => load(signal) })
  const navigate = useNavigate()
  const signOut = async () => { await authProvider.signOut(); queryClient.clear(); void navigate(PRODUCTS[app.id].signInPath) }
  if (me.status === 'pending') return <Splash label={`Opening ${PRODUCTS[app.id].name}`} product={app.id} />
  const data = me.data?.data
  const profile = data ? profileFromServer(app, data.relationship.code, data.tabs, data.pageAccess) : undefined
  if (!data || !profile) {
    return (
      <main className="page" id="main" tabIndex={-1}>
        <Banner kind="warning" title="Your account could not load" action={<><Button icon={RotateCcw} variant="secondary" onClick={() => void me.refetch()}>Try again</Button> <Button icon={LogOut} variant="secondary" onClick={() => void signOut()}>Sign out</Button></>}>
          <p>{data ? 'This relationship is not set up in the app yet.' : 'The server could not be reached. Try again in a moment.'}</p>
        </Banner>
      </main>
    )
  }
  return (
    <ConstituentContext.Provider value={{ app, profile, signedIn: true, me: data }}>
      <ConstituentShell />
    </ConstituentContext.Provider>
  )
}
