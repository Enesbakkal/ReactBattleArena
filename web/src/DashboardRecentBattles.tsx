import s from './DashboardRecentBattles.module.scss'

export type RecentBattle = {
  id: string
  initiatorUserName: string
  opponentUserName: string
  winnerUserName: string
  outcome: string
  createdAtUtc: string
}

type DashboardRecentBattlesProps = {
  rows: RecentBattle[]
}

function DashboardRecentBattles({ rows }: DashboardRecentBattlesProps) {
  return (
    <section className={s.box} style={{ borderLeft: '3px solid #ff8a5b' }}>
      <h2>Recent battles</h2>
      {rows.length === 0 ? (
        <p className={s.empty}>No battles yet.</p>
      ) : (
        <div className={s.wrap}>
          <table className="table table-striped table-hover">
            <thead>
              <tr>
                <th>Initiator</th>
                <th>Opponent</th>
                <th>Winner</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((row) => (
                <tr key={row.id}>
                  <td>{row.initiatorUserName}</td>
                  <td>{row.opponentUserName}</td>
                  <td>{row.winnerUserName}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  )
}

export default DashboardRecentBattles