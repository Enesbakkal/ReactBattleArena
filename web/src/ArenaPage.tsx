import { useEffect, useState } from 'react'
import { apiFetch } from './api'
import { remainingHealth } from './battlePlayback'
import s from './ArenaPage.module.scss'
import './CharactersPage.css'

type TeamSlot = {
  slotIndex: number
  characterId: string | null
  characterName: string | null
  imageUrl: string | null
}

type TeamRow = {
  id: string
  name: string
  slots: TeamSlot[]
}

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

type BattleResponse = {
  id: string
  outcome: number
  turnCount: number
  isSystemOpponent: boolean
  isHighlighted: boolean
  initiatorTeamName: string
  opponentTeamName: string
  fighters: BattleFighter[]
  events: BattleEvent[]
}

const outcomeText = ['InitiatorWin', 'OpponentWin', 'Draw']
const STEP_MS = 250

function fightersOn(fighters: BattleFighter[], side: string) {
  return fighters
    .filter((fighter) => fighter.side === side)
    .sort((a, b) => a.slotIndex - b.slotIndex)
}

function FighterCard({
  fighter,
  currentHealth,
}: {
  fighter: BattleFighter
  currentHealth: number
}) {
  return (
    <article className={`character-card${currentHealth === 0 ? ` ${s.fallen}` : ''}`}>
      {fighter.imageUrl ? (
        <img src={fighter.imageUrl} alt={fighter.name} className="character-card__image" />
      ) : (
        <div className="character-card__placeholder">No image</div>
      )}
      <h3 className="character-card__name">{fighter.name}</h3>
      <p className={s.hp}>
        {currentHealth} / {fighter.baseHealth}
      </p>
    </article>
  )
}

function teamName(battle: BattleResponse, side: string) {
  return side === 'Initiator' ? battle.initiatorTeamName : battle.opponentTeamName
}

function hpPercent(battle: BattleResponse, event: BattleEvent) {
  const fighter = battle.fighters.find(
    (f) => f.side === event.targetSide && f.slotIndex === event.targetSlot,
  )
  const max = fighter?.baseHealth ?? 0
  if (max <= 0) return 0
  return Math.round((event.targetRemainingHealth / max) * 100)
}

function ArenaPage() {
  const [teams, setTeams] = useState<TeamRow[]>([])
  const [error, setError] = useState('')
  const [battle, setBattle] = useState<BattleResponse | null>(null)
  const [visibleCount, setVisibleCount] = useState(0)

  useEffect(() => {
    async function load() {
      const response = await apiFetch('/api/teams')
      if (!response.ok) {
        setError('Could not load teams')
        return
      }
      setTeams(await response.json())
    }
    void load()
  }, [])

  useEffect(() => {
    if (!battle) return
    if (visibleCount >= battle.events.length) return

    const timerId = window.setInterval(() => {
      setVisibleCount((count) => Math.min(count + 1, battle.events.length))
    }, STEP_MS)

    return () => {
      window.clearInterval(timerId)
    }
  }, [battle, visibleCount])

  async function fight(teamId: string) {
    setError('')
    setBattle(null)
    setVisibleCount(0)
    const response = await apiFetch('/api/battles', {
      method: 'POST',
      body: { teamId },
    })
    if (!response.ok) {
      setError('Fight could not start')
      return
    }
    setBattle(await response.json())
    setVisibleCount(0)
  }

  const visibleEvents = battle ? battle.events.slice(0, visibleCount) : []
  const playbackDone = battle !== null && visibleCount >= battle.events.length
  const mine = battle ? fightersOn(battle.fighters, 'Initiator') : []
  const opponent = battle ? fightersOn(battle.fighters, 'Opponent') : []

  return (
    <div className={s.page}>
      <h1>Arena</h1>
      {error ? <p>{error}</p> : null}
      <section className={s.section}>
        <h2>Teams</h2>
        <ul className={s.teams}>
          {teams.map((team) => {
            const filled = team.slots.filter((slot) => slot.characterId).length
            return (
              <li key={team.id} className={s.team}>
                <span>{team.name}</span>
                <div className={s.members}>
                  <button
                    type="button"
                    className={s.fight}
                    disabled={filled !== 5}
                    onClick={() => void fight(team.id)}
                  >
                    Fight
                  </button>
                  {team.slots.map((slot) => (
                    <article key={slot.slotIndex} className="character-card">
                      {slot.imageUrl ? (
                        <img
                          src={slot.imageUrl}
                          alt={slot.characterName ?? ''}
                          className="character-card__image"
                        />
                      ) : (
                        <div className="character-card__placeholder">
                          {slot.characterName ? 'No image' : 'Empty'}
                        </div>
                      )}
                      <h3 className="character-card__name">{slot.characterName ?? 'Empty'}</h3>
                    </article>
                  ))}
                </div>
              </li>
            )
          })}
        </ul>
      </section>
      {battle ? (
        <>
          <section className={s.section}>
            <h2>Battle</h2>
            <div className={s.rows}>
              <div className={s.line}>
                {opponent.map((fighter) => (
                  <FighterCard
                    key={fighter.slotIndex}
                    fighter={fighter}
                    currentHealth={remainingHealth(
                      battle.fighters,
                      visibleEvents,
                      'Opponent',
                      fighter.slotIndex,
                    )}
                  />
                ))}
              </div>
              <div className={s.line}>
                {mine.map((fighter) => (
                  <FighterCard
                    key={fighter.slotIndex}
                    fighter={fighter}
                    currentHealth={remainingHealth(
                      battle.fighters,
                      visibleEvents,
                      'Initiator',
                      fighter.slotIndex,
                    )}
                  />
                ))}
              </div>
            </div>
          </section>
          <section className={s.section}>
            <h2>Steps</h2>
            <div className={s.playback}>
              <p>
                {playbackDone
                  ? `${outcomeText[battle.outcome]} in ${battle.turnCount} turns.`
                  : `Playing ${visibleCount} / ${battle.events.length}`}
                {battle.isSystemOpponent ? ' System opponent.' : ''}
              </p>
              {!playbackDone ? (
                <button
                  type="button"
                  className={s.showAll}
                  onClick={() => setVisibleCount(battle.events.length)}
                >
                  Show all
                </button>
              ) : null}
            </div>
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
                  {visibleEvents.map((event, index) => (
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
                            className={event.targetRemainingHealth === 0 ? 'progress-bar bg-danger' : 'progress-bar bg-success'}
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

export default ArenaPage