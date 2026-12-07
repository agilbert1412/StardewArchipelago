namespace StardewArchipelagoTests
{
#if RELEASE
    [Ignore($"These tests don't test my code, so run them only when debugging")]
#endif
    public class WheelSpinRollerTests
    {
        private const int NUMBER_RUNS = 1000000;

        [SetUp]
        public void Setup()
        {
        }

        [Test, TestCaseSource(typeof(WheelSpinRollerTests), nameof(BetsAndLucks))]
        public void TestSpinningWheelGreenRate(int wager, bool betGreen, int luckLevel)
        {
            // Arrange
            var resultsGreen = 0;
            var resultsOrange = 0;

            // Act
            for (var i = 0; i < NUMBER_RUNS; i++)
            {
                var wheel = new WheelSpinGame(wager, betGreen, luckLevel);
                var isGreen = wheel.UpdateUntilResult();
                if (isGreen)
                {
                    resultsGreen++;
                }
                else
                {
                    resultsOrange++;
                }
            }

            // Assert
            var betStr = betGreen ? "Green" : "Orange";
            var greenPercent = Math.Round((double)resultsGreen / NUMBER_RUNS * 100, 1);
            var orangePercent = Math.Round((double)resultsOrange / NUMBER_RUNS * 100, 1);
            Console.WriteLine($"Wager: {wager}, Bet: {betStr}, Luck: {luckLevel}");
            Console.WriteLine($"Green: {resultsGreen}/{NUMBER_RUNS} ({greenPercent}%)");
            Console.WriteLine($"Orange: {resultsOrange}/{NUMBER_RUNS} ({orangePercent}%)");
        }

        private static IEnumerable<int> Wagers()
        {
            return new[] { 10, 100, 1000, 5000 };
        }

        private static IEnumerable<bool> BetGreens()
        {
            return new[] { false, true };
        }

        private static IEnumerable<int> LuckLevels()
        {
            return new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
        }

        private static IEnumerable<object[]> BetsAndLucks()
        {
            var wagers = Wagers();
            var bets = BetGreens();
            var luckLevels = LuckLevels();
            return GetBetsAndLucksMatrix(wagers, bets, luckLevels);
        }

        private static IEnumerable<object[]> GetBetsAndLucksMatrix(IEnumerable<int> wagers, IEnumerable<bool> bets, IEnumerable<int> luckLevels)
        {
            foreach (var wager in wagers)
            {
                foreach (var bet in bets)
                {
                    foreach (var luckLevel in luckLevels)
                    {
                        yield return new object[] { wager, bet, luckLevel };
                    }
                }
            }
        }
    }

    public class WheelSpinGame
    {
        private Random _random = new Random();
        public new const int width = 640;
        public new const int height = 448;
        public double _arrowRotation;
        public double _arrowRotationVelocity;
        public double _arrowRotationDeceleration;
        private int _wager;
        private bool _hasBetGreen;
        private int _luckLevel;
        private bool _doneSpinning;
        private bool _hasLandedGreen;

        public WheelSpinGame(int wager, bool betOnGreen, int luckLevel)
        {
            _arrowRotationVelocity = Math.PI / 16.0;
            _arrowRotationVelocity += _random.Next(0, 15) * Math.PI / 256.0;
            _arrowRotationDeceleration = -0.0006283185307179586;
            if (_random.Next(1) == 0)
            {
                _arrowRotationVelocity += Math.PI / 64.0;
            }
            _wager = wager;
            _hasBetGreen = betOnGreen;
            _luckLevel = luckLevel;
        }

        public bool UpdateUntilResult()
        {
            while (!_doneSpinning)
            {
                update();
            }

            return _hasLandedGreen;
        }

        public void update()
        {
            var rotationVelocity = _arrowRotationVelocity;
            _arrowRotationVelocity += _arrowRotationDeceleration;
            var hasBetOnOrange = !_hasBetGreen;
            if (_arrowRotationVelocity <= Math.PI / 80.0 && rotationVelocity > Math.PI / 80.0)
            {
                if (_arrowRotation > Math.PI / 2.0 && _arrowRotation <= 11.0 * Math.PI / 8.0 && _random.NextDouble() < (double)_luckLevel / 15.0)
                {
                    if (_hasBetGreen)
                    {
                        _arrowRotationVelocity = Math.PI / 48.0;
                    }
                }
                else if ((_arrowRotation + Math.PI) % (2.0 * Math.PI) <= 11.0 * Math.PI / 8.0 && hasBetOnOrange && _random.NextDouble() < (double)_luckLevel / 20.0)
                {
                    _arrowRotationVelocity = Math.PI / 48.0;
                }
            }
            if (_arrowRotationVelocity <= 0.0 && !_doneSpinning)
            {
                _doneSpinning = true;
                _arrowRotationDeceleration = 0.0;
                _arrowRotationVelocity = 0.0;
                var landedOnOrange = _arrowRotation > Math.PI / 2.0 && _arrowRotation <= 3.0 * Math.PI / 2.0;
                _hasLandedGreen = !landedOnOrange;
            }
            var arrowRotation = _arrowRotation;
            _arrowRotation += _arrowRotationVelocity;
            _arrowRotation %= 2.0 * Math.PI;
            if (!_doneSpinning)
            {
                return;
            }
        }
    }
}
