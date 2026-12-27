import { useEffect } from 'react'
import * as am4core from '@amcharts/amcharts4/core'
import * as am4charts from '@amcharts/amcharts4/charts'
import s from './DashboardPie.module.scss'
import { rarityColors } from './dashboardColors'

export type RaritySlice = {
  rarity: number
  count: number
}

type DashboardRaritiesProps = {
  rows: RaritySlice[]
}

function DashboardRarities({ rows }: DashboardRaritiesProps) {
  useEffect(() => {
    if (rows.length === 0) return

    const chart = am4core.create('rarity-chart', am4charts.PieChart)
    chart.data = rows.map((row) => ({
      rarity: `Rarity ${row.rarity}`,
      count: row.count,
      color: rarityColors[row.rarity] ?? '#9aa4d0',
    }))
    chart.background.fill = am4core.color('#17193b')

    const series = chart.series.push(new am4charts.PieSeries())
    series.dataFields.value = 'count'
    series.dataFields.category = 'rarity'
    series.slices.template.propertyFields.fill = 'color'
    series.slices.template.stroke = am4core.color('#17193b')
    series.slices.template.strokeWidth = 2
    series.labels.template.fill = am4core.color('#e0e0e1')
    series.ticks.template.stroke = am4core.color('#e0e0e1')
    series.slices.template.tooltipText = '{category}: {value} characters'

    return () => {
      chart.dispose()
    }
  }, [rows])

  return (
    <section className={s.box} style={{ borderLeft: '3px solid #f4c95d' }}>
      <h2>Catalog rarity</h2>
      {rows.length === 0 ? (
        <p className={s.empty}>No characters yet.</p>
      ) : (
        <div id="rarity-chart" className={s.chart} />
      )}
    </section>
  )
}

export default DashboardRarities