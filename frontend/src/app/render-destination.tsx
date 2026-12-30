import type { PropertyResponse } from '../api/properties/property-response'
import ReservationSearch from '../features/reservations/search/reservation-search'
import type { Destination } from './destination'

export function renderDestination(destination: Destination, property: PropertyResponse | null,
  registerWorkspaceEntry: (element: HTMLElement | null) => void,
) {
  if (destination.startsWith('reservations/') && destination !== 'reservations/new') {
    return property && <ReservationSearch propertyId={property.id} businessDate={property.businessDate}
      destination={destination} registerWorkspaceEntry={registerWorkspaceEntry} />
  }
  return <p>This screen is under development.</p>
}
