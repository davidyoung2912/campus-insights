import { pagesOf } from '../../../shared/ui/onDemand'

/** An About site's pages, each module downloaded when first shown (docs/bundle-size-plan.md, BS3): the frame and menu stay while the words arrive. Module level only. */
export const sitePagesOf = <M,>(load: () => Promise<M>) => pagesOf(load, <p className="mk-wrap mk-band" role="status">Loading page</p>)
