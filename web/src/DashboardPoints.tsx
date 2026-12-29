import s from './DashboardPoints.module.scss'

export type Score = {
  points: number
  wins: number
  losses: number
  draws: number
}

type DashboardPointsProps = {
  score: Score
}

function DashboardPoints({ score }: DashboardPointsProps) {
  return (
    <div className="row g-3">
      <div className="col-6 col-lg-3">
        <section className={s.box} style={{ borderLeft: '3px solid #8eb6ff' }}>
          <h2>Points</h2>
          <p className={s.value}>{score.points}</p>
        </section>
      </div>
      <div className="col-6 col-lg-3">
        <section className={s.box} style={{ borderLeft: '3px solid #58d68d' }}>
          <h2>Wins</h2>
          <p className={s.value}>{score.wins}</p>
        </section>
      </div>
      <div className="col-6 col-lg-3">
        <section className={s.box} style={{ borderLeft: '3px solid #ff8a5b' }}>
          <h2>Losses</h2>
          <p className={s.value}>{score.losses}</p>
        </section>
      </div>
      <div className="col-6 col-lg-3">
        <section className={s.box} style={{ borderLeft: '3px solid #f4c95d' }}>
          <h2>Draws</h2>
          <p className={s.value}>{score.draws}</p>
        </section>
      </div>
    </div>
  )
}

export default DashboardPoints