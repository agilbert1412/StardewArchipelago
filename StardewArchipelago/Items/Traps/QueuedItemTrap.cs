using System;

namespace StardewArchipelago.Items.Traps
{
    public class QueuedItemTrap : QueuedTrap
    {
        private TrapExecutor _executor;
        private Action<TrapExecutor> _action;

        public QueuedItemTrap(string name, TrapExecutor executor, Action<TrapExecutor> action) : base(name)
        {
            _executor = executor;
            _action = action;
        }

        public override void ExecuteNow()
        {
            _action?.Invoke(_executor);
        }
    }
}
