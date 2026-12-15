import { Navigate, useLocation } from 'react-router'
import Launcher from '../features/launcher/ui/Launcher'
import SuiteHeader from '../features/about/suite/ui/SuiteHeader'
import { SignInScreen } from '../shared/ui/SignInScreen'
import { LivingSignIn } from './screens'
import { signedOutRoute } from './routes/productRoutes'

/** Every signed-out address except the About sites: the launcher, one of the two sign-in pages, or a redirect to the right start (see `signedOutRoute`). */
export function SignedOutPage() {
  const decision = signedOutRoute(useLocation().pathname)
  if (decision.kind === 'redirect') return <Navigate to={decision.to} replace />
  switch (decision.page) {
    case 'launcher': return <Launcher top={<SuiteHeader />} />
    case 'insights-sign-in': return <SignInScreen />
    case 'living-sign-in': return <LivingSignIn />
  }
}
