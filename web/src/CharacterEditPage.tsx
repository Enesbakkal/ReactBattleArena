import { useEffect, useState } from 'react'
import { Link, Navigate, useNavigate, useParams } from 'react-router-dom'
import './CharactersPage.css'
import { apiFetch, getToken } from './api'
import { hasPermission, PERMISSIONS } from './permissions'
import { usePermissions } from './PermissionContext'

function CharacterEditPage() {
  const { id } = useParams<{ id: string }>() // useParams ile URL'deki id değerini alır.
  const navigate = useNavigate()
  // const token = localStorage.getItem('token')   buna gerek kalmadfı ortak auth yazdık
  const token = getToken()
  const permissions = usePermissions() //CharacterEditPage URL'deki id değerini useParams ile alır. 
  //Access token'ı getToken ile, dizi usePermissions ile okur. Diziyi gönderen istek GET /api/auth/me olur. 
  // Bu isteği CharacterEditPage atmaz. AppLayout içindeki loadMe atar, cevaptaki permissions alanını state'e yazar ve PermissionContext ile alta verir. 
  // Düzenleme sayfası o state'i okur.
  const [name, setName] = useState('')
  const [universe, setUniverse] = useState('')
  const [biography, setBiography] = useState('')
  const [rarity, setRarity] = useState(1)
  const [baseAttack, setBaseAttack] = useState(10)
  const [baseDefense, setBaseDefense] = useState(10)
  const [baseSpeed, setBaseSpeed] = useState(10)
  const [baseHealth, setBaseHealth] = useState(10)
  const [baseTechnique, setBaseTechnique] = useState(10)
  const [baseAccuracy, setBaseAccuracy] = useState(10)
  const [baseForesight, setBaseForesight] = useState(10)
  const [imageUrl, setImageUrl] = useState('')
  const [countryCode, setCountryCode] = useState('')
  const [latitude, setLatitude] = useState('')
  const [longitude, setLongitude] = useState('')

  const [loading, setLoading] = useState(true)
  const [loadError, setLoadError] = useState('')
  const [formError, setFormError] = useState('')
  // const [permissions, setPermissions] = useState<string[]>([])  bunu sildik çünkü applayouta ortak permission ekledik

  useEffect(() => {
    async function load() {
      if (!token || !id) {
        setLoadError('Missing id or token')
        setLoading(false)
        return
      }

      try {
        // const response = await fetch(
        //   `https://localhost:7275/api/characters/${id}`,
        //   {
        //     headers: {
        //       Authorization: `Bearer ${token}`,
        //     },
        //   },
        // )  Buna gerek kalmadı ortak auth yazdık

        // const meResponse = await apiFetch('/api/auth/me')
        // if(meResponse.ok){
        //   const me = await meResponse.json()
        //   setPermissions(me.permissions ?? [])
        // } bunu sildik çünkü applayouta ortak permission ekledik

        const response = await apiFetch(`/api/characters/${id}`)

        if (response.status === 404) {
          setLoadError('Character not found')
          setLoading(false)
          return
        }

        if (!response.ok) {
          setLoadError('Could not load character')
          setLoading(false)
          return
        }

        const data = await response.json()
        setName(data.name)
        setUniverse(data.universe)
        setBiography(data.biography ?? '')
        setRarity(data.rarity)
        setBaseAttack(data.baseAttack)
        setBaseDefense(data.baseDefense)
        setBaseSpeed(data.baseSpeed)
        setBaseHealth(data.baseHealth)
        setBaseTechnique(data.baseTechnique)
        setBaseAccuracy(data.baseAccuracy)
        setBaseForesight(data.baseForesight)
        setImageUrl(data.imageUrl ?? '')
        setCountryCode(data.countryCode ?? '')
        setLatitude(data.latitude != null ? String(data.latitude) : '')
        setLongitude(data.longitude != null ? String(data.longitude) : '') // GET JSON’da latitude sayı gelir. Input metin tutar; String(...) kutuya yazar. null ise kutu boş kalır.
      } catch {
        setLoadError('Could not reach API')
      } finally {
        setLoading(false)
      }
    }

    load()
  }, [id, token])

  // if (!token) {
  //   return <Navigate to="/login" replace />
  // }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault()
    setFormError('')

    try {
      // const response = await fetch(
      //   `https://localhost:7275/api/characters/${id}`,
      //   {
      //     method: 'PUT',
      //     headers: {
      //       'Content-Type': 'application/json',
      //       Authorization: `Bearer ${token}`,
      //     },
      //     body: JSON.stringify({
      //       name,
      //       universe,
      //       biography: biography || null,
      //       rarity,
      //       baseAttack,
      //       baseDefense,
      //       baseSpeed,
      //       imageUrl: imageUrl || null,
      //     }),
      //   },
      // )    Buna gerek kalmadı ortakauth yazdık

      const response = await apiFetch(`/api/characters/${id}`, {
        method: 'PUT',
        body: {
          name,
          universe,
          biography: biography || null,
          rarity,
          baseAttack,
          baseDefense,
          baseSpeed,
          baseHealth,
          baseTechnique,
          baseAccuracy,
          baseForesight,
          imageUrl: imageUrl || null,
          countryCode: countryCode.trim().toUpperCase() || null,
          latitude: latitude === '' ? null : Number(latitude),
          longitude: longitude === '' ? null : Number(longitude),
        },
      })

      if (response.status === 401) {
        setFormError('Session expired. Sign in again.')
        return
      }

      if (response.status === 403) {
        setFormError('You do not have permission')
        return
      }

      if (response.status === 404) {
        setFormError('Character not found')
        return
      }

      if (!response.ok) {
        const problem = await response.json().catch(() => null)
        const messages = problem?.errors
          ? Object.values(problem.errors).flat().join(' | ')
          : problem?.title ?? `Error ${response.status}`
        setFormError(String(messages))
        return
      }

      // 204 No Content — body yok; json() çağırma
      navigate(`/characters/${id}`) //sayfa 204 gövdesini json() ile açmaz. Adres /characters/{id} olur.
    } catch {
      setFormError('Could not reach API')
    }
  }

  if (!token) {
  return <Navigate to="/login" replace />
  }
  if (loading) {
    return <p>Loading…</p>
  }
  if (!hasPermission(permissions, PERMISSIONS.charactersUpdate)) {
    return <Navigate to="/characters" replace />
  }
  //hasPermission bellekteki diziyi okur. PUT atmaz. Link gizlense de adres elle yazılabilir(çünkü ona ait authorize HAspermission yada if yok). Sayfa kapısı da PUT atmaz. İkisi de /me cevabındaki diziyi kullanır. PUT kararı API'dedir.
  // Düzenle linkini gizlemek bu 403 kararının yerine geçmez.

  return (
    <div className="characters-page">
      <div className="characters-page__header">
        <h1>Edit character</h1>
        <Link className="characters-page__back" to={`/characters/${id}`}>Back to detail</Link>
      </div>

      {loading && <p>Loading…</p>}
      {loadError && <p>{loadError}</p>}

      {!loading && !loadError && (
        <form className="characters-form" onSubmit={handleSubmit}>
          <div>
            <label>
              Name
              <input value={name} onChange={(e) => setName(e.target.value)} />
            </label>
          </div>
          <div>
            <label>
              Universe
              <input
                value={universe}
                onChange={(e) => setUniverse(e.target.value)}
              />
            </label>
          </div>
          <div>
            <label>
              Biography
              <input
                value={biography}
                onChange={(e) => setBiography(e.target.value)}
              />
            </label>
          </div>
          <div>
            <label>
              Rarity
              <input
                type="number"
                value={rarity}
                onChange={(e) => setRarity(Number(e.target.value))}
              />
            </label>
          </div>
          <div>
            <label>
              Attack
              <input
                type="number"
                value={baseAttack}
                onChange={(e) => setBaseAttack(Number(e.target.value))}
              />
            </label>
          </div>
          <div>
            <label>
              Defense
              <input
                type="number"
                value={baseDefense}
                onChange={(e) => setBaseDefense(Number(e.target.value))}
              />
            </label>
          </div>
          <div>
            <label>
              Speed
              <input
                type="number"
                value={baseSpeed}
                onChange={(e) => setBaseSpeed(Number(e.target.value))}
              />
            </label>
          </div>
          <div>
            <label>
              Health
              <input
                type="number"
                value={baseHealth}
                onChange={(e) => setBaseHealth(Number(e.target.value))}
              />
            </label>
          </div>
          <div>
            <label>
              Technique
              <input
                type="number"
                value={baseTechnique}
                onChange={(e) => setBaseTechnique(Number(e.target.value))}
              />
            </label>
          </div>
          <div>
            <label>
              Accuracy
              <input
                type="number"
                value={baseAccuracy}
                onChange={(e) => setBaseAccuracy(Number(e.target.value))}
              />
            </label>
          </div>
          <div>
            <label>
              Foresight
              <input
                type="number"
                value={baseForesight}
                onChange={(e) => setBaseForesight(Number(e.target.value))}
              />
            </label>
          </div>
          <div>
            <label>
              Image URL
              <input
                value={imageUrl}
                onChange={(e) => setImageUrl(e.target.value)}
              />
            </label>
          </div>
                    <div>
            <label>
              Country code
              <input
                value={countryCode}
                maxLength={2}
                onChange={(e) => setCountryCode(e.target.value)}
              />
            </label>
          </div>
          <div>
            <label>
              Latitude
              <input
                type="number"
                step="0.000001"
                value={latitude}
                onChange={(e) => setLatitude(e.target.value)}
              />
            </label>
          </div>
          <div>
            <label>
              Longitude
              <input
                type="number"
                step="0.000001"
                value={longitude}
                onChange={(e) => setLongitude(e.target.value)}
              />
            </label>
          </div>
          <button type="submit">Save</button>
          {formError && <p>{formError}</p>}
        </form>
      )}
    </div>
  )
}

export default CharacterEditPage