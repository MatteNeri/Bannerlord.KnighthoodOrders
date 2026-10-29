using System;

namespace Bannerlord.KnighthoodOrders.Core.Services
{
    // Three explicitly configured quality bands, no assumptions about native troop tiers.
    public static class OutlawRosterPlanner
    {
        public static int[] Solve(double target, double weakPower, double intermediatePower, double expertPower,
            int minimum, int maximum, double expertFraction)
        {
            if (!Finite(target) || target < 0 || !Positive(weakPower) || !Positive(intermediatePower) || !Positive(expertPower) ||
                minimum < 1 || maximum < minimum || maximum > 1000 || !Finite(expertFraction) || expertFraction < 0 || expertFraction > 1)
                throw new ArgumentOutOfRangeException(nameof(target), "Invalid outlaw roster configuration or power model result.");
            var best = new int[3];
            double bestError = double.MaxValue;
            for (int total = minimum; total <= maximum; total++)
                for (int experts = 0; experts <= (int)Math.Floor(total * expertFraction); experts++)
                {
                    int remaining = total - experts;
                    // The optimum linear combination lies at an endpoint or adjacent to the target.
                    double denominator = intermediatePower - weakPower;
                    double ideal = denominator == 0 ? 0 : (target - experts * expertPower - remaining * weakPower) / denominator;
                    int middle = (int)Math.Max(0, Math.Min(remaining, Math.Floor(ideal)));
                    for (int candidate = middle; candidate <= Math.Min(remaining, middle + 1); candidate++)
                    {
                        int weak = remaining - candidate;
                        double error = Math.Abs(target - weak * weakPower - candidate * intermediatePower - experts * expertPower);
                        if (error < bestError)
                        { bestError = error; best[0] = weak; best[1] = candidate; best[2] = experts; }
                    }
                }
            return best;
        }
        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
        private static bool Positive(double value) => Finite(value) && value > 0;
    }
}
