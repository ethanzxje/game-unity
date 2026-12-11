using MyVrGame.Boat;
using NUnit.Framework;
using UnityEngine;

namespace MyVrGame.Boat.Tests
{
    // 07-comfort.md "Hard rules": never pitch/roll on the rig. Standing spot without a boat (lamp room).
    public sealed class RigPoseMathSpawnTests
    {
        [Test]
        public void SpawnPose_RaisesByEyeHeight_KeepsYawOnly()
        {
            RigPoseMath.SpawnPose(new Vector3(0.3f, 10f, 1.2f), Quaternion.Euler(12f, 170f, -6f), 1.6f,
                out Vector3 pos, out Quaternion rot);
            Assert.AreEqual(0.3f, pos.x, 1e-5f);
            Assert.AreEqual(11.6f, pos.y, 1e-4f);
            Assert.AreEqual(1.2f, pos.z, 1e-5f);
            Assert.AreEqual(170f, RigPoseMath.Yaw(rot), 0.5f);
            Assert.AreEqual(1f, (rot * Vector3.up).y, 1e-5f, "no pitch/roll");
        }
    }
}
