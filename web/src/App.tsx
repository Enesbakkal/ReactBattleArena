import { Navigate, Route, Routes } from 'react-router-dom'
import AppLayout from './AppLayout'
import LoginPage from './LoginPage'
import RegisterPage from './RegisterPage'
import CharactersPage from './CharactersPage'
import CharacterCreatePage from './CharacterCreatePage'
import CharacterDetailPage from './CharacterDetailPage'
import CharacterEditPage from './CharacterEditPage'
import UsersPage from './UsersPage'
import UserCreatePage from './UserCreatePage'
import MyProfilePage from './MyProfilePage'
import EditProfilePage from './EditProfilePage'
import ChangePasswordPage from './ChangePasswordPage'
import UserDetailPage from './UserDetailPage'
import TeamsPage from './TeamsPage'
import TeamEditPage from './TeamEditPage'
import ArenaPage from './ArenaPage'
import ArenaHistoryPage from './ArenaHistoryPage'
import ArenaHighlightsPage from './ArenaHighlightsPage'
import ArenaBattleDetailPage from './ArenaBattleDetailPage'
import DashboardPage from './DashboardPage'

function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route path="/register" element={<RegisterPage />} />

      <Route element={<AppLayout />}>
        <Route path="/" element={<DashboardPage />} />
        <Route path="/characters" element={<CharactersPage />} />
        <Route path="/characters/new" element={<CharacterCreatePage />} />
        <Route path="/characters/:id/edit" element={<CharacterEditPage />} />
        <Route path="/characters/:id" element={<CharacterDetailPage />} />
        <Route path="/teams" element={<TeamsPage />} />
        <Route path="/teams/:id" element={<TeamEditPage />} />
        <Route path="/arena" element={<ArenaPage />} />
        <Route path="/arena/history" element={<ArenaHistoryPage />} />
        <Route path="/arena/highlights" element={<ArenaHighlightsPage />} />
        <Route path="/arena/battles/:id" element={<ArenaBattleDetailPage />} />
        <Route path="/users" element={<UsersPage />} />
        <Route path="/users/new" element={<UserCreatePage />} />
        <Route path="/users/:id" element={<UserDetailPage />} />
        <Route path="/profile" element={<MyProfilePage />} />
        <Route path="/profile/edit" element={<EditProfilePage />} />
        <Route path="/profile/password" element={<ChangePasswordPage />} />
      </Route>

      {/* <Route path="*" element={<Navigate to="/" replace />} /> */}
        <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}
//Rota App.tsx içindedir. /characters/:id/edit, /characters/:id rotasından önce durur. Daha genel rota önce gelseydi edit kelimesi bir id sanılırdı.
// Giriş yapılmış kabukta / Dashboard açar. Eski /dashboard rotası kalktı. Bilinmeyen adres de / olur.

export default App