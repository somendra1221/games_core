using System;
using PFC.Core;

namespace PFC.Adapters
{
    /// <summary>
    /// Interface for progression/XP service. Games can implement this to expose
    /// their existing progression system to other PFC services.
    /// </summary>
    public interface IProgressionService : IService
    {
        /// <summary>Current level.</summary>
        int Level { get; }

        /// <summary>Current XP.</summary>
        long XP { get; }

        /// <summary>XP required for next level.</summary>
        long XPToNextLevel { get; }

        /// <summary>Progress to next level (0-1).</summary>
        float Progress { get; }

        /// <summary>Add XP.</summary>
        void AddXP(long amount, string source = null);

        /// <summary>Get XP required for a specific level.</summary>
        long GetXPForLevel(int level);

        /// <summary>Fired when XP is added.</summary>
        event Action<long, string> OnXPAdded; // amount, source

        /// <summary>Fired when level changes.</summary>
        event Action<int, int> OnLevelUp; // oldLevel, newLevel
    }

    /// <summary>
    /// Base adapter for existing progression/XP systems.
    /// </summary>
    public abstract class ProgressionServiceAdapter : IProgressionService
    {
        public virtual bool IsInitialized => true;

        public abstract int Level { get; }
        public abstract long XP { get; }
        public abstract long XPToNextLevel { get; }
        public abstract float Progress { get; }
        public abstract void AddXP(long amount, string source = null);
        public abstract long GetXPForLevel(int level);

        public event Action<long, string> OnXPAdded;
        public event Action<int, int> OnLevelUp;

        protected void RaiseXPAdded(long amount, string source)
        {
            OnXPAdded?.Invoke(amount, source);
        }

        protected void RaiseLevelUp(int oldLevel, int newLevel)
        {
            OnLevelUp?.Invoke(oldLevel, newLevel);
        }
    }
}
