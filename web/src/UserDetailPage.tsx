import { useParams } from 'react-router-dom'
import UserProfilePanel from './UserProfilePanel'

function UserDetailPage() {
  const { id } = useParams()

  if (!id) return <p>User not found</p>

  return <UserProfilePanel userId={id} />
}

export default UserDetailPage