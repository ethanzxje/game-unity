using MyVrGame.Boat;
using NUnit.Framework;
using UnityEditor;

namespace MyVrGame.Rowing.Tests
{
    /// <summary>
    /// Cross-checks between the shipped tuning assets that live in two modules (Rowing, Boat), so one cannot drift
    /// past the other without a failing test.
    /// </summary>
    public sealed class RowingTuningAssetTests
    {
        private const string OarTuningPath = "Assets/_Game/Data/Tuning/OarTuning.asset";
        private const string BoatTuningPath = "Assets/_Game/Data/Tuning/BoatTuning.asset";

        [Test]
        public void EasyAssistTopSpeed_StaysBelowTheComfortSpeedCap()
        {
            var oar = AssetDatabase.LoadAssetAtPath<OarTuning>(OarTuningPath);
            var boat = AssetDatabase.LoadAssetAtPath<BoatTuning>(BoatTuningPath);
            Assert.IsNotNull(oar, OarTuningPath);
            Assert.IsNotNull(boat, BoatTuningPath);

            // 07-comfort.md: speed ≤ 2.5 m/s (BoatTuning.MaxSpeed). The Easy water grip must be gone before the cap so
            // the boat tops out by the water alone, not by the limiter (02-gameplay.md "Rowing (core action)").
            Assert.LessOrEqual(oar.AssistTopSpeed, boat.MaxSpeed - 0.05f,
                "assistTopSpeed must end the Easy grip at least 0.05 m/s under the comfort cap");
        }
    }
}
