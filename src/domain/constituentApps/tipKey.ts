import { appBase, type AppDef } from './types'

/**
 * The tip id of a page drawn by the constituent frame: `<app address>/<tab>/<page>`. Preview personas share one address, so theirs is `preview/<persona>/<tab>/<page>`.
 */
export function tipKey(app: AppDef, profileCode: string, tab: string, page: string): string {
  const base = appBase(app).slice(1)
  return base.endsWith('/preview') ? `preview/${profileCode}/${tab}/${page}` : `${base}/${tab}/${page}`
}
