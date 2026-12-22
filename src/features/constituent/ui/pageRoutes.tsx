import { Route } from 'react-router'
import { NotFound } from '../../../shared/ui/NotFound'
import ConstituentHome from './ConstituentHome'
import { ConstituentIntroGate } from './ConstituentIntroGate'
import ConstituentMe from './ConstituentMe'
import ConstituentSections from './ConstituentSections'
import ConstituentSettings from './ConstituentSettings'
import ConstituentTabPage from './ConstituentTabPage'
import ConstituentWelcome from './ConstituentWelcome'

/** The pages every frame draws, relative to the app's base address. */
export const PAGE_ROUTES = (
  <>
    <Route index element={<ConstituentIntroGate><ConstituentHome /></ConstituentIntroGate>} />
    <Route path="welcome" element={<ConstituentWelcome />} />
    <Route path="me" element={<ConstituentMe />} />
    <Route path="me/settings" element={<ConstituentSettings />} />
    <Route path="me/sections" element={<ConstituentSections />} />
    <Route path=":tab" element={<ConstituentTabPage />} />
    <Route path=":tab/:page" element={<ConstituentTabPage />} />
    <Route path="*" element={<NotFound />} />
  </>
)
