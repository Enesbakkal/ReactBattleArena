import { useMemo } from 'react'
import SlicePieChart, { type PieSlice } from './SlicePieChart'
import { rarityColors } from './dashboardColors'

export type RaritySlice = {
  rarity: number
  count: number
}

type DashboardRaritiesProps = {
  rows: RaritySlice[]
}

function DashboardRarities({ rows }: DashboardRaritiesProps) {
  const slices: PieSlice[] = useMemo(
    () =>
      rows.map((row) => ({
        category: `Rarity ${row.rarity}`,
        value: row.count,
        color: rarityColors[row.rarity] ?? '#9aa4d0',
      })),
    [rows],
  )

  return (
    <SlicePieChart
      chartId="rarity-chart"
      title="Catalog rarity"
      rows={slices}
      emptyText="No characters yet."
      accent="#f4c95d"
      tooltipText="{category}: {value} characters"
    />
  )
}

export default DashboardRarities