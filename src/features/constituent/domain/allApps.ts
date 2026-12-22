import { EXTENDED_APPS } from '../../../domain/constituentApps'
import type { AppId } from '../../../shared/product/product'
import { APPS, type AppDef } from './apps'

/** Every app drawn by the constituent frame: the four with accounts and the five proposed. */
export const ALL_APPS: Readonly<Record<AppId, AppDef>> = { ...APPS, ...EXTENDED_APPS }
