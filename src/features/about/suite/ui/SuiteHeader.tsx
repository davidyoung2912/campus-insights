import { lazy, Suspense } from 'react'
import { SUITE_LEDE, SUITE_LOGO, SUITE_NAME, SUITE_TAGLINE } from '../domain/brand'

const SuiteNavBar = lazy(() => import('./SuiteNavBar'))

/** The choose-your-app page's head: the suite's name and line, then the page links. */
export default function SuiteHeader() {
  return (
    <header className="suite-head">
      <div className="suite-head__title">
        <img className="suite-head__logo" src={SUITE_LOGO} alt="" width={96} height={96} />
        <h1 className="suite-head__name"><span className="suite-head__campus">Campus</span> {SUITE_NAME.replace('Campus ', '')}</h1>
      </div>
      <p className="suite-head__tag">{SUITE_TAGLINE.toUpperCase()}</p>
      <p className="suite-head__lede">{SUITE_LEDE}</p>
      <Suspense fallback={<div className="suite-head__bar suite-head__bar--waiting" />}>
        <SuiteNavBar />
      </Suspense>
    </header>
  )
}
