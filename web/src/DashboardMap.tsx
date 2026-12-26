import { useEffect, useRef } from 'react'
import * as am4core from '@amcharts/amcharts4/core'
import * as am4maps from '@amcharts/amcharts4/maps'
import am4geodata_worldLow from '@amcharts/amcharts4-geodata/worldLow'
import s from './DashboardMap.module.scss'

export type MapPin = {
  id: string
  name: string
  countryCode: string
  latitude: number
  longitude: number
}

type DashboardMapProps = {
  pins: MapPin[]
}

function DashboardMap({ pins }: DashboardMapProps) {
  const mapRef = useRef<am4maps.MapChart | null>(null)
  const placeSeriesRef = useRef<am4maps.MapImageSeries | null>(null)
  const boxRef = useRef<HTMLDivElement | null>(null)

  useEffect(() => {
    const map = am4core.create('dashboard-map', am4maps.MapChart)
    mapRef.current = map
    map.geodata = am4geodata_worldLow
    map.projection = new am4maps.projections.Miller()
    map.homeZoomLevel = 1

    const polygonSeries = map.series.push(new am4maps.MapPolygonSeries())
    polygonSeries.useGeodata = true
    polygonSeries.exclude = ['AQ']

    const polygonTemplate = polygonSeries.mapPolygons.template
    polygonTemplate.tooltipText = '{name}'
    polygonTemplate.fill = am4core.color('#474D84')
    polygonTemplate.stroke = am4core.color('#6979C9')
    const hover = polygonTemplate.states.create('hover')
    hover.properties.fill = am4core.color('#354D84')

    map.zoomControl = new am4maps.ZoomControl()

    const placeSeries = map.series.push(new am4maps.MapImageSeries())
    placeSeriesRef.current = placeSeries
    const place = placeSeries.mapImages.template
    place.nonScaling = true
    place.propertyFields.latitude = 'latitude'
    place.propertyFields.longitude = 'longitude'
    place.tooltipText = '{name}'

    const circle = place.createChild(am4core.Circle)
    circle.radius = 5
    circle.fill = am4core.color('#C7D0FF')
    circle.stroke = am4core.color('#6979C9')
    circle.strokeWidth = 1

    return () => {
      map.dispose()
      mapRef.current = null
      placeSeriesRef.current = null
    }
  }, [])

  useEffect(() => {
    const box = boxRef.current
    if (!box) return

    const observer = new ResizeObserver(() => {
      mapRef.current?.invalidate()
    })

    observer.observe(box)
    return () => observer.disconnect()

    // invalidate() amCharts’e “kutunun ölçüsü değişti, yeniden çiz” der. Top damage listesi gelince satır uzar. Harita eski 420 pikselde kalırsa altta boşluk görünür. ResizeObserver kutu boyunu izler.
  }, [])

  useEffect(() => {
    if (!placeSeriesRef.current) return
    placeSeriesRef.current.data = pins
  }, [pins])

  return <div id="dashboard-map" ref={boxRef} className={s.map} />
}

export default DashboardMap

// İlk useEffect haritayı bir kez kurar. am4core.create sayfadaki dashboard-map div’ine SVG basar; DevTools’taki <g> buradan çıkar, elle yazılmaz. worldLow ülke poligonlarıdır. homeZoomLevel = 1 tüm dünyayı gösterir; zoom ile Japonya’ya inilir.

// MapImageSeries Visits’teki şehir noktalarının karşılığıdır. propertyFields.latitude pin nesnesindeki latitude alanını okur. İkinci useEffect, GET bitince pin dizisini seriye yazar. Unmount’ta dispose şart; yoksa sayfa değişince harita bellekte kalır.

// MapPin tipi burada export; sayfa aynı tipi kullanır.