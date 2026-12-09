import { useEffect, useState } from 'react'
import { apiFetch } from './api'
import s from './ArenaPage.module.scss'

type TeamSlot = {
  characterId: string | null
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

type BattleResponse = {
  outcome: number
  turnCount: number
  isSystemOpponent: boolean
  fighters: BattleFighter[]
}

const outcomeText = ['InitiatorWin', 'OpponentWin', 'Draw']

function fightersOn(fighters: BattleFighter[], side: string) {
  return fighters
    .filter((fighter) => fighter.side === side)
    .sort((a, b) => a.slotIndex - b.slotIndex)
}

function FighterCard({ fighter }: { fighter: BattleFighter }) {
  return (
    <article className={s.fighter}>
      {fighter.imageUrl ? (
        <img src={fighter.imageUrl} alt={fighter.name} className={s.portrait} />
      ) : (
        <div className={s.portrait} />
      )}
      <p className={s.name}>{fighter.name}</p>
      <p className={s.hp}>
        {fighter.baseHealth} / {fighter.baseHealth}
      </p>
    </article>
  )
}

function ArenaPage() {
  const [teams, setTeams] = useState<TeamRow[]>([])
  const [error, setError] = useState('')
  const [battle, setBattle] = useState<BattleResponse | null>(null)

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

  async function fight(teamId: string) {
    setError('')
    setBattle(null)
    const response = await apiFetch('/api/battles', {
      method: 'POST',
      body: { teamId },
    })
    if (!response.ok) {
      setError('Fight could not start')
      return
    }
    setBattle(await response.json())
  }

  const mine = battle ? fightersOn(battle.fighters, 'Initiator') : []
  const opponent = battle ? fightersOn(battle.fighters, 'Opponent') : []

  return (
    <div className={s.page}>
      <h1>Arena</h1>
      {error ? <p>{error}</p> : null}
      <ul className={s.teams}>
        {teams.map((team) => {
          const filled = team.slots.filter((slot) => slot.characterId).length
          return (
            <li key={team.id} className={s.team}>
              <span>{team.name}</span>
              <button type="button" disabled={filled !== 5} onClick={() => void fight(team.id)}>
                Fight
              </button>
            </li>
          )
        })}
      </ul>
      {battle ? (
        <> 
        {/* <> ve </> React’te Fragment. JSX’te bir ifadenin tek kökü olmak zorunda. Fight sonrası hem kutu grubu hem sonuç cümlesi var. İkisini yan yana koyunca iki kök çıkar. Fragment onları gruplar ve sayfaya fazladan bir div basmaz.  */}
          <div className={s.rows}>
            <div className={s.line}>
              {opponent.map((fighter) => (
                <FighterCard key={fighter.slotIndex} fighter={fighter} />
              ))}
            </div>
            <div className={s.line}>
              {mine.map((fighter) => (
                <FighterCard key={fighter.slotIndex} fighter={fighter} />
              ))}
            </div>
          </div>
          <p>
            {outcomeText[battle.outcome]} in {battle.turnCount} turns.
            {battle.isSystemOpponent ? ' System opponent.' : ''}
          </p>
        </>
      ) : null}
    </div>
  )
}

export default ArenaPage