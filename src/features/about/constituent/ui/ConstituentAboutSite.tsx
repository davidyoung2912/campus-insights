import { Route, Routes } from 'react-router'
import { useProduct } from '../../../../shared/product/useProduct'
import type { ConstituentId } from '../../../../shared/product/product'
import { NotFound } from '../../../../shared/ui/NotFound'
import { House, type LucideIcon } from '../../../../shared/ui/icons'
import { SiteLayout } from '../../ui/SiteLayout'
import { constituentSite } from '../domain/content'
import { Overview } from './ConstituentPages'

const ICONS: Readonly<Record<string, LucideIcon>> = { '': House }

/** The About site of Campus Family, Crew, Leasing and Connect, mounted at /<app>/about/* inside each app's routes. The app comes from the address. It holds no API data. */
export default function ConstituentAboutSite() {
  const id = useProduct().id as ConstituentId
  const site = constituentSite(id)
  const home = site.pages[0]!
  return (
    <Routes>
      <Route index element={<SiteLayout page={home} site={site} icons={ICONS}><Overview id={id} page={home} /></SiteLayout>} />
      <Route path="*" element={<SiteLayout page={home} site={site} icons={ICONS}><NotFound /></SiteLayout>} />
    </Routes>
  )
}
