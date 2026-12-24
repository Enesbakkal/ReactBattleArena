import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { apiFetch } from './api'
import s from './ArenaPage.module.scss'
import './CharactersPage.css'

type BattleFighter = {
  side: string
  slotIndex: number
  name: string
  baseHealth: number
  imageUrl: string | null
}

type BattleEvent = {
  attackerSide: string
  targetSide: string
  targetSlot: number
  attackerName: string
  targetName: string
  strikeKind: string
  hitResult: string
  damage: number
  targetRemainingHealth: number
}

type BattleDetail = {
  id: string
  outcome: number
  turnCount: number
  isSystemOpponent: boolean
  initiatorTeamName: string
  opponentTeamName: string
  fighters: BattleFighter[]
  events: BattleEvent[]
}

const outcomeText = ['InitiatorWin', 'OpponentWin', 'Draw']

function fightersOn(fighters: BattleFighter[], side: string) {
  return fighters
    .filter((f) => f.side === side)
    .sort((a, b) => a.slotIndex - b.slotIndex)
}

function teamName(battle: BattleDetail, side: string) {
  return side === 'Initiator' ? battle.initiatorTeamName : battle.opponentTeamName
}

function hpPercent(battle: BattleDetail, event: BattleEvent) {
  const fighter = battle.fighters.find(
    (f) => f.side === event.targetSide && f.slotIndex === event.targetSlot,
  )
  const max = fighter?.baseHealth ?? 0
  if (max <= 0) return 0
  return Math.round((event.targetRemainingHealth / max) * 100)
}

function FighterCard({ fighter }: { fighter: BattleFighter }) {
  return (
    <article className="character-card">
      {fighter.imageUrl ? (
        <img src={fighter.imageUrl} alt={fighter.name} className="character-card__image" />
      ) : (
        <div className="character-card__placeholder">No image</div>
      )}
      <h3 className="character-card__name">{fighter.name}</h3>
      <p className={s.hp}>
        {fighter.baseHealth} / {fighter.baseHealth}
      </p>
    </article>
  )
}

function ArenaBattleDetailPage() {
  const { id } = useParams()
  const [battle, setBattle] = useState<BattleDetail | null>(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    if (!id) return

    async function load() {
      setLoading(true)
      try {
        const response = await apiFetch(`/api/battles/${id}`)
        if (response.status === 404) {
          setError('Battle not found')
          setBattle(null)
          return
        }
        if (!response.ok) {
          setError('Could not load battle')
          return
        }
        setBattle(await response.json())
        setError('')
      } catch {
        setError('Could not reach API')
      } finally {
        setLoading(false)
      }
    }

    void load()
  }, [id])

  const mine = battle ? fightersOn(battle.fighters, 'Initiator') : []
  const opponent = battle ? fightersOn(battle.fighters, 'Opponent') : []

  return (
    <div className={s.page}>
      <div style={{ display: 'flex', justifyContent: 'space-between', gap: 16 }}>
        <h1>Battle record</h1>
          <Link to="/arena/history">Back to History</Link>
          <Link to="/arena/highlights">Back to Highlights</Link>
      </div>

      {loading ? <p>Loading…</p> : null}
      {error ? <p>{error}</p> : null}

      {battle ? (
        <>
          <section className={s.section}>
            <h2>
              {battle.initiatorTeamName} vs {battle.opponentTeamName}
            </h2>
            <div className={s.rows}>
              <div className={s.line}>
                {opponent.map((fighter) => (
                  <FighterCard key={`o-${fighter.slotIndex}`} fighter={fighter} />
                ))}
              </div>
              <div className={s.line}>
                {mine.map((fighter) => (
                  <FighterCard key={`i-${fighter.slotIndex}`} fighter={fighter} />
                ))}
              </div>
            </div>
          </section>

          <section className={s.section}>
            <h2>Steps</h2>
            <p>
              {outcomeText[battle.outcome] ?? String(battle.outcome)} in {battle.turnCount}{' '}
              turns.
              {battle.isSystemOpponent ? ' System opponent.' : ''}
            </p>
            <div className={s.step}>
              <table className="table table-striped table-hover mb-0">
                <thead>
                  <tr>
                    <th>Attacker team</th>
                    <th>Attacker</th>
                    <th>Target team</th>
                    <th>Target</th>
                    <th>Strike</th>
                    <th>Hit</th>
                    <th>Damage</th>
                    <th>HP</th>
                  </tr>
                </thead>
                <tbody>
                  {battle.events.map((event, index) => (
                    <tr
                      key={index}
                      className={event.targetRemainingHealth === 0 ? s.dead : undefined}
                    >
                      <td>{teamName(battle, event.attackerSide)}</td>
                      <td>{event.attackerName}</td>
                      <td>{teamName(battle, event.targetSide)}</td>
                      <td>{event.targetName}</td>
                      <td>{event.strikeKind}</td>
                      <td>{event.hitResult}</td>
                      <td>{event.damage}</td>
                      <td>
                        <div>{event.targetRemainingHealth}</div>
                        <div className="progress" style={{ height: 15 }}>
                          <div
                            className={
                              event.targetRemainingHealth === 0
                                ? 'progress-bar bg-danger'
                                : 'progress-bar bg-success'
                            }
                            style={{ width: `${hpPercent(battle, event)}%` }}
                          />
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>
        </>
      ) : null}
    </div>
  )
}

export default ArenaBattleDetailPage