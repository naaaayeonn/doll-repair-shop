using NUnit.Framework;
using DollShop.Core;

namespace DollShop.Tests
{
    // Exercise production transitions; never copy the reward formula into a test helper.
    public sealed class OrderSystemTests
    {
        [TestCase(96f, 20f, 72)]
        [TestCase(96f, 35f, 60)]
        [TestCase(85f, 20f, 58)]
        [TestCase(85f, 35f, 48)]
        [TestCase(65f, 20f, 48)]
        [TestCase(65f, 35f, 40)]
        public void RewardIsPaidOnlyAfterSuccessfulPlacement(float accuracy, float seconds, int expected)
        {
            var config = new ShiftConfig {
                abnormalChance = 0, movementSeconds = 0, passiveDrainPerSecond = 0,
                templates = new[] { new ShiftTemplate {
                    name = "Reward fixture", steps = new[] { "Stitch" }, price = 40, targetSeconds = 25
                } }
            };
            var session = new ShiftSession(config, 1);
            int orderId = session.Current.Id;
            Assert.IsTrue(session.Accept());
            session.Advance(seconds);
            Assert.IsTrue(session.SubmitRepair(orderId, accuracy));
            Assert.AreEqual(0, session.Money);
            session.Move(RoomId.SHOWROOM);
            Assert.IsTrue(session.Place(0));
            Assert.AreEqual(expected, session.Money);
            Assert.IsFalse(session.Place(0));
            Assert.AreEqual(expected, session.Money);
        }

        [TestCase(0f)]
        [TestCase(59.9f)]
        public void PoorRepairStaysOnWorkbenchWithoutPayment(float accuracy)
        {
            var config = new ShiftConfig {
                abnormalChance = 0,
                templates = new[] { new ShiftTemplate { name = "Poor repair", steps = new[] { "Stitch" }, price = 40 } }
            };
            var session = new ShiftSession(config, 1);
            session.Accept();
            Assert.IsFalse(session.SubmitRepair(session.Current.Id, accuracy));
            Assert.AreEqual(ShiftPhase.Repair, session.Phase);
            Assert.AreEqual(0, session.Money);
        }
    }
}
