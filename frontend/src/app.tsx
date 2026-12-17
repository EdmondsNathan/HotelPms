import PropertyReservationResults from './features/properties/property-reservation-results'

const demoPropertyId = '10000000-0000-4000-8000-000000000001'
const query = {
  StartDate: '2026-12-01',
  EndDate: '2026-12-31',
  // GuestName: 'Doe',
  // MembershipId: ,
  // Statuses: [0],
  // OrderBy: 2,
  // Descending: true,
  // Page: 1,
  // PageSize: 50,
}

export default function App() {
  return (
    <PropertyReservationResults propertyId = { demoPropertyId } query = { query } />
  )
}
