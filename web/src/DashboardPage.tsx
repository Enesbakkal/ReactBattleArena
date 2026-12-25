import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { apiFetch } from './api'
import DashboardMap, { type MapPin } from './DashboardMap' // verbatimModuleSyntax açık olduğu için type kelimesi gerekir.
import s from './ArenaList.module.scss'

function DashboardPage() {
  const [pins, setPins] = useState<MapPin[]>([])
  const [error, setError] = useState('')

  useEffect(() => {
    async function load() {
      try {
        const response = await apiFetch('/api/dashboard/map')
        if (!response.ok) {
          setError('Could not load map pins')
          return
        }
        // json() HTTP gövdesini diziye çevirir. setPins o diziyi pins state'ine yazar.
        // İlk çizimde pins [] idi. setPins sonrası React yeniden çizer; harita ve liste dolu pins görür.
        setPins(await response.json())
        setError('')
      } catch {
        setError('Could not reach API')
      }
    }

    void load()
  }, [])

  return (
    <div className={s.page}>
      <div className={s.header}>
        <h1>Dashboard</h1>
        <Link to="/characters">Characters</Link>
      </div>

      {error ? <p className={s.error}>{error}</p> : null}

    {/* pins parent state'idir. GET bitmeden [] gider, harita noktasız açılır. setPins sonrası aynı component dolu pins alır. */}  
      <DashboardMap pins={pins} />

      <ul className={s.list}>
        {pins.map((pin) => (
          <li key={pin.id} className={s.row}>
            <div>
              <strong>{pin.name}</strong>
              <span className={s.meta}>
                {pin.countryCode}
                {' · '}
                {pin.latitude}, {pin.longitude}
              </span>
            </div>
            <Link to={`/characters/${pin.id}`}>Open</Link>
          </li>
        ))}
      </ul>

      {pins.length === 0 && !error ? (
        <p className={s.empty}>No characters on the map.</p>
      ) : null}
    </div>
  )
}

export default DashboardPage

// DashboardPage parent component’tir. Sayfa açılınca useEffect GET /api/dashboard/map atar.
// Gelen dizi pins state’ine yazılır. Parent bu dizinin sahibidir.
// DashboardMap child component’tir. Parent JSX içinde <DashboardMap pins={pins} /> yazar.
// pins prop’u parent’tan child’a gider. Child kendi GET atmaz; yalnız aldığı pin’leri haritaya basar.
// React’te child, başka bir component’in return ettiği JSX içinde kullanılan component’tir.
// ASP.NET’te bu, bir view’ın partial çağırmasına benzer: üst sayfa modeli doldurur, partial o modeli çizer.
// GET işi parent’ta kalır. Harita kurulumu, zoom ve nokta katmanı child’da kalır.
// pins değişince parent yeniden çizilir, child yeni pins alır, ikinci useEffect noktaları günceller.