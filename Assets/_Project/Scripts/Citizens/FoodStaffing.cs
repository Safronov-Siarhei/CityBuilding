using CityBuilder.Core;
using CityBuilder.Resources;

namespace CityBuilder.Citizens
{
    /// <summary>
    /// While the town makes less food a day than it eats, people go to the food buildings by themselves
    /// (the user, 2026-12-18): every food_reassign_every_sec one worker is taken from the busiest other
    /// building on a hungry food building's island and put there, until the day's food covers the eating.
    /// The donor keeps its wanted count, so it gets its people back once there are free hands again.
    /// Sandbox only; ticked by CitizenManager.
    /// </summary>
    public static class FoodStaffing
    {
        private static float _nextAt;

        public static void Tick(float now)
        {
            if (now < _nextAt) return;
            var config = BalanceConfig.Instance;
            var every = config != null ? config.FoodReassignEverySec : 5f;
            _nextAt = now + (every > 0f ? every : 5f);
            if (every <= 0f || !StoreLedger.Sandbox) return;

            var made = 0;
            ProductionBuilding target = null;
            foreach (var b in ProductionBuilding.All)
            {
                if (b == null || b.Instance == null || b.Instance.IsBot || !b.Instance.IsOperational) continue;
                if (!FoodOutput.IsProducer(b.BuildingId)) continue;
                if (b.AssignedWorkers > 0) made += FoodOutput.PerDay(b);
                else if (target == null && b.WantedWorkers > b.AssignedWorkers) target = b;   // not one the player emptied by hand
            }
            if (target == null) return;
            var eaters = FoodConsumptionManager.Instance;
            if (eaters == null || made >= FoodConsumptionManager.ComputeDemand(eaters.Mouths)) return;

            ProductionBuilding donor = null;
            foreach (var b in ProductionBuilding.All)
            {
                if (b == null || b.Instance == null || b.Instance.IsBot || b.AssignedWorkers <= 0) continue;
                if (FoodOutput.IsFood(b.BuildingId) || b.Island != target.Island) continue;
                if (donor == null || b.AssignedWorkers > donor.AssignedWorkers) donor = b;
            }
            if (donor == null || !donor.LayOffWorker()) return;
            if (!target.TryAssignWorker()) return;
            EventLogManager.Instance?.Post(GameEvent.About(target.Instance,
                Localization.Format("#log_workers_to_food", donor.DisplayName, target.DisplayName), EventSeverity.Good, EventGlyph.Check));
        }
    }
}
