import { useEffect, useMemo, useState } from 'react'
import { Link, Navigate, useNavigate, useParams } from 'react-router-dom'
import './CharactersPage.css'
import { apiFetch, getToken } from './api'
import { hasPermission, PERMISSIONS } from './permissions'
import { usePermissions } from './PermissionContext'
import CategoryColumnChart, { type ColumnRow } from './CategoryColumnChart'


interface CharacterDetail {
  id: string
  name: string
  universe: string
  biography?: string | null
  rarity: number
  baseAttack: number
  baseDefense: number
  baseSpeed: number
  baseHealth: number
  baseTechnique: number
  baseAccuracy: number
  baseForesight: number
  imageUrl?: string | null
  createdAtUtc: string
}

// Edit’te her alan için setBaseHealth(data.baseHealth) vardı çünkü her input ayrı state. Detail’de tüm cevap tek objede. Yeni kolonlar JSON’da geldiği anda character içinde olur; ekstra set… gerekmez. Tipi ve JSX’i güncellemek yeterli.

function CharacterDetailPage() {
  const { id } = useParams<{ id: string }>() // CharacterEditPage URL'deki id değerini useParams ile alır.
  const navigate = useNavigate()
  // const token = localStorage.getItem('token') ortak auth 
  const token = getToken()
  const permissions = usePermissions() // me loadMe den dönem permission dizisini okumak

  const [character, setCharacter] = useState<CharacterDetail | null>(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)
  const [deleteError, setDeleteError] = useState('')
  // const [permissions, setPermissions] = useState<string[]>([]) bunu sildik çünkü app layouta ortak permission ekledik

  useEffect(() => {
    async function load() {
      if (!token || !id) {
        setError('Missing id or token')
        setLoading(false)
        return
      }

      setLoading(true)
      setError('')

      try {
        // const response = await fetch(
        //   `https://localhost:7275/api/characters/${id}`,
        //   {
        //     headers: {
        //       Authorization: `Bearer ${token}`,
        //     },
        //   },
        // ) Ortak auth

        const response = await apiFetch(`/api/characters/${id}`)

        if (response.status === 404) {
          setError('Character not found')
          setCharacter(null)
          setLoading(false)
          return
        }

        if (!response.ok) {
          setError('Could not load character')
          setLoading(false)
          return
        }

        const data = await response.json()
        setCharacter(data)

        // const meResponse = await apiFetch('/api/auth/me')
        // if(meResponse.ok){
        //   const me = await meResponse.json()
        //   setPermissions(me.permissions ?? [])
        // }   bunu sildik çünkü app layouta ortak permission ekledik

      } catch {
        setError('Could not reach API')
      } finally {
        setLoading(false)
      }
    }

    load()
  }, [id, token])

  const statRows: ColumnRow[] = useMemo(() => {
    if (!character) return []
    return [
      { category: 'AT', value: character.baseAttack },
      { category: 'DEF', value: character.baseDefense },
      { category: 'SPD', value: character.baseSpeed },
      { category: 'HP', value: character.baseHealth },
      { category: 'TECH', value: character.baseTechnique },
      { category: 'ACC', value: character.baseAccuracy },
      { category: 'FORE', value: character.baseForesight },
    ]
  }, [character])

  if (!token) {
    return <Navigate to="/login" replace />
  }

  async function handleDelete() {
    if (!id || !token) return

    const ok = window.confirm('Delete this character?')
    if (!ok) return

    setDeleteError('')

    try {
      // const response = await fetch(
      //   `https://localhost:7275/api/characters/${id}`,
      //   {
      //     method: 'DELETE',
      //     headers: {
      //       Authorization: `Bearer ${token}`,
      //     },
      //   },
      // )

      const response = await apiFetch(`/api/characters/${id}`, {
        method: 'DELETE',
      })

      if (response.status === 401) {
        setDeleteError('Session expired. Sign in again.')
        return
      }

      if (response.status === 403) {
        setDeleteError('You do not have permission')
        return
      }

      if (response.status === 404) {
        setDeleteError('Character not found')
        return
      }

      if (!response.ok) {
        setDeleteError(`Could not delete (${response.status})`)
        return
      }

      navigate('/characters')
    } catch {
      setDeleteError('Could not reach API')
    }
  }

  return (
    <div className="characters-page">
      <div className="characters-page__header">
        <h1>Character detail</h1>
        <div className="characters-page__actions">
          {hasPermission(permissions, PERMISSIONS.charactersUpdate) && (
            <Link to={`/characters/${id}/edit`}>Edit</Link>
          )}
          {hasPermission(permissions, PERMISSIONS.charactersDelete) && (
            <button type="button" onClick={handleDelete}>
              Delete
            </button>
          )}
          <Link className="characters-page__back" to="/characters">Back to list</Link>
        </div>
      </div>

      {loading && <p>Loading…</p>}
      {error && <p>{error}</p>}
      {deleteError && <p>{deleteError}</p>}

      {character && (
        <div className="character-detail-layout">
          <article className="character-detail">
            {character.imageUrl ? (
              <img
                src={character.imageUrl}
                alt={character.name}
                className="character-detail__image"
              />
            ) : (
              <div className="character-card__placeholder">No image</div>
            )}
            <h2>{character.name}</h2>
            <p>{character.universe}</p>
            <p>Rarity {character.rarity}</p>
            <p>
              AT {character.baseAttack} · DEF {character.baseDefense} · SPD{' '}
              {character.baseSpeed} · HP {character.baseHealth} · TECH{' '}
              {character.baseTechnique} · ACC {character.baseAccuracy} · FORE{' '}
              {character.baseForesight}
            </p>
            {character.biography && <p>{character.biography}</p>}
            <p className="characters-hint">
              Created: {new Date(character.createdAtUtc).toLocaleString()}
            </p>
          </article>
          <CategoryColumnChart
            chartId="character-stats-chart"
            title="Combat stats"
            rows={statRows}
            emptyText="No stats."
            accent="#7aa2ff"
            categoryTitle="Stat"
            valueTitle="Value"
            tooltipText="{categoryX}: {valueY}"
          />
        </div>
      )}
    </div>
  )
}

export default CharacterDetailPage
