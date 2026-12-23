// Written by scripts/gen-about-tools.mjs. Do not edit.
import type { ProductId } from '../../../../shared/product/product'

/** Different tools each app's drawer can offer, across all the people who use it. */
export const TOOL_COUNTS: Readonly<Record<ProductId, number>> = {"insights":335,"living":82,"family":37,"leasing":58,"crew":10,"connect":10,"capital":3,"projects":3,"talent":3,"marketplace":3,"safety":3}
/** Different tools across the whole suite (a tool two apps share counts once). */
export const TOOL_TOTAL = 488
