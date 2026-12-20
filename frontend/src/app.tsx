import { useEffect, useState } from 'react'
import MainMenu from './features/main-menu/main-menu';
import { getProperty } from './api/properties/get-property'

const demoPropertyId = '10000000-0000-4000-8000-000000000001'

export default function App() {
  const [propertyName, setPropertyName] = useState('Loading property…')

  useEffect(() => {
    let ignore = false

    async function loadProperty() {
      const result = await getProperty(demoPropertyId)

      if (!ignore) {
        setPropertyName(result.ok ? result.value.name : 'Property unavailable')
      }
    }

    void loadProperty()

    return () => { ignore = true }
  }, [])

  return (
    <MainMenu propertyName={propertyName} />
  )
}
