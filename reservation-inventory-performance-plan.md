# Reservation inventory performance

## Problem

The reservation inventory query generates one row per requested day, then joins those rows against blocking reservations for the room type. The join has no independent reservation-window filter before matching individual days. A long stay may therefore increase query work even when few reservations overlap. The old query counted rooms first, returned early for a room type with zero rooms, and grouped existing rate rows within the requested window.

Creates and stay updates acquire the room-type lock before checking availability and hold it through the transaction. A slow query delays other bookings for that room type. This is a potential regression. Its impact has yet to be measured.

The query lives in [ReservationInventory.cs](backend/src/HotelPms.Application/Reservations/ReservationInventory.cs). The transaction and lock are acquired in [CreateReservationHandler.cs](backend/src/HotelPms.Application/Reservations/CreateReservation/CreateReservationHandler.cs) and [UpdateReservationHandler.cs](backend/src/HotelPms.Application/Reservations/UpdateReservation/UpdateReservationHandler.cs).

## Plan

### 1. Compare query plans before editing production code

Run `EXPLAIN (ANALYZE, BUFFERS)` on the current query and the proposed version using the same local data. Compare a typical stay and a year-long stay for a room type with substantial reservation history. Include reservations before, after, and across the requested window. Record execution time, buffer reads, and rows examined at the join.

**Proposed diff** in [ReservationInventory.cs](backend/src/HotelPms.Application/Reservations/ReservationInventory.cs)

```diff
   AND reservation."ReservationStatus" = ANY ({statuses})
+  AND reservation."DateIn" <= {lastOccupiedDate}::date
+  AND (reservation."DateOut" > {firstOccupiedDate}::date
+       OR (reservation."DateIn" = reservation."DateOut"
+           AND reservation."DateIn" = {firstOccupiedDate}::date))
   AND reservation."DateIn" <= {firstOccupiedDate}::date + days.offset_days
```

The added predicates give PostgreSQL a chance to discard reservations outside the request window before matching individual days. The existing per-day predicates still determine which dates each candidate occupies.

### 2. Test both outcomes at the first occupied date

Extend the existing one-room checkout test. An overnight stay that checks out on the requested arrival date leaves capacity. An existing same-day stay on that date fills the room and returns HTTP 409 for the next booking.

**Proposed diff** in [CreateReservationTests.cs](backend/tests/HotelPms.Api.Tests/Endpoints/Reservations/CreateReservationTests.cs)

```diff
-    [Fact]
-    public async Task OvernightCheckoutLeavesCapacityForAnotherArrival()
+    [Theory]
+    [InlineData(false, HttpStatusCode.Created)]
+    [InlineData(true, HttpStatusCode.Conflict)]
+    public async Task CapacityOnArrivalDate_UsesOccupiedDates(
+        bool existingStayIsDayUse, HttpStatusCode expected)
     {
         var (guestId, roomTypeId) = await SeedReservationReferencesAsync();
         var arrival = new DateOnly(2026, 12, 3);
         var checkout = arrival.AddDays(1);
+        var existingArrival = existingStayIsDayUse ? checkout : arrival;
         using var client = CreateClient();

         using var first = await client.PostAsJsonAsync("/reservations",
-            new { guestId, roomTypeId, dateIn = arrival, dateOut = checkout });
+            new { guestId, roomTypeId, dateIn = existingArrival, dateOut = checkout });
         Assert.Equal(HttpStatusCode.Created, first.StatusCode);
         using var second = await client.PostAsJsonAsync("/reservations",
             new { guestId, roomTypeId, dateIn = checkout, dateOut = checkout });
-        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
+        Assert.Equal(expected, second.StatusCode);
     }
```

### 3. Verify and decide whether to keep the patch

Run `just test-backend` and `git diff --check`. The boundary test checks checkout and same-day semantics through the endpoint. The existing `ConcurrentRequestsForLastRoom_CreateOneReservation` test checks that competing bookings cannot both take the last room.

Keep the patch if it improves the long-stay case without slowing normal bookings. If the current query is fast on representative data and the filter adds no meaningful improvement, close the finding without the patch. If both versions remain slow, use the measured plans to decide whether to evaluate an arrival-and-departure running count separately.

## Benchmark result

PostgreSQL 18.7, synthetic data with 20 room types, 50 rooms and 5,000 reservations per type, and room-type indexes on both tables. Both target types had blocking reservations before and after the request window. One spread its in-window rows over the year, and the other concentrated them in January. Numbers are median SQL execution times in milliseconds over five warm runs per variant, with execution order alternated.

| Fixture | Stay | Current | With prefilter |
|---|---|---:|---:|
| Spread | 3 days | 2.25 | 0.60 |
| Spread | 365 days | 120.92 | 5.47 |
| Concentrated | 3 days | 2.19 | 0.60 |
| Concentrated | 365 days | 122.49 | 5.95 |

In a representative 365-day plan, the nested loop removed about 1.22 million row pairs with the join filter before the change and about 49,000 after it. Shared buffer hits were unchanged for the same fixture (54), with zero shared reads in both warm executions. These figures measure query execution, so the effect on concurrent booking latency has yet to be measured. Keep the prefilter based on the reduction in join work.
