import { useEffect } from 'react'
import * as am4core from '@amcharts/amcharts4/core'
import * as am4charts from '@amcharts/amcharts4/charts'
import s from './DashboardUniverses.module.scss'

export type UniverseUse = {
  universe: string
  count: number
}

type DashboardUniversesProps = {
  rows: UniverseUse[]
}

function DashboardUniverses({ rows }: DashboardUniversesProps) {
  useEffect(() => {
    if (rows.length === 0) return

    const chart = am4core.create('universe-chart', am4charts.XYChart)
    chart.data = rows
    chart.background.fill = am4core.color('#17193b')
    chart.paddingRight = 12

    const categoryAxis = chart.xAxes.push(new am4charts.CategoryAxis())
    categoryAxis.dataFields.category = 'universe'
    categoryAxis.renderer.labels.template.fill = am4core.color('#e0e0e1')
    categoryAxis.renderer.grid.template.stroke = am4core.color('#040620')
    categoryAxis.renderer.minGridDistance = 20
    categoryAxis.title.text = 'Universe'
    categoryAxis.title.fill = am4core.color('#e0e0e1')

    const valueAxis = chart.yAxes.push(new am4charts.ValueAxis())
    valueAxis.min = 0
    valueAxis.renderer.labels.template.fill = am4core.color('#e0e0e1')
    valueAxis.renderer.grid.template.stroke = am4core.color('#040620')
    valueAxis.title.text = 'Team slots'
    valueAxis.title.fill = am4core.color('#e0e0e1')

    const series = chart.series.push(new am4charts.ColumnSeries())
    series.dataFields.valueY = 'count'
    series.dataFields.categoryX = 'universe'
    series.columns.template.fill = am4core.color('#4179cf')
    series.columns.template.stroke = am4core.color('#4179cf')
    series.columns.template.tooltipText = '{categoryX}: {valueY} team slots'

    return () => {
      chart.dispose()
    }
  }, [rows])

  return (
    <section className={s.box} style={{ borderLeft: '3px solid #7aa2ff' }}>
      <h2>Top universes</h2>
      {rows.length === 0 ? (
        <p className={s.empty}>No teams yet.</p>
      ) : (
        <div id="universe-chart" className={s.chart} />
      )}
    </section>
  )
}

export default DashboardUniverses

// DashboardUniverses child component’tir. Kendi GET atmaz. DashboardPage overview cevabındaki universes dizisini rows prop’u olarak verir.
// rows her elemanda universe ve count taşır. count, o evrenden takımlara yazılmış yuva sayısıdır.
// İlk çizimde DashboardPage universes state’i [] olur. rows.length === 0 olduğu için chart div’i henüz yoktur. Ekranda No teams yet. yazar.
// GET bitince parent setUniverses çağırır. rows dolar. React yeniden çizer. Bu kez id="universe-chart" div’i sayfaya girer.
// useEffect çizimden sonra çalışır. rows.length === 0 ise çıkar. Div yokken am4core.create çağrılmaz.
// rows doluysa am4core.create('universe-chart', XYChart) o div’in içine sütun chart basar. Haritadaki create ile aynı iştir; orada MapChart, burada XYChart vardır.
// chart.data = rows diziyi chart’a verir. Her satır bir sütundur.
// CategoryAxis X eksenidir. dataFields.category = 'universe' sütunun altındaki adı rows içindeki universe alanından okur.
// ValueAxis Y eksenidir. dataFields.valueY = 'count' sütun boyunu count alanından okur. min = 0 ekseni sıfırdan başlatır.
// title.text = 'Team slots' Y ekseninin ne saydığını yazar. Sayı tek başına kalsa yuva mı, karakter mi anlaşılmaz.
// ColumnSeries sütun serisidir. categoryX evreni, valueY yuva sayısını bağlar. tooltipText üzerine gelince adı ve sayıyı gösterir.
// Bağımlılık dizisi [rows] olduğu için overview 5 saniyede bir yenilenince effect tekrar çalışır.
// return içindeki chart.dispose() eski chart’ı siler. Silinmezse aynı div’de ikinci chart üst üste biner. Haritada map.dispose() aynı temizliktir.
// useRef burada yok. Chart’ı effect dışında tutmaya gerek kalmadı. rows değişince effect hem eskiyi siler hem yenisini kurar.