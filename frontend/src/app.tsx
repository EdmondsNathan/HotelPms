import ReservationDetails from './features/reservations/reservation-details';

const demoId = '10000000-0000-4000-8000-000000000004'

export default function App() {
  return (
    <main>
      <ReservationDetails reservationId = { demoId }  />
    </main>
  )
}
