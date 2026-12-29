import { useMemo } from 'react'
import CategoryColumnChart, { type ColumnRow } from './CategoryColumnChart'

export type UniverseUse = {
  universe: string
  count: number
}

type DashboardUniversesProps = {
  rows: UniverseUse[]
}

function DashboardUniverses({ rows }: DashboardUniversesProps) {
  const columns: ColumnRow[] = useMemo(
    () =>
      rows.map((row) => ({
        category: row.universe,
        value: row.count,
      })),
    [rows],
  )

  return (
    <CategoryColumnChart
      chartId="universe-chart"
      title="Top universes"
      rows={columns}
      emptyText="No teams yet."
      accent="#7aa2ff"
      categoryTitle="Universe"
      valueTitle="Team slots"
      tooltipText="{categoryX}: {valueY} team slots"
    />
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