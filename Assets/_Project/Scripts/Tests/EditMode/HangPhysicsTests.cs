using System.Reflection;
using NUnit.Framework;
using ShadowTan.Player;
using UnityEngine;

namespace ShadowTan.Tests
{
    // §9.6.8: на время виса тело героини подвешено к якорю и запаздывает за ним (инерция).
    public class HangPhysicsTests
    {
        const float Step = 0.02f;
        static readonly Vector3 Grip = new Vector3(0f, 1.7f, 0f);
        static readonly MethodInfo FixedUpdate =
            typeof(HangPhysics).GetMethod("FixedUpdate", BindingFlags.NonPublic | BindingFlags.Instance);

        PlayerConfig config;
        GameObject hero;
        GameObject anchorObject;
        HangPhysics hang;
        SimulationMode previousMode;

        [SetUp]
        public void SetUp()
        {
            previousMode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            config = ScriptableObject.CreateInstance<PlayerConfig>();
            hero = new GameObject("Hero");
            hang = hero.AddComponent<HangPhysics>();
            hang.Configure(config);
            anchorObject = new GameObject("Anchor");
            anchorObject.transform.position = Grip;
            hang.Begin(anchorObject.transform, Grip, Vector3.zero);
        }

        [TearDown]
        public void TearDown()
        {
            hang.End();
            Object.DestroyImmediate(hero);
            Object.DestroyImmediate(anchorObject);
            Object.DestroyImmediate(config);
            Physics.simulationMode = previousMode;
        }

        void Move(Vector3 velocity, float seconds)
        {
            for (var t = 0f; t < seconds; t += Step)
            {
                anchorObject.transform.position += velocity * Step;
                FixedUpdate.Invoke(hang, null);
                Physics.Simulate(Step);
            }
        }

        [Test]
        public void Begin_SetsUpHang()
        {
            Assert.IsTrue(hang.IsActive);
        }

        [Test]
        public void AnchorAccelerates_BodyTiltsInsteadOfFollowingRigidly()
        {
            Move(new Vector3(8f, 0f, 0f), 0.4f);

            var tilt = Quaternion.Angle(Quaternion.identity, hang.BodyRotation);
            Assert.Greater(tilt, 1f, "Тело должно отстать от якоря и наклониться");
            Assert.LessOrEqual(tilt, config.hangSwingLimit + 1f, "Наклон ограничен hangSwingLimit");
        }

        [Test]
        public void StillAnchor_BodyHangsStraight()
        {
            Move(Vector3.zero, 0.4f);

            Assert.Less(Quaternion.Angle(Quaternion.identity, hang.BodyRotation), 1f);
        }

        [Test]
        public void End_NeverThrowsHeroineUpwards()
        {
            Move(new Vector3(0f, 12f, 0f), 0.4f);

            var velocity = hang.End();

            Assert.LessOrEqual(velocity.y, 0f, "Отцеп не подбрасывает вверх (I-1)");
            Assert.IsFalse(hang.IsActive);
        }
    }
}
