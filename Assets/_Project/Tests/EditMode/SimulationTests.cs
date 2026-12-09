using AntColony.Simulation;
using NUnit.Framework;

namespace AntColony.Tests
{
    public class SimulationTests
    {
        static World NewWorld(int seed = 1234) => new World(new SimConfig(), seed);

        [Test]
        public void NewGame_SpawnsBothColoniesAndAScout()
        {
            var w = NewWorld();
            var c = w.Config;
            Assert.AreEqual(c.StartAnts, w.CountAnts(World.PlayerColony));
            Assert.AreEqual(c.StartAnts, w.CountAnts(World.RivalColony));
            Assert.AreEqual(c.StartAnts - c.StartWorkers, w.CountAnts(World.PlayerColony, Caste.Soldier));
            Assert.IsNotNull(w.Scout);
            Assert.IsTrue(w.Scout.IsScout);
            Assert.AreEqual(World.PlayerColony, w.Scout.Colony);
            Assert.AreEqual(7, w.Food.Count);
        }

        [Test]
        public void Scent_DepositsAreCappedAndEvaporate()
        {
            var f = new PheromoneField(10, 10, 8, 1, 6f);
            f.Deposit(0, 12, 12, 100f);
            Assert.AreEqual(6f, f.Sample(0, 12, 12), 1e-5);
            f.Scale(0.5f);
            Assert.AreEqual(3f, f.Sample(0, 12, 12), 1e-5);
            Assert.AreEqual(-1f, f.Sample(0, -1, 5));
            Assert.AreEqual(-1f, f.Sample(0, 80, 5));
        }

        [Test]
        public void Scout_PicksUpFoodAndLaysATrailHome()
        {
            var w = NewWorld();
            var scout = w.Scout;
            scout.X = 700; scout.Y = 300; // open lawn, away from nestmates
            var pile = w.AddFood(scout.X, scout.Y, 5, FoodKind.Crumb);

            w.Step(0.02f);
            Assert.IsTrue(scout.Carrying);
            Assert.AreEqual(4, pile.Amount);

            float before = w.Scent.Sample(World.PlayerColony, scout.X, scout.Y);
            w.Step(0.1f);
            Assert.Greater(w.Scent.Sample(World.PlayerColony, scout.X, scout.Y), before);
        }

        [Test]
        public void Scout_DeliveringFoodFillsTheNest()
        {
            var w = NewWorld();
            var nest = w.Nests[World.PlayerColony];
            int food = nest.Food;
            w.Scout.Carrying = true;
            w.Scout.X = nest.X;
            w.Scout.Y = nest.Y;
            w.Step(0.01f);
            Assert.IsFalse(w.Scout.Carrying);
            Assert.GreaterOrEqual(nest.Food, food + 1 - w.Config.HatchCost); // hatching may spend some at once
        }

        [Test]
        public void ScoutDeath_SwapsIntoANestmate()
        {
            var w = NewWorld();
            var old = w.Scout;
            old.Hp = -1;
            w.Step(0.01f);
            Assert.IsNotNull(w.Scout);
            Assert.AreNotSame(old, w.Scout);
            Assert.IsTrue(w.Scout.IsScout);
            Assert.IsFalse(w.Ants.Contains(old));
        }

        [Test]
        public void March_SendsSoldiersAndStartsCooldown()
        {
            var w = NewWorld();
            int sent = w.March();
            Assert.AreEqual(w.CountAnts(World.PlayerColony, Caste.Soldier), sent);
            Assert.Greater(w.MarchCooldown, 0f);
            Assert.AreEqual(0, w.March(), "March should be on cooldown");
        }

        [Test]
        public void DestroyingTheRivalNest_WinsTheMatch()
        {
            var w = NewWorld();
            bool? result = null;
            w.Ended += won => result = won;
            w.Nests[World.RivalColony].Hp = -5; // nests regenerate slowly, so go below zero
            w.Step(0.01f);
            Assert.IsTrue(w.Over);
            Assert.AreEqual(true, result);
        }

        [Test]
        public void SameSeed_GivesTheSameMatch()
        {
            var a = NewWorld(42);
            var b = NewWorld(42);
            for (int i = 0; i < 600; i++) { a.Step(0.05f); b.Step(0.05f); }
            Assert.AreEqual(a.Ants.Count, b.Ants.Count);
            Assert.AreEqual(a.Nests[0].Food, b.Nests[0].Food);
            Assert.AreEqual(a.Ants[0].X, b.Ants[0].X, 1e-4);
        }
    }
}
