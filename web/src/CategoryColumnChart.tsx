import { useEffect } from 'react'
import * as am4core from '@amcharts/amcharts4/core'
import * as am4charts from '@amcharts/amcharts4/charts'
import s from './DashboardUniverses.module.scss'

export type ColumnRow = {
  category: string
  value: number
}

type CategoryColumnChartProps = {
  chartId: string
  title: string
  rows: ColumnRow[]
  emptyText: string
  accent: string
  categoryTitle: string
  valueTitle: string
  tooltipText: string
}

function CategoryColumnChart({
  chartId,
  title,
  rows,
  emptyText,
  accent,
  categoryTitle,
  valueTitle,
  tooltipText,
}: CategoryColumnChartProps) {
  useEffect(() => {
    if (rows.length === 0) return

    const chart = am4core.create(chartId, am4charts.XYChart)
    chart.data = rows
    chart.background.fill = am4core.color('#17193b')
    chart.paddingRight = 12

    const categoryAxis = chart.xAxes.push(new am4charts.CategoryAxis())
    categoryAxis.dataFields.category = 'category'
    categoryAxis.renderer.labels.template.fill = am4core.color('#e0e0e1')
    categoryAxis.renderer.grid.template.stroke = am4core.color('#040620')
    categoryAxis.renderer.minGridDistance = 20
    categoryAxis.title.text = categoryTitle
    categoryAxis.title.fill = am4core.color('#e0e0e1')

    const valueAxis = chart.yAxes.push(new am4charts.ValueAxis())
    valueAxis.min = 0
    valueAxis.renderer.labels.template.fill = am4core.color('#e0e0e1')
    valueAxis.renderer.grid.template.stroke = am4core.color('#040620')
    valueAxis.title.text = valueTitle
    valueAxis.title.fill = am4core.color('#e0e0e1')

    const series = chart.series.push(new am4charts.ColumnSeries())
    series.dataFields.valueY = 'value'
    series.dataFields.categoryX = 'category'
    series.columns.template.fill = am4core.color('#4179cf')
    series.columns.template.stroke = am4core.color('#4179cf')
    series.columns.template.tooltipText = tooltipText

    return () => {
      chart.dispose()
    }
  }, [chartId, rows, categoryTitle, valueTitle, tooltipText])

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

export default CategoryColumnChart