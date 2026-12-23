/** The DataScope shapes this feature reads, from the generated API types. */
import type { DataScopeDatasetData } from '../../../shared/api/types'

export type Dataset = DataScopeDatasetData
export type Dimension = Dataset['dimensions'][number]
export type Measure = Dataset['measures'][number]
