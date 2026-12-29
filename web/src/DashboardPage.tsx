import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { apiFetch } from './api'
import DashboardMap, { type MapPin } from './DashboardMap'
import DashboardLeaders, { type Leader } from './DashboardLeaders'
import DashboardUniverses, { type UniverseUse } from './DashboardUniverses'
import DashboardOutcomes, { type OutcomeSlice } from './DashboardOutcomes'
import DashboardRarities, { type RaritySlice } from './DashboardRarities'
import DashboardRecentBattles, { type RecentBattle } from './DashboardRecentBattles'
import DashboardTopTeams, { type TopTeam } from './DashboardTopTeams'
import DashboardPoints, { type Score } from './DashboardPoints'
import s from './ArenaList.module.scss'
import './CharactersPage.css'
import layout from './DashboardPage.module.scss'

type LeadersResponse = {
  damage: Leader[]
  kills: Leader[]
}

type OverviewResponse = {
  universes: UniverseUse[]
  recentBattles: RecentBattle[]
  topTeams: TopTeam[]
  outcomes: OutcomeSlice[]
  rarities: RaritySlice[]
  score: Score
}

const emptyScore: Score = {
  points: 0,
  wins: 0,
  losses: 0,
  draws: 0,
}

function DashboardPage() {
  const [pins, setPins] = useState<MapPin[]>([])
  const [damage, setDamage] = useState<Leader[]>([])
  const [kills, setKills] = useState<Leader[]>([])
  const [universes, setUniverses] = useState<UniverseUse[]>([])
  const [recentBattles, setRecentBattles] = useState<RecentBattle[]>([])
  const [topTeams, setTopTeams] = useState<TopTeam[]>([])
  const [outcomes, setOutcomes] = useState<OutcomeSlice[]>([])
  const [rarities, setRarities] = useState<RaritySlice[]>([])
  const [score, setScore] = useState<Score>(emptyScore)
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
        setOutcomes(overview.outcomes)
        setRarities(overview.rarities)
        setScore(overview.score)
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
        <Link className="app-action" to="/characters">Characters</Link>
      </div>

      {error ? <p className={s.error}>{error}</p> : null}

      <div className="mb-3">
        <DashboardPoints score={score} />
      </div>

      <div className="row g-3 mb-3">
        <div className="col-12 col-lg-8 d-flex">
          <DashboardMap pins={pins} />
        </div>
        <div className={`col-12 col-lg-4 ${layout.stretch}`}>
          <DashboardLeaders title="Top damage" rows={damage} accent="#ff8a5b" />
          <DashboardLeaders title="Top kills" rows={kills} accent="#f4c95d" />
        </div>
      </div>

      <div className="row g-3 mb-3">
        <div className="col-12 col-lg-4">
          <DashboardUniverses rows={universes} />
        </div>
        <div className="col-12 col-lg-4">
          <DashboardOutcomes rows={outcomes} />
        </div>
        <div className="col-12 col-lg-4">
          <DashboardTopTeams rows={topTeams} />
        </div>
      </div>

      <div className="row g-3 mb-3">
        <div className="col-12 col-lg-6">
          <DashboardRarities rows={rarities} />
        </div>
        <div className="col-12 col-lg-6">
          <DashboardRecentBattles rows={recentBattles} />
        </div>
      </div>
    </div>
  )
}

export default DashboardPage