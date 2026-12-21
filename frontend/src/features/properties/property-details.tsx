import { useState } from "react";
import type { PropertyResponse } from "../../api/properties/property-response";
import { getProperty, type GetPropertyError } from "../../api/properties/get-property";
import { ErrorKind } from "../../api/api-error";

export default function PropertyDetails(
  { propertyId }: { propertyId: string }
) {
  const [output, setOutput] = useState('Click to load demo property!')
  const [property, setProperty] = useState<PropertyResponse | null>(null)

  async function loadProperty() {
    // Reset State
    setOutput('')
    setProperty(null)

    // Load Property
    const result = await getProperty(propertyId)

    // Handle Result
    if (result.ok) {
      setOutput('')
      setProperty(result.value)
    } else {
      setOutput(propertyErrorMessage(result.error))
    }
  }

  return (
    <main>
      <h1>Property</h1>
      <button onClick = { loadProperty }>Load demo property</button>
      <p>{ output }</p>
      { property && <p>Property name: { property.name }</p> }
    </main>
  )
}

function propertyErrorMessage(error: GetPropertyError): string {
  switch (error.kind) {
    case ErrorKind.RequestFailed:
      return 'Could not complete the property request.'
    case ErrorKind.Http:
      return `HTTP Error ${error.status} ` + httpErrorMessage(error.status)
    case ErrorKind.EmptyResponse:
      return 'The API returned no property.'
  }

  function httpErrorMessage(status: number): string {
    switch (status) {
      case 404:
        return 'Property not found.'
      case 400:
        return 'Bad request'
      default:
        return ''
    }
  }
}
