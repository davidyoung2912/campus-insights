/** The months of trend a dashboard draws. 24 lets a person read this year against last on the trend charts; the server allows only these two. */
export const TREND_WINDOWS = [12, 24] as const

/** The query override for a trend window: nothing for the default, so the default page shares its cache. */
export const trendOverride = (months: number): Record<string, string> => (months === 12 ? {} : { trendMonths: String(months) })
