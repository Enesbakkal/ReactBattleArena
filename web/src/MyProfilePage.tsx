import UserProfilePanel from './UserProfilePanel'
import { useUserId } from './PermissionContext'

function MyProfilePage() {
  const userId = useUserId()

  if (!userId) return <p>No session</p>

  return <UserProfilePanel userId={userId} />
}

export default MyProfilePage