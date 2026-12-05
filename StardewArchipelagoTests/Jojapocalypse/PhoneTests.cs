using FluentAssertions;
using StardewArchipelago.Locations.Jojapocalypse;

namespace StardewArchipelagoTests
{
#if RELEASE
    [Ignore($"These tests are unreliable, so only run them when debugging")]
#endif
    public class PhoneTests
    {
        private Random _random;

        [SetUp]
        public void Setup()
        {
            _random = new Random();
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(5)]
        [TestCase(10)]
        [TestCase(25)]
        [TestCase(50)]
        [TestCase(75)]
        [TestCase(100)]
        public void TestTimeOnHold(double percentJoja)
        {
            // Arrange
            var numberOfCalls = 10000;
            var results = new List<int>();

            // Act
            for (var i = 0; i < numberOfCalls; i++)
            {
                var timeOnHold = JojapocalypseShopPatcher.GetTimeOnHold(percentJoja/100.0, _random);
                results.Add(timeOnHold);
            }

            // Assert
            results.Sort();
            var shortestCall = Math.Round((results[0] / 1000.0), 2);
            var longestCall = Math.Round((results.Last() / 1000.0), 2);
            var average = Math.Round((results.Average() / 1000.0), 2);
            var median = Math.Round((results[results.Count / 2] / 1000.0), 2);
            var numberOfCallsWithoutHold = results.Count(x => x < 2000);
            var percentOfCallsWithoutHold = Math.Round(((double)numberOfCallsWithoutHold / numberOfCalls), 3);
            var numberOfCallsWithRepeatMusic = results.Count(x => x > 30000);
            var percentOfCallsWithRepeatMusic = Math.Round(((double)numberOfCallsWithRepeatMusic / numberOfCalls), 3);
            Console.WriteLine($"When purchased {percentJoja}% of locations through Joja, the average hold time is {average}s (median: {median}s)");
            Console.WriteLine($"{percentOfCallsWithoutHold*100}% of calls were answered immediately");
            Console.WriteLine($"{percentOfCallsWithRepeatMusic * 100}% of calls had to loop the hold music");
            Console.WriteLine($"The shortest hold was {shortestCall}s and the longest one was {longestCall}s");
        }
    }
}
