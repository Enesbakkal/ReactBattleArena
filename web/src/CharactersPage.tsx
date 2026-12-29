import { useEffect, useState } from 'react'
// import { Link, Navigate, useNavigate } from 'react-router-dom' Navigate ve  useNAvigate AppLayoutdan yapılacağı için sildik
import { Link } from 'react-router-dom'
import CharacterCard from './CharacterCard'
import './CharactersPage.css'
import { apiFetch } from './api'
import {hasPermission, PERMISSIONS } from './permissions'
import { usePermissions } from './PermissionContext'
import ListSearchBar from './ListSearchBar'

interface CharacterRow {
  id: string
  name: string
  universe: string
  rarity: number
  imageUrl?: string | null
}

function CharactersPage() {
  const permissions = usePermissions()
  const [items, setItems] = useState<CharacterRow[]>([])
  // const [permissions, setPermissions] = useState<string[]>([])   bu satırı sildik çünkü permission ve me ile authorization app layoutden yapmaya karar verdik 
  const [error, setError] = useState('')
  // const navigate = useNavigate()
  const [searchDraft, setSearchDraft] = useState('')
  const [appliedSearch, setAppliedSearch] = useState('')
 
 
  // const token = localStorage.getItem('token')  (bu sayfada artık lazım değil)  cünkü ortak apı uth metodları yazdık

  // if (!token) {
  //   return <Navigate to="/login" replace />
  // }

  // function handleLogout() {
  //   localStorage.removeItem('token')
  //   navigate('/login')
  // yeni AppLayout eklediğimiz için buradan kaldırdık
  // }

  // async function load() { (bu sayfada artık lazım değil)  cünkü ortak apı uth metodları yazdık

  //   try {
  //     const response = await fetch(
  //       'https://localhost:7275/api/characters?page=1&pageSize=20',
  //       {
  //         headers: {
  //           Authorization: `Bearer ${token}`,
  //         },
  //       },
  //     )

  //     if (!response.ok) {
  //       setError('Karakterler alınamadı')
  //       return
  //     }

  //     const data = await response.json()
  //     setItems(data.items)
  //   } catch {
  //     setError('API’ye ulaşılamadı')
  //   }
  // }

  async function load() {
    try{
      const params = new URLSearchParams({
        page: '1',
        pageSize: '20',
      })
      const term = appliedSearch.trim()
      if (term) params.set('search', term)

      const response = await apiFetch(`/api/characters?${params.toString()}`)

      if(!response.ok) {
        setError('Could not load characters')
        return
      }

      const data = await response.json()
      setItems(data.items)

      // const meResponse = await apiFetch('/api/auth/me')
      // if(meResponse.ok){
      //   const me = await meResponse.json()
      //   setPermissions(me.permissions ?? [])
      // }  
      // buraya artık gerek kalmadı çünkü me authorization'ı artık applayoutdan yapmaya karar verdik

    }catch {
      setError('Could not reach API')
    }  
  }

  useEffect(() => {// sayfa ilk çizilince load çalışsın diye var
    load()
  }, [appliedSearch])
  // Mount’ta appliedSearch '' ile başlar; effect bir kez load çalıştırır → ilk liste gelir.
  // Eskiden bağımlılık [] idi: yalnız ilk çizimde bir kez load.
  // Şimdi [appliedSearch]: dizi değişince React effect’i yeniden çalıştırır.
  // Search’e basınca setAppliedSearch olur → appliedSearch yeni değer alır → load tekrar
  // çağrılır → GET’te ?search=... gider → setItems ile grid yenilenir.
  // searchDraft bu dizide YOK: kutuya yazmak tek başına load tetiklemez.
  return (
    <div className="characters-page">
      <div className="characters-page__header">
        <h1>Characters</h1>
        <div className="characters-page__actions">
          <ListSearchBar
            value={searchDraft}
            onChange={setSearchDraft}
            onSubmit={() => setAppliedSearch(searchDraft.trim())}
            placeholder="Search name or universe…"
          />
          {hasPermission(permissions, PERMISSIONS.charactersCreate) && (
            <Link to="/characters/new">Add character</Link>
          )}
            {/* Evet: charactersCreate (yani "characters.create") listede varsa Karakter ekle çizilir. Alttakiler de aynı fikir: characters.update varsa Düzenle, characters.delete varsa Sil.
            &&’in solundaki koşul, sağındaki Link değil. JavaScript şöyle çalışır: A && B — A yanlışsa B’ye hiç bakılmaz, sonuç false olur; A doğruysa sonuç B’dir. 
            React bunu JSX’te görünce false ise hiçbir şey basmaz, true ise sağdaki <Link> veya <button>’u basar. Yani hasPermission(...) kapı, Link sadece “kapı açıksa çizilecek parça.” */}
        </div>
      </div>

      {error && <p>{error}</p>}
      <div className="characters-grid">
        {items.map((c) => (
          <CharacterCard
            key={c.id}
            id= {c.id}
            name={c.name}
            universe={c.universe}
            rarity={c.rarity}
            imageUrl={c.imageUrl}
          />
        ))}
      </div>
    </div>
  )
}

export default CharactersPage