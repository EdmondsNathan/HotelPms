import PropertyDetails from './features/properties/property-details';
import ReservationDetails from './features/reservations/reservation-details';

const demoReservationId = '10000000-0000-4000-8000-000000000004'
const demoPropertyId = '10000000-0000-4000-8000-000000000001'

export default function App() {
  return (
    <main>
      <PropertyDetails propertyId = { demoPropertyId }  />
    </main>
  )
}
