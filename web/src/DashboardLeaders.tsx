import s from './DashboardLeaders.module.scss'

export type Leader = {
  characterId: string
  name: string
  value: number
}

type DashboardLeadersProps = {
  title: string
  rows: Leader[]
  barClass: string
}

function DashboardLeaders({ title, rows, barClass }: DashboardLeadersProps) {
  const top = rows[0]?.value ?? 0

  return (
    <section className={s.box}>
      <h2>{title}</h2>
      {rows.length === 0 ? (
        <p className={s.empty}>No fights yet.</p>
      ) : (
        <ol className={s.list}>
          {rows.map((row) => {
            const width = top === 0 ? 0 : Math.round((row.value / top) * 100)
            return (
              <li key={row.characterId} className={s.item}>
                <div className={s.line}>
                  <span>{row.name}</span>
                  <strong>{row.value}</strong>
                </div>
                <div className="progress" style={{ height: 8 }}>
                  <div className={`progress-bar ${barClass}`} style={{ width: `${width}%` }} />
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