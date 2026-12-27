import { useEffect } from 'react'
import * as am4core from '@amcharts/amcharts4/core'
import * as am4charts from '@amcharts/amcharts4/charts'
import s from './DashboardPie.module.scss'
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
  useEffect(() => {
    if (rows.length === 0) return

    const chart = am4core.create('outcome-chart', am4charts.PieChart)
    chart.data = rows.map((row) => ({
      outcome: outcomeLabels[row.outcome] ?? row.outcome,
      count: row.count,
      color: outcomeColors[row.outcome] ?? '#9aa4d0',
    }))
    chart.background.fill = am4core.color('#17193b')

    const series = chart.series.push(new am4charts.PieSeries())
    series.dataFields.value = 'count'
    series.dataFields.category = 'outcome'
    series.slices.template.propertyFields.fill = 'color'
    series.slices.template.stroke = am4core.color('#17193b')
    series.slices.template.strokeWidth = 2
    series.labels.template.fill = am4core.color('#e0e0e1')
    series.ticks.template.stroke = am4core.color('#e0e0e1')
    series.slices.template.tooltipText = '{category}: {value}'

    return () => {
      chart.dispose()
    }
  }, [rows])

  return (
    <section className={s.box} style={{ borderLeft: '3px solid #4ecdc4' }}>
      <h2>Battle outcomes</h2>
      {rows.length === 0 ? (
        <p className={s.empty}>No battles yet.</p>
      ) : (
        <div id="outcome-chart" className={s.chart} />
      )}
    </section>
  )
}

export default DashboardOutcomes