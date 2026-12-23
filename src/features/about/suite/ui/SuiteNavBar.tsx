import { SiteNav } from '../../ui/SiteNav'
import { SUITE_SITE } from '../domain/content'
import { SUITE_ICONS } from './suiteIcons'

/** The same page links and technical row as the Campus One About site. Loaded after the head above it, because it brings the site's words. */
export default function SuiteNavBar() {
  return (
    <div className="mk suite-head__bar">
      <SiteNav site={SUITE_SITE} icons={SUITE_ICONS} label="Campus One" className="mk-nav mk-nav--static" />
    </div>
  )
}
