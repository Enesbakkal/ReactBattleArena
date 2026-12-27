import s from './DashboardLeaders.module.scss'
import { rankColor } from './dashboardColors'

export type Leader = {
  characterId: string
  name: string
  value: number
}

type DashboardLeadersProps = {
  title: string
  rows: Leader[]
  accent: string
}

function DashboardLeaders({ title, rows, accent }: DashboardLeadersProps) {
  const top = rows[0]?.value ?? 0

  return (
    <section className={s.box} style={{ borderLeft: `3px solid ${accent}` }}>
      <h2>{title}</h2>
      {rows.length === 0 ? (
        <p className={s.empty}>No fights yet.</p>
      ) : (
        <ol className={s.list}>
          {rows.map((row, index) => {
            const width = top === 0 ? 0 : Math.round((row.value / top) * 100)
            return (
              <li key={row.characterId} className={s.item}>
                <div className={s.line}>
                  <span>{row.name}</span>
                  <strong>{row.value}</strong>
                </div>
                <div className={`progress ${s.track}`}>
                  <div
                    className="progress-bar"
                    style={{
                      width: `${width}%`,
                      backgroundColor: rankColor(index),
                    }}
                  />
                </div>
              </li>
            )
          })}
        </ol>
      )}
    </section>
  )
}

export default DashboardLeaders