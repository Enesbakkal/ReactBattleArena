import { useCallback, useEffect, useRef, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { apiFetch } from './api'
import s from './ArenaList.module.scss'
import './CharactersPage.css'

const PAGE_SIZE = 20

type BattleSummary = {
  id: string
  outcome: string
  turnCount: number
  isSystemOpponent: boolean
  isHighlighted: boolean
  createdAtUtc: string
  initiatorUserName: string
  opponentUserName: string
  initiatorTeamName: string
  opponentTeamName: string
}

function ArenaHistoryPage() {
  const navigate = useNavigate()
  const [items, setItems] = useState<BattleSummary[]>([])
  const [page, setPage] = useState(1)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)
  const [hasMore, setHasMore] = useState(true)
  const sentinelRef = useRef<HTMLDivElement | null>(null)

  const loadPage = useCallback(async (nextPage: number, append: boolean) => {
    setLoading(true)
    try {
      const response = await apiFetch(
        `/api/battles?page=${nextPage}&pageSize=${PAGE_SIZE}`,
      )
      if (!response.ok) {
        setError('Could not load history')
        return
      }
      const data: BattleSummary[] = await response.json()
      setItems((prev) => (append ? [...prev, ...data] : data))
      setHasMore(data.length === PAGE_SIZE)
      setPage(nextPage)
      setError('')
    } catch {
      setError('Could not reach API')
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    void loadPage(1, false)
  }, [loadPage])

  useEffect(() => {
    const node = sentinelRef.current
    if (!node || !hasMore) return

    const observer = new IntersectionObserver(
      (entries) => {
        if (entries[0]?.isIntersecting && !loading && hasMore) {
          void loadPage(page + 1, true)
        }
      },
      { rootMargin: '120px' },
    )

    observer.observe(node)
    return () => observer.disconnect()
  }, [hasMore, loading, loadPage, page])

  return (
    <div className={s.page}>
      <div className={s.header}>
        <h1>Battle history</h1>
        <Link className="characters-page__back" to="/arena">Back to Arena</Link>
      </div>

      {error ? <p className={s.error}>{error}</p> : null}

      <ul className={s.list}>
        {items.map((b) => (
          <li
            key={b.id}
            className={s.row}
            onClick={() => navigate(`/arena/battles/${b.id}`)}
          >
            <div>
                <strong>
                    {b.initiatorUserName} vs {b.opponentUserName}
                </strong>
                <span className={s.meta}>
                    {b.initiatorTeamName} vs {b.opponentTeamName}
                    {' · '}
                    {b.outcome}
                    {' · '}
                    {b.turnCount} turns
                    {b.isSystemOpponent ? ' · system' : ''}
                </span>
            </div>
            <time dateTime={b.createdAtUtc}>
              {new Date(b.createdAtUtc).toLocaleString()}
            </time>
          </li>
        ))}
      </ul>

      {items.length === 0 && !loading && !error ? (
        <p className={s.empty}>No battles yet.</p>
      ) : null}

      <div ref={sentinelRef} className={s.sentinel}>
        {loading ? <span>Loading…</span> : null}
        {!hasMore && items.length > 0 ? <span>End of list</span> : null}
      </div>
    </div>
  )
}

export default ArenaHistoryPage