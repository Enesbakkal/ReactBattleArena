import { useEffect } from 'react'
import * as am4core from '@amcharts/amcharts4/core'
import * as am4charts from '@amcharts/amcharts4/charts'
import s from './DashboardPie.module.scss'

export type PieSlice = {
  category: string
  value: number
  color: string
}

type SlicePieChartProps = {
  chartId: string
  title: string
  rows: PieSlice[]
  emptyText: string
  accent: string
  tooltipText: string
}

function SlicePieChart({
  chartId,
  title,
  rows,
  emptyText,
  accent,
  tooltipText,
}: SlicePieChartProps) {
  useEffect(() => {
    if (rows.length === 0) return

    const chart = am4core.create(chartId, am4charts.PieChart)
    chart.data = rows
    chart.background.fill = am4core.color('#17193b')

    const series = chart.series.push(new am4charts.PieSeries())
    series.dataFields.value = 'value'
    series.dataFields.category = 'category'
    series.slices.template.propertyFields.fill = 'color'
    series.slices.template.stroke = am4core.color('#17193b')
    series.slices.template.strokeWidth = 2
    series.labels.template.fill = am4core.color('#e0e0e1')
    series.ticks.template.stroke = am4core.color('#e0e0e1')
    series.slices.template.tooltipText = tooltipText

    return () => {
      chart.dispose()
    }
  }, [chartId, rows, tooltipText])

  return (
    <section className={s.box} style={{ borderLeft: `3px solid ${accent}` }}>
      <h2>{title}</h2>
      {rows.length === 0 ? (
        <p className={s.empty}>{emptyText}</p>
      ) : (
        <div id={chartId} className={s.chart} />
      )}
    </section>
  )
}

export default SlicePieChart