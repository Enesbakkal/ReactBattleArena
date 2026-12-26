import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { apiFetch } from './api'
import DashboardMap, { type MapPin } from './DashboardMap'
import DashboardLeaders, { type Leader } from './DashboardLeaders'
import DashboardUniverses, { type UniverseUse } from './DashboardUniverses'
import DashboardRecentBattles, { type RecentBattle } from './DashboardRecentBattles'
import DashboardTopTeams, { type TopTeam } from './DashboardTopTeams'
import s from './ArenaList.module.scss'
import layout from './DashboardPage.module.scss'

type LeadersResponse = {
  damage: Leader[]
  kills: Leader[]
}

type OverviewResponse = {
  universes: UniverseUse[]
  recentBattles: RecentBattle[]
  topTeams: TopTeam[]
}

function DashboardPage() {
  const [pins, setPins] = useState<MapPin[]>([])
  const [damage, setDamage] = useState<Leader[]>([])
  const [kills, setKills] = useState<Leader[]>([])
  const [universes, setUniverses] = useState<UniverseUse[]>([])
  const [recentBattles, setRecentBattles] = useState<RecentBattle[]>([])
  const [topTeams, setTopTeams] = useState<TopTeam[]>([])
  const [error, setError] = useState('')

  useEffect(() => {
    async function load() {
      try {
        const response = await apiFetch('/api/dashboard/map')
        if (!response.ok) {
          setError('Could not load map pins')
          return
        }
        setPins(await response.json())
        setError('')
      } catch {
        setError('Could not reach API')
      }
    }

    void load()
  }, [])

  useEffect(() => {
    async function loadLive() {
      try {
        const leadersResponse = await apiFetch('/api/dashboard/leaders')
        const overviewResponse = await apiFetch('/api/dashboard/overview')
        if (!leadersResponse.ok || !overviewResponse.ok) {
          setError('Could not load dashboard')
          return
        }

        const leaders = (await leadersResponse.json()) as LeadersResponse
        const overview = (await overviewResponse.json()) as OverviewResponse
        setDamage(leaders.damage)
        setKills(leaders.kills)
        setUniverses(overview.universes)
        setRecentBattles(overview.recentBattles)
        setTopTeams(overview.topTeams)
      } catch {
        setError('Could not reach API')
      }
    }

    void loadLive()
    const timerId = window.setInterval(() => {
      void loadLive()
    }, 5000)

    return () => {
      window.clearInterval(timerId)
    }
  }, [])

  return (
    <div className={s.page}>
      <div className={s.header}>
        <h1>Dashboard</h1>
        <Link to="/characters">Characters</Link>
      </div>

      {error ? <p className={s.error}>{error}</p> : null}

      <div className="row g-3 mb-3">
        <div className={`col-12 col-lg-8 ${layout.stretch}`}>
          <DashboardMap pins={pins} />
        </div>
        <div className={`col-12 col-lg-4 ${layout.stretch}`}>
          <DashboardLeaders title="Top damage" rows={damage} barClass="bg-danger" />
          <DashboardLeaders title="Top kills" rows={kills} barClass="bg-warning" />
        </div>
      </div>

      <div className="row g-3 mb-3">
        <div className="col-12 col-lg-4">
          <DashboardUniverses rows={universes} />
        </div>
        <div className="col-12 col-lg-4">
          <DashboardRecentBattles rows={recentBattles} />
        </div>
        <div className="col-12 col-lg-4">
          <DashboardTopTeams rows={topTeams} />
        </div>
      </div>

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
// row Bootstrap satırıdır. İçindeki kolonların toplamı 12’dir. col-lg-8 geniş ekranda haritaya 8 kolon verir. col-lg-4 yan sütuna 4 kolon verir. 
// col-12 dar ekranda satırın tamamını kullanır. g-3 kolonlar arasına boşluk koyar. web içinde reactstrap yok; sınıflar doğrudan className olarak yazılır. Bootstrap CSS zaten main.tsx içinde yüklü.
// İkinci useEffect sayfa açılınca loadLeaders çağırır, sonra her 5000 milisaniyede tekrarlar. setInterval tarayıcı zamanlayıcısıdır. ASP.NET’te bunun karşılığı, sayfa açıkken aynı HttpClient çağrısını PeriodicTimer ile tekrarlamaktır. return () => window.clearInterval(timerId) sayfadan çıkınca zamanlayıcıyı siler. 
// Silinmezse Dashboard’dan ayrıldıktan sonra da istek gitmeye devam eder. React StrictMode geliştirmede effect’i iki kez kurar; temizlik fonksiyonu ilk zamanlayıcıyı da kapatır.
// rows[0]?.value listedeki birincinin sayısıdır. API zaten büyükten küçüğe sıralı döner. Çubuk genişliği row.value / top * 100 olur. Birinci yüzde 100 görünür. Law hasarda 12896 ise Ace’in çubuğu 10795 / 12896 oranında kısalır.
// DashboardLeaders kendi GET atmaz. Parent damage ve kills state’ini tutar, child’a rows olarak verir. Harita ile aynı kalıp: veri parent’ta, çizim child’da.
// Kaydet, web içinde sayfayı yenile. Geniş ekranda harita solda, iki liste sağda olmalı. Hasar listesinde 10 ad, öldürme listesinde 7 ad görünür. Bir dövüş daha yapıp 5 saniye bekle; sayılar değişebilir.
// Sık hata: setInterval kurup clearInterval yazmamak. İkinci hata: JSON alanını CharacterId diye okumak. API camelCase döner: characterId, damage, kills.
// İki GET aynı zamanlayıcıda gider. Biri düşünce hata yazılır. 5 saniye kuralı duruyor. SignalR hâlâ yok.
// verbatimModuleSyntax açık olduğu için tip importlarında type kelimesi durur. DashboardLeaders dosyasındaki export type Leader buna örnektir.
// Dar ekranda kolonlar col-12 olur. Üç kutu alt alta gelir. Eşit boy kuralı geniş ekranda, col-lg-* yan yana gelince görünür.