
namespace StardewArchipelago.GameModifications.MultiSleep
{
    public class MultiSleepDaysBehavior : MultiSleepBehavior
    {
        private int _totalDays;
        private int _daysRemaining;
        private bool _trap;

        public MultiSleepDaysBehavior(int days, bool trap)
        {
            _totalDays = days;
            _daysRemaining = days;
            _trap = trap;
        }

        public override bool ShouldKeepSleeping()
        {
            return _daysRemaining > 0;
        }

        public override void KeepSleeping()
        {
            _daysRemaining--;
            base.KeepSleeping();
        }

        public override bool ShouldPromptForMultisleep()
        {
            return false;
        }

        public override bool IsTrap()
        {
            return _trap;
        }
    }
}
