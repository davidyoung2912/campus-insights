import { SiteNav } from '../../ui/SiteNav'
import { SUITE_LEDE, SUITE_NAME, SUITE_SITE, SUITE_TAGLINE } from '../domain/content'
import { SUITE_ICONS } from './suiteIcons'

/** The choose-your-app page's head: the suite's name and line, then the same page links and technical row as the Campus One About site. */
export default function SuiteHeader() {
  return (
    <header className="suite-head">
      <div className="suite-head__title">
        <img className="suite-head__logo" src={SUITE_SITE.brandLogo?.logo} alt="" width={96} height={96} />
        <h1 className="suite-head__name"><span className="suite-head__campus">Campus</span> {SUITE_NAME.replace('Campus ', '')}</h1>
      </div>
      <p className="suite-head__tag">{SUITE_TAGLINE.toUpperCase()}</p>
      <p className="suite-head__lede">{SUITE_LEDE}</p>
      <div className="mk suite-head__bar">
        <SiteNav site={SUITE_SITE} icons={SUITE_ICONS} label="Campus One" className="mk-nav mk-nav--static" />
      </div>
    </header>
  )
}
