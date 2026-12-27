import s from './DashboardLeaders.module.scss'
import { rankColor } from './dashboardColors'

export type TopTeam = {
  id: string
  name: string
  ownerUserName: string
  powerSum: number
}

type DashboardTopTeamsProps = {
  rows: TopTeam[]
}

function DashboardTopTeams({ rows }: DashboardTopTeamsProps) {
  const top = rows[0]?.powerSum ?? 0

  return (
    <section className={s.box} style={{ borderLeft: '3px solid #58d68d' }}>
      <h2>Top teams by power</h2>
      {rows.length === 0 ? (
        <p className={s.empty}>No full teams yet.</p>
      ) : (
        <ol className={s.list}>
          {rows.map((row, index) => {
            const width = top === 0 ? 0 : Math.round((row.powerSum / top) * 100)
            return (
              <li key={row.id} className={s.item}>
                <div className={s.line}>
                  <span>
                    {row.name}
                    {' · '}
                    {row.ownerUserName}
                  </span>
                  <strong>{row.powerSum} power</strong>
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

export default DashboardTopTeams