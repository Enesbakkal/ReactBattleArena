import { useMemo } from 'react'
import SlicePieChart, { type PieSlice } from './SlicePieChart'
import { outcomeColors } from './dashboardColors'

export type OutcomeSlice = {
  outcome: string
  count: number
}

type DashboardOutcomesProps = {
  rows: OutcomeSlice[]
}

const outcomeLabels: Record<string, string> = {
  InitiatorWin: 'Initiator win',
  OpponentWin: 'Opponent win',
  Draw: 'Draw',
}

function DashboardOutcomes({ rows }: DashboardOutcomesProps) {
  const slices: PieSlice[] = useMemo(
    () =>
      rows.map((row) => ({
        category: outcomeLabels[row.outcome] ?? row.outcome,
        value: row.count,
        color: outcomeColors[row.outcome] ?? '#9aa4d0',
      })),
    [rows],
  )

  return (
    <SlicePieChart
      chartId="outcome-chart"
      title="Battle outcomes"
      rows={slices}
      emptyText="No battles yet."
      accent="#4ecdc4"
      tooltipText="{category}: {value}"
    />
  )
}

export default DashboardOutcomes